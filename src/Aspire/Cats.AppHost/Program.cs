using Cats.AppHost.Extensions;
using Microsoft.Extensions.Configuration;

var builder = DistributedApplication.CreateBuilder(args);

var sqlPassword = builder.AddParameter("sqlPassword", secret: true);

var sql = builder.AddCatsSqlServer(sqlPassword);

var databases = builder.AddCatsDatabases(sql);

var rabbit = builder.AddMessageBroker();

if (builder.ExecutionContext.IsRunMode &&
    builder.Configuration.GetValue<bool>("Features:AwsEmulator:Enabled"))
{
    builder.AddCatsAwsEmulator();
}

builder.AddCatsServices(
    rabbit,
    databases);

builder.Build().Run();