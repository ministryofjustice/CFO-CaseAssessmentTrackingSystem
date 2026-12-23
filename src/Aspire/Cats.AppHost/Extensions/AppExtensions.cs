using Aspire.Hosting.Dotnet;
using Microsoft.Extensions.Configuration;

namespace Cats.AppHost.Extensions;

internal static class AppExtensions
{
    #pragma warning disable ASPIRERESOURCETRAITS001 // Type is for evaluation purposes only and is subject to change or removal in future updates. Suppress this diagnostic to proceed.

    public static IDistributedApplicationBuilder AddCatsServices(
        this IDistributedApplicationBuilder builder,
        IResourceBuilder<RabbitMQServerResource> rabbit,
        CatsDatabaseResources databases)
    {
        var useWorkerForJobs = string.Equals(builder.Configuration["Features:UseWorkerForJobs"], "true", StringComparison.OrdinalIgnoreCase);
        var useWorkerForConsumers = string.Equals(builder.Configuration["Features:UseWorkerForConsumers"], "true", StringComparison.OrdinalIgnoreCase);
        var redisEnabled = string.Equals(builder.Configuration["Features:Redis:Enabled"], "true", StringComparison.OrdinalIgnoreCase);
        var useRedisSignalRBackplane = string.Equals(builder.Configuration["Features:Redis:SignalRBackplane"], "true", StringComparison.OrdinalIgnoreCase);
        var useRedisSessionStore = string.Equals(builder.Configuration["Features:Redis:SessionStore"], "true", StringComparison.OrdinalIgnoreCase);
        var useDmsHardLinkApi = string.Equals(builder.Configuration["Features:UseDmsHardLinkApi"], "true", StringComparison.OrdinalIgnoreCase);
        var enablePresenceHub = string.Equals(builder.Configuration["Features:PresenceHub:Enabled"], "true", StringComparison.OrdinalIgnoreCase);
        var relayUserPresenceNotifications = string.Equals(builder.Configuration["Features:PresenceHub:RelayUserPresenceNotifications"], "true", StringComparison.OrdinalIgnoreCase);
        var enablePrometheusScrapingEndpoint = string.Equals(builder.Configuration["Features:EnablePrometheusScrapingEndpoint"], "true", StringComparison.OrdinalIgnoreCase);
        var replicaCount = int.TryParse(builder.Configuration["Replicas"], out var n) ? n : 1;

        var cats = builder.AddDotnetProject("cats-ui", "../../Server.UI/Server.UI.csproj")
            .WithDisplayOrder(1000)
            .WithCatsDatabaseReference(databases.CatsDb)
            .WithEnvironment("Features__UseWorkerForJobs", useWorkerForJobs.ToString().ToLowerInvariant())
            .WithEnvironment("Features__UseWorkerForConsumers", useWorkerForConsumers.ToString().ToLowerInvariant())
            .WithEnvironment("Features__Redis__Enabled", redisEnabled.ToString().ToLowerInvariant())
            .WithEnvironment("Features__Redis__SignalRBackplane", useRedisSignalRBackplane.ToString().ToLowerInvariant())
            .WithEnvironment("Features__Redis__SessionStore", useRedisSessionStore.ToString().ToLowerInvariant())
            .WithEnvironment("Features__UseDmsHardLinkApi", useDmsHardLinkApi.ToString().ToLowerInvariant())
            .WithEnvironment("Features__PresenceHub__Enabled", enablePresenceHub.ToString().ToLowerInvariant())
            .WithEnvironment("Features__PresenceHub__RelayUserPresenceNotifications", relayUserPresenceNotifications.ToString().ToLowerInvariant())
            .WithEnvironment("Features__EnablePrometheusScrapingEndpoint", enablePrometheusScrapingEndpoint.ToString().ToLowerInvariant())
            .WithDmsConfiguration(builder.Configuration)
            .WithAwsConfiguration(builder.Configuration)
            .WithReference(rabbit)
            .WaitFor(rabbit);

        if (replicaCount > 1)
        {
            cats.WithReplicas(replicaCount);
        }

        if (redisEnabled)
        {
            var redis = builder.AddCatsRedis();

            cats.WithReference(redis)
                .WaitFor(redis);
        }

        if (useWorkerForJobs)
        {
            var worker = builder.AddDotnetProject("cats-worker", "../../Worker/Worker.csproj")
                .WithDisplayOrder(601)
                .WithCatsDatabaseReference(databases.CatsDb)
                .WithDmsConfiguration(builder.Configuration)
                .WithAwsConfiguration(builder.Configuration)
                .WithReference(rabbit)
                .WaitFor(rabbit);

            // Give CATS a reference to the Worker so it can resolve the Worker's
            // job management API via Aspire service discovery ("https+http://cats-worker").
            cats.WithReference(worker);
        }

        if (useWorkerForConsumers)
        {
            builder.AddDotnetProject("cats-consumer", "../../Cats.Consumers/Cats.Consumers.csproj")
                .WithDisplayOrder(600)
                .WithCatsDatabaseReference(databases.CatsDb)
                .WithDmsConfiguration(builder.Configuration)
                .WithAwsConfiguration(builder.Configuration)
                .WithReplicas(4) // Use 4 replicas to simulate a few processes for management.
                .WithReference(rabbit)
                .WaitFor(rabbit);
        }

        return builder;
    }

