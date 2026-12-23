using System.Net;
using System.Net.Security;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using Amazon.Runtime;
using Amazon.Runtime.CredentialManagement;
using Amazon.SimpleNotificationService;
using Amazon.SimpleNotificationService.Model;
using Amazon.SQS;
using Amazon.SQS.Model;

if (args.Length > 0 && !args.SequenceEqual(["--verify"]))
{
    throw new ArgumentException("The only supported argument is --verify.");
}

var endpoint = new Uri(RequiredEnvironment("CATS_AWS_EMULATOR_ENDPOINT"));
if (endpoint.Scheme != Uri.UriSchemeHttps || !IPAddress.TryParse(endpoint.Host, out var address) ||
    !IPAddress.IsLoopback(address) || endpoint.AbsolutePath != "/" || !string.IsNullOrEmpty(endpoint.Query))
{
    throw new InvalidOperationException("The AWS emulator endpoint must be an HTTPS loopback IP address.");
}

var directory = RequiredEnvironment("CATS_AWS_EMULATOR_FILES");
var certificatePath = Path.Combine(directory, "ca.pem");
var credentialsPath = Path.Combine(directory, "emulator_credentials");
var factory = new EmulatorHttpClientFactory(certificatePath);
await WaitUntilReadyAsync(endpoint, certificatePath, credentialsPath, factory);

var profiles = new SharedCredentialsFile(credentialsPath);
if (!profiles.TryGetProfile("default", out var profile) ||
    !AWSCredentialsFactory.TryGetAWSCredentials(profile, profiles, out var credentials))
{
    throw new InvalidOperationException("The AWS emulator credentials could not be loaded.");
}

using var sns = new AmazonSimpleNotificationServiceClient(credentials, new AmazonSimpleNotificationServiceConfig
{
    ServiceURL = endpoint.ToString(),
    AuthenticationRegion = "eu-west-2",
    HttpClientFactory = factory
});
using var sqs = new AmazonSQSClient(credentials, new AmazonSQSConfig
{
    ServiceURL = endpoint.ToString(),
    AuthenticationRegion = "eu-west-2",
    HttpClientFactory = factory
});

var topologyPath = Path.Combine(AppContext.BaseDirectory, "local-topology.json");
var groups = JsonSerializer.Deserialize<ConsumerGroup[]>(await File.ReadAllTextAsync(topologyPath),
    new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
    ?? throw new InvalidOperationException("The local emulator topology is empty.");
if (groups.Length == 0 ||
    groups.Any(group => group is null || string.IsNullOrWhiteSpace(group.QueueName) ||
        group.EventNames is null || group.EventNames.Length == 0 ||
        group.EventNames.Any(string.IsNullOrWhiteSpace) ||
        group.EventNames.Distinct(StringComparer.Ordinal).Count() != group.EventNames.Length) ||
    groups.Select(group => group.QueueName).Distinct(StringComparer.Ordinal).Count() != groups.Length)
{
    throw new InvalidOperationException("The local emulator topology must contain unique queues and non-empty, unique event names.");
}

if (args.Length == 0)
{
    var topicArn = (await sns.CreateTopicAsync(new CreateTopicRequest { Name = "cats-integration-events" })).TopicArn;
    await ProvisionAsync(sns, sqs, endpoint, topicArn, "cats", groups, new Dictionary<string, string>());
}
else
{
    await VerifyAsync(sns, sqs, endpoint, groups);
}

static async Task ProvisionAsync(
    IAmazonSimpleNotificationService sns,
    IAmazonSQS sqs,
    Uri endpoint,
    string topicArn,
    string prefix,
    IReadOnlyList<ConsumerGroup> groups,
    Dictionary<string, string> queues)
{
    foreach (var group in groups)
    {
        var queueUrl = (await sqs.CreateQueueAsync(new CreateQueueRequest { QueueName = $"{prefix}-{group.QueueName}" })).QueueUrl;
        var queueUri = new Uri(queueUrl);
        if (queueUri.Scheme != endpoint.Scheme || queueUri.Host != endpoint.Host || queueUri.Port != endpoint.Port)
        {
            throw new InvalidOperationException($"The emulator returned a queue URL outside its endpoint: {queueUrl}");
        }
        queues[group.QueueName] = queueUrl;

        var queueArn = (await sqs.GetQueueAttributesAsync(new GetQueueAttributesRequest
        {
            QueueUrl = queueUrl,
            AttributeNames = ["QueueArn"]
        })).Attributes["QueueArn"];
        var policy = JsonSerializer.Serialize(new
        {
            Version = "2012-10-17",
            Statement = new[]
            {
                new
                {
                    Sid = "AllowTopicDelivery",
                    Effect = "Allow",
                    Principal = new { Service = "sns.amazonaws.com" },
                    Action = "sqs:SendMessage",
                    Resource = queueArn,
                    Condition = new Dictionary<string, object> { ["ArnEquals"] = new Dictionary<string, string> { ["aws:SourceArn"] = topicArn } }
                }
            }
        });
        await sqs.SetQueueAttributesAsync(new SetQueueAttributesRequest
        {
            QueueUrl = queueUrl,
            Attributes = new Dictionary<string, string> { ["Policy"] = policy }
        });

        var filter = JsonSerializer.Serialize(new Dictionary<string, string[]> { ["eventName"] = group.EventNames });
        var subscription = await sns.SubscribeAsync(new SubscribeRequest
        {
            TopicArn = topicArn,
            Protocol = "sqs",
            Endpoint = queueArn,
            ReturnSubscriptionArn = true,
            Attributes = new Dictionary<string, string>
            {
                ["RawMessageDelivery"] = "true",
                ["FilterPolicy"] = filter
            }
        });
        await sns.SetSubscriptionAttributesAsync(new SetSubscriptionAttributesRequest
        {
            SubscriptionArn = subscription.SubscriptionArn,
            AttributeName = "FilterPolicy",
            AttributeValue = filter
        });
        await sns.SetSubscriptionAttributesAsync(new SetSubscriptionAttributesRequest
        {
            SubscriptionArn = subscription.SubscriptionArn,
            AttributeName = "RawMessageDelivery",
            AttributeValue = "true"
        });
        Console.WriteLine($"Provisioned {queueUrl} for {group.EventNames.Length} event types.");
    }
}

static async Task VerifyAsync(IAmazonSimpleNotificationService sns, IAmazonSQS sqs, Uri endpoint, ConsumerGroup[] groups)
{
    var prefix = $"cats-verify-{Guid.NewGuid():N}";
    var topicArn = (await sns.CreateTopicAsync(new CreateTopicRequest { Name = prefix })).TopicArn;
    var queues = new Dictionary<string, string>();
    try
    {
        await ProvisionAsync(sns, sqs, endpoint, topicArn, prefix, groups, queues);
        await ProvisionAsync(sns, sqs, endpoint, topicArn, prefix, groups, queues);
        var subscriptions = await sns.ListSubscriptionsByTopicAsync(new ListSubscriptionsByTopicRequest { TopicArn = topicArn });
        if (subscriptions.Subscriptions.Count != groups.Length)
        {
            throw new InvalidOperationException("Repeated provisioning created duplicate subscriptions.");
        }

        foreach (var eventName in groups.SelectMany(group => group.EventNames).Distinct(StringComparer.Ordinal))
        {
            await sns.PublishAsync(new PublishRequest
            {
                TopicArn = topicArn,
                Message = eventName,
                MessageAttributes = new Dictionary<string, Amazon.SimpleNotificationService.Model.MessageAttributeValue>
                {
                    ["eventName"] = new() { DataType = "String", StringValue = eventName }
                }
            });
        }

        foreach (var group in groups)
        {
            var actual = new HashSet<string>(StringComparer.Ordinal);
            while (true)
            {
                var received = await sqs.ReceiveMessageAsync(new ReceiveMessageRequest
                {
                    QueueUrl = queues[group.QueueName],
                    WaitTimeSeconds = 2,
                    MaxNumberOfMessages = 10,
                    VisibilityTimeout = 30
                });
                if (received.Messages is not { Count: > 0 })
                {
                    break;
                }
                foreach (var message in received.Messages)
                {
                    if (!actual.Add(message.Body))
                    {
                        throw new InvalidOperationException($"Duplicate delivery to {group.QueueName} for {message.Body}.");
                    }
                    await sqs.DeleteMessageAsync(queues[group.QueueName], message.ReceiptHandle);
                }
            }
            if (!actual.SetEquals(group.EventNames))
            {
                throw new InvalidOperationException($"Unexpected filtered delivery to {group.QueueName}: expected [{string.Join(", ", group.EventNames)}], received [{string.Join(", ", actual)}].");
            }
        }
        Console.WriteLine("Verified filtered SNS-to-SQS fan-out for every configured event.");
    }
    finally
    {
        await sns.DeleteTopicAsync(new DeleteTopicRequest { TopicArn = topicArn });
        foreach (var queue in queues.Values)
        {
            await sqs.DeleteQueueAsync(new DeleteQueueRequest { QueueUrl = queue });
        }
    }
}

static string RequiredEnvironment(string name) =>
    Environment.GetEnvironmentVariable(name) is { Length: > 0 } value
        ? value
        : throw new InvalidOperationException($"{name} must be set.");

static async Task WaitUntilReadyAsync(Uri endpoint, string certificate, string credentials, EmulatorHttpClientFactory factory)
{
    using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(90));
    Exception? lastError = null;
    while (!timeout.IsCancellationRequested)
    {
        if (File.Exists(certificate) && File.Exists(credentials))
        {
            try
            {
                using var client = factory.CreateClient();
                var response = await client.GetStringAsync(new Uri(endpoint, "/__admin/health"), timeout.Token);
                if (response == "ok")
                {
                    return;
                }
                lastError = new InvalidOperationException($"Unexpected emulator health response: {response}");
            }
            catch (Exception ex) when (ex is HttpRequestException or IOException)
            {
                lastError = ex;
            }
            catch (OperationCanceledException) when (timeout.IsCancellationRequested)
            {
                break;
            }
        }
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(1), timeout.Token);
        }
        catch (OperationCanceledException) when (timeout.IsCancellationRequested)
        {
            break;
        }
    }
    throw new InvalidOperationException("AWS emulator did not become ready.", lastError);
}

internal sealed class EmulatorHttpClientFactory(string certificatePath) : Amazon.Runtime.HttpClientFactory
{
    public override HttpClient CreateHttpClient(IClientConfig clientConfig) => CreateClient();

    public HttpClient CreateClient()
    {
        var handler = new HttpClientHandler
        {
            UseProxy = false,
            AllowAutoRedirect = false,
            ServerCertificateCustomValidationCallback = (_, certificate, _, errors) =>
            {
                if (certificate is null || (errors & ~SslPolicyErrors.RemoteCertificateChainErrors) != 0)
                {
                    return false;
                }
                using var ca = X509Certificate2.CreateFromPem(File.ReadAllText(certificatePath));
                using var chain = new X509Chain();
                chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
                chain.ChainPolicy.CustomTrustStore.Add(ca);
                chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck;
                return chain.Build(certificate);
            }
        };
        return new HttpClient(handler);
    }
}

internal sealed record ConsumerGroup(string QueueName, string[] EventNames);
