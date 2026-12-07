using System.Runtime.InteropServices;
using Microsoft.Extensions.Configuration;

namespace Cats.AppHost.Extensions;

internal static partial class AwsEmulatorExtensions
{
    public static void AddCatsAwsEmulator(this IDistributedApplicationBuilder builder)
    {
        var port = builder.Configuration.GetValue("Features:AwsEmulator:Port", 9297);
        if (port is < 1 or > 65535)
        {
            throw new InvalidOperationException("Features:AwsEmulator:Port must be between 1 and 65535.");
        }

        var home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        if (string.IsNullOrEmpty(home))
        {
            throw new InvalidOperationException("A user profile directory is required for AWS Emulator.");
        }

        var directory = Path.Combine(home, ".cats", "aws-emulator");
        Directory.CreateDirectory(directory);

        var emulator = builder.AddDockerfile("aws-emulator", "./AwsEmulator")
            .WithBindMount(directory, "/home/emulator/.aws/emulator")
            .WithArgs("-p", port.ToString())
            .WithContainerRuntimeArgs("--memory=2g", "--memory-swap=2g")
            .WithEndpoint(port: port, targetPort: port, scheme: "https", name: "https");

        if (OperatingSystem.IsLinux())
        {
            emulator.WithContainerRuntimeArgs("--user", $"{GetEffectiveUserId()}:{GetEffectiveGroupId()}");
        }

        var endpoint = $"https://127.0.0.1:{port}";
        builder.AddProject<Projects.Cats_AwsEmulatorSetup>("aws-emulator-setup")
            .WithEnvironment("CATS_AWS_EMULATOR_ENDPOINT", endpoint)
            .WithEnvironment("CATS_AWS_EMULATOR_FILES", Path.Combine(directory, port.ToString()))
            .WaitFor(emulator);
    }

    [LibraryImport("libc", EntryPoint = "geteuid")]
    private static partial uint GetEffectiveUserId();

    [LibraryImport("libc", EntryPoint = "getegid")]
    private static partial uint GetEffectiveGroupId();
}