    private static IResourceBuilder<DotnetProjectResource> WithCatsDatabaseReference(
        this IResourceBuilder<DotnetProjectResource> builder,
        CatsDatabaseResource database)
    {
        builder.WithReference(database.DatabaseResource)
            .WaitForCompletion(database.SeedingProjectResource);

        return builder;
    }

    private static IResourceBuilder<DotnetProjectResource> WithDmsConfiguration(
        this IResourceBuilder<DotnetProjectResource> builder,
        IConfiguration configuration)
    {
        string[] keys = ["ApplicationUrl", "ApiKey", "ClientCertBase64", "ClientCertPassword"];

        return builder.WithSecretsConfiguration(configuration, "DMS", keys);
    }

    private static IResourceBuilder<DotnetProjectResource> WithAwsConfiguration(
        this IResourceBuilder<DotnetProjectResource> builder,
        IConfiguration configuration)
    {
        string[] keys = ["AccessKey", "SecretKey", "Region", "Bucket", "RootFolder"];

        return builder.WithSecretsConfiguration(configuration, "AWS", keys);
    }

    private static IResourceBuilder<DotnetProjectResource> WithSecretsConfiguration(
        this IResourceBuilder<DotnetProjectResource> builder,
        IConfiguration configuration,
        string parentKey,
        string[] keys)
    {
        foreach (var key in keys)
        {
            var value = configuration[$"{parentKey}:{key}"];

            if (!string.IsNullOrEmpty(value))
            {
                builder.WithEnvironment($"{parentKey}__{key}", value);
            }
        }

        return builder;
    }

    public static IResourceBuilder<RabbitMQServerResource> AddMessageBroker(
        this IDistributedApplicationBuilder builder)
    {
        var rabbit = builder.AddRabbitMQ("rabbit", port: 5672)
            // 4.3.0-management-alpine
            .WithImageSHA256("1a43764bdcf116542e7c8c794adc67c79461727da16d474e9e21483fe7f716d3")
            .WithDataVolume("cats-message-broker-volume")
            .WithLifetime(ContainerLifetime.Persistent)
            .WithHttpEndpoint(port: 15672, targetPort: 15672)
            .WithDisplayOrder(100);

        return rabbit;
    }

    public static IResourceBuilder<RedisResource> AddCatsRedis(
        this IDistributedApplicationBuilder builder)
    {
        var redis = builder.AddRedis("redis")
            // 7.4-alpine
            .WithImageSHA256("b1addbe72465a718643cff9e60a58e6df1841e29d6d7d60c9a85d8d72f08d1a7")
            .WithDataVolume("cats-cache-volume")
            .WithLifetime(ContainerLifetime.Persistent)
            .WithDisplayOrder(50);

        return redis;
    }
    #pragma warning restore ASPIRERESOURCETRAITS001 // Type is for evaluation purposes only and is subject to change or removal in future updates. Suppress this diagnostic to proceed.
}