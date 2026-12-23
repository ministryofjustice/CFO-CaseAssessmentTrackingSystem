using Microsoft.Extensions.Options;
using Projects;

namespace Cats.AppHost.Extensions;

internal static class DatabaseExtensions
{
    #pragma warning disable ASPIRERESOURCETRAITS001 // Type is for evaluation purposes only and is subject to change or removal in future updates. Suppress this diagnostic to proceed.

    internal static IResourceBuilder<SqlServerServerResource> AddCatsSqlServer(
        this IDistributedApplicationBuilder builder,
        IResourceBuilder<ParameterResource> password) => builder.AddSqlServer("sql", password, 61744)
            .WithDataVolume("cats-database-volume")
            .WithLifetime(ContainerLifetime.Persistent)
            .WithEndpointProxySupport(false)
            // 2022-CU26-ubuntu-22.04
            .WithImageSHA256("ba4c8329f48fb8f02e1416be6a930ebfd71268caee78aa985f3af4315e457c89");

    internal static CatsDatabaseResources AddCatsDatabases(
        this IDistributedApplicationBuilder builder,
        IResourceBuilder<SqlServerServerResource> sqlServer
    )
    {

        var catsDb = sqlServer.AddDatabase("CatsDb")
                        .WithDisplayOrder(500);

        var schema = builder.AddSqlProject("cats-schema", "../../Database/CatsDb/CatsDb.sqlproj", "Debug")
                        .WithDisplayOrder(499)
                        .WithReference(catsDb)
                        .WithConfigureDacDeployOptions(options =>
                            {
                                options.BlockOnPossibleDataLoss = false;
                            })
                            .WithSkipWhenDeployed();

        var seeding = builder.AddDotnetProject("cats-seeding", "../../DatabaseSeeding/DatabaseSeeding.csproj")
            .WithDisplayOrder(501)
            .WithReference(catsDb)
            .WaitForCompletion(schema);

        return new CatsDatabaseResources(new CatsDatabaseResource(catsDb, schema, seeding));
    }

    #pragma warning restore ASPIRERESOURCETRAITS001 // Type is for evaluation purposes only and is subject to change or removal in future updates. Suppress this diagnostic to proceed.
}