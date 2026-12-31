
using Cfo.Cats.Application.Common.Interfaces;
using Cfo.Cats.Application.Common.Mediator;
using Cfo.Cats.Application.Features.HelpLinks;
using Cfo.Cats.Application.Features.Labels;
using Cfo.Cats.Application.Features.ManagementInformation;
using Cfo.Cats.Application.Features.ManagementInformation.Providers;
using Cfo.Cats.Application.Features.ParticipantLabels;
using Cfo.Cats.Application.Features.Participants.Services;
using Cfo.Cats.Application.Features.PerformanceManagement.Providers;
using Cfo.Cats.Application.Pipeline;
using Cfo.Cats.Application.Pipeline.ValidationSpecifications;
using Cfo.Cats.Domain.HelpLinks;
using Cfo.Cats.Domain.Labels;
using Cfo.Cats.Domain.ParticipantLabels;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Cfo.Cats.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        var applicationAssembly = Assembly.GetExecutingAssembly();

        var mapsterConfig = new TypeAdapterConfig();
        mapsterConfig.Scan(applicationAssembly);
        services.AddSingleton(mapsterConfig);
        services.AddScoped<IMapper, ServiceMapper>();
        services.AddValidatorsFromAssembly(applicationAssembly);

        services.AddCortexMediator(new[] { typeof(DependencyInjection) }, config =>
        {
            config.AddOpenCommandPipelineBehavior(typeof(CommandTraceMetricsBehaviour<,>));
            config.AddOpenQueryPipelineBehavior(typeof(QueryTraceMetricsBehaviour<,>));
            config.AddOpenCommandPipelineBehavior(typeof(CommandValidationBehaviour<,>));
            config.AddOpenQueryPipelineBehavior(typeof(QueryValidationBehaviour<,>));
            config.AddOpenCommandPipelineBehavior(typeof(CommandUnhandledExceptionBehaviour<,>));
            config.AddOpenQueryPipelineBehavior(typeof(QueryUnhandledExceptionBehaviour<,>));
            // config.AddOpenQueryPipelineBehavior(typeof(MemoryCacheBehaviour<,>)); // issues with caching means we need to turn it off for now
            config.AddOpenCommandPipelineBehavior(typeof(CommandSessionValidatingBehaviour<,>));
            config.AddOpenQueryPipelineBehavior(typeof(QuerySessionValidatingBehaviour<,>));
            config.AddOpenCommandPipelineBehavior(typeof(CommandAuthorizationBehaviour<,>));
            config.AddOpenQueryPipelineBehavior(typeof(QueryAuthorizationBehaviour<,>));
            // config.AddOpenCommandPipelineBehavior(typeof(CacheInvalidationBehaviour<,>)); // issues with caching means we need to turn it off for now
            config.AddOpenCommandPipelineBehavior(typeof(CommandTransactionBehaviour<,>));
            config.AddOpenQueryPipelineBehavior(typeof(QueryTransactionBehaviour<,>));
            config.AddOpenQueryPipelineBehavior(typeof(AccessAuditingBehaviour<,>));
            config.AddOpenQueryPipelineBehavior(typeof(AccessValidationBehaviour<,>));
        });
        services.Replace(ServiceDescriptor.Scoped<IMediator, SequentialNotificationMediator>());

        // Register a factory for creating new instances of Mediator with a new scope
        services.AddTransient<Func<IMediator>>(sp =>
        {
            return () =>
            {
                var scope = sp.CreateScope();
                return scope.ServiceProvider.GetRequiredService<IMediator>();
            };
        });

        services.AddLazyCache();

        services.AddScoped<ICumulativeProvider, CumulativeProvider>();

        services.Scan(scan => scan.FromAssemblyOf<AccessValidationSpecification>()
            .AddClasses(classes => classes.AssignableTo<AccessValidationSpecification>())
            .As<AccessValidationSpecification>()
            .WithScopedLifetime());

        services.Scan(scan => scan
            .FromAssemblyOf<IPertinentEventProvider>()
            .AddClasses(classes => classes.AssignableTo<IPertinentEventProvider>())
            .As<IPertinentEventProvider>()
            .WithScopedLifetime());

        services.AddScoped<ILabelCounter, LabelCounter>();
        services.AddScoped<IParticipantLabelsCounter, ParticipantLabelsCounter>();
        services.AddScoped<IHelpLinkCounter, HelpLinkCounter>();
        services.AddScoped<IReturnedParticipantOwnerResolver, ReturnedParticipantOwnerResolver>();

        return services;
    }
}
