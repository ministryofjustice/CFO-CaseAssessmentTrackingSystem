using System.Security.Cryptography.X509Certificates;
using Amazon.Runtime;
using Amazon.S3;
using Cfo.Cats.Application.Common.Configuration;
using Cfo.Cats.Application.Common.Interfaces.Contracts;
using Cfo.Cats.Application.Common.Interfaces.Initiatives;
using Cfo.Cats.Application.Common.Interfaces.Locations;
using Cfo.Cats.Application.Common.Interfaces.MultiTenant;
using Cfo.Cats.Application.Common.Interfaces.Serialization;
using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.Features.Identity.Notifications.IdentityEvents;
using Cfo.Cats.Application.Features.ManagementInformation.IntegrationEventHandlers;
using Cfo.Cats.Application.Features.Participants.MessageBus;
using Cfo.Cats.Domain.Identity;
using Cfo.Cats.Domain.Labels;
using Cfo.Cats.Domain.ParticipantLabels;
using Cfo.Cats.Domain.HelpLinks;
using Cfo.Cats.Domain.Announcements;
using Cfo.Cats.Domain.Entities.Administration;
using Cfo.Cats.Infrastructure.Configurations;
using Cfo.Cats.Infrastructure.Jobs;
using Cfo.Cats.Infrastructure.Persistence.Converters;
using Cfo.Cats.Infrastructure.Persistence.Interceptors;
using Cfo.Cats.Infrastructure.Persistence.Repositories;
using Cfo.Cats.Infrastructure.Services.Candidates;
using Cfo.Cats.Infrastructure.Services.Contracts;
using Cfo.Cats.Infrastructure.Services.Initiatives;
using Cfo.Cats.Infrastructure.Services.Delius;
using Cfo.Cats.Infrastructure.Services.HmppsExternalApi;
using Cfo.Cats.Infrastructure.Services.Jobs;
using Cfo.Cats.Infrastructure.Services.Locations;
using Cfo.Cats.Infrastructure.Services.MessageHandling;
using Cfo.Cats.Infrastructure.Services.MultiTenant;
using Cfo.Cats.Infrastructure.Services.OffLoc;
using Cfo.Cats.Infrastructure.Services.Ordnance;
using Cfo.Cats.Infrastructure.Services.Serialization;
using Dapper;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.Configuration;
using Quartz;
using Rebus.Activation;
using Rebus.Bus;
using Rebus.Config;
using Rebus.Handlers;
using ZiggyCreatures.Caching.Fusion;
using Cfo.Cats.Application.Features.Identity.MessageBus;
using ZiggyCreatures.Caching.Fusion.Serialization.SystemTextJson;
using ZiggyCreatures.Caching.Fusion.Backplane.StackExchangeRedis;
using Microsoft.Extensions.Caching.StackExchangeRedis;
using Cfo.Cats.Infrastructure.Services.Targets;
using Cfo.Cats.Application.Features.ManagementInformation;

namespace Cfo.Cats.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        services.AddSettings(configuration, environment)
            .AddDatabase(configuration)
            .AddServices(configuration);

        services.AddAuthenticationService(configuration)
            .AddFusionCacheService(configuration);

        // Run the Rebus message consumers in CATS only when a separate consumer Worker process is not handling them.
        // When Features:UseWorkerForConsumers is set, the Cats.Consumers worker hosts these consumers instead (see AddConsumerInfrastructure).
        if (!configuration.IsFeatureEnabled(FeatureSections.UseWorkerForConsumers))
        {
            services.AddMessageConsumers(configuration);
        }

        services.AddCatsConsumer();

        services.AddSingleton<ISessionService, SessionService>();

        services.AddScoped<INetworkIpProvider, NetworkIpProvider>();

        services.AddScoped<INotificationHandler<IdentityAuditNotification>, IdentityCacheClearanceHandler>();

        // Run Quartz in CATS only when a separate Worker process is not handling jobs
        if (!configuration.IsFeatureEnabled(FeatureSections.UseWorkerForJobs))
        {
            services.AddQuartzJobsAndTriggers(configuration);
            // In-process implementation: talks directly to the local Quartz scheduler
            services.AddScoped<IJobManagementService, QuartzJobManagementService>();
        }
        else
        {
            // Remote implementation: delegates to the Worker's job management REST API.
            // The base URL is resolved via Aspire service discovery ("cats-worker") by default,
            // or overridden with WorkerOptions:BaseUrl for non-Aspire deployments.
            services.AddHttpClient<IJobManagementService, WorkerJobManagementService>(client =>
            {
                var baseUrl = configuration["WorkerOptions:BaseUrl"] ?? "https+http://cats-worker";
                client.BaseAddress = new Uri(baseUrl);
            });
        }

        return services;
    }

    /// <summary>
    /// Registers infrastructure services required by the standalone jobs Worker process.
    /// Use this instead of <see cref="AddInfrastructure"/> when hosting Quartz jobs in a separate Worker.
    /// Does not register Rebus consumer background services or web-specific services.
    /// </summary>
    public static IServiceCollection AddWorkerInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        services.AddSettings(configuration, environment)
            .AddDatabase(configuration)
            .AddServices(configuration)
            .AddAuthenticationService(configuration, registerInteractiveServices: false)
            .AddFusionCacheService(configuration);

        // Localization services are required by FluentValidation validators in the Application layer
        // that inject IStringLocalizer<T>. In the Worker there are no UI resources, so the default
        // no-op localizer (which returns the resource key) is sufficient.
        services.AddLocalization();

        // IHttpContextAccessor is required by CurrentUserService (used by EF interceptors).
        // In a Worker context it returns null for all user properties, which is acceptable for background jobs.
        services.AddHttpContextAccessor();
        services.AddScoped<INetworkIpProvider, NetworkIpProvider>();

        // Quartz always runs in the jobs Worker
        services.AddQuartzJobsAndTriggers(configuration);

        // In-process implementation for the Worker's own job management API endpoints
        services.AddScoped<IJobManagementService, QuartzJobManagementService>();

        return services;
    }

    /// <summary>
    /// Registers infrastructure services required by the standalone Cats.Consumers process.
    /// Use this instead of <see cref="AddInfrastructure"/> when hosting the Rebus message consumers in a separate Worker.
    /// Does not register Quartz jobs, the job management API, or web-specific services.
    /// </summary>
    public static IServiceCollection AddConsumerInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        services.AddSettings(configuration, environment)
            .AddDatabase(configuration)
            .AddServices(configuration)
            .AddAuthenticationService(configuration, registerInteractiveServices: false)
            .AddFusionCacheService(configuration);

        // Localization services are required by FluentValidation validators in the Application layer
        // that inject IStringLocalizer<T>. In the consumer there are no UI resources, so the default
        // no-op localizer (which returns the resource key) is sufficient.
        services.AddLocalization();

        // IHttpContextAccessor is required by CurrentUserService (used by EF interceptors).
        // In a consumer context it returns null for all user properties, which is acceptable for background processing.
        services.AddHttpContextAccessor();
        services.AddScoped<INetworkIpProvider, NetworkIpProvider>();

        // Register a minimal set of Identity services required by the message consumers.
        services.AddScoped<IHandleMessages, SyncParticipantCommandHandler>();
        services.AddScoped<IHandleMessages, NotifyInactiveUserCommandHandler>();

        // Host the Rebus message consumers here.
        services.AddMessageConsumers(configuration);

        return services;
    }

    /// <summary>
    /// Registers the Rebus message consumer handlers (all <see cref="IHandleMessages{TMessage}"/>
    /// implementations from the Application assembly) and the background services that host them.
    /// This runs either in Server.UI or in the standalone Consumers process depending on Features:UseWorkerForConsumers.
    /// Which hosted services run is controlled by <c>Consumers:Include</c> / <c>Consumers:Exclude</c>.
    /// </summary>
    private static IServiceCollection AddMessageConsumers(this IServiceCollection services, IConfiguration configuration)
    {
        var selectionOptions = configuration.GetSection(ConsumerSelectionOptions.Key).Get<ConsumerSelectionOptions>() ?? new();
        var enabled = ConsumerSelection.Resolve(selectionOptions);

        var handlerTypes = typeof(SyncParticipantCommandHandler).Assembly
            .GetTypes()
            .Where(t => t.IsAbstract == false && t.GetInterfaces()
                .Any(i => i.IsGenericType && i.GetGenericTypeDefinition() == typeof(IHandleMessages<>)));

        foreach (var handler in handlerTypes)
        {
            services.AddScoped(handler);
        }

        if (enabled.Contains(ConsumerNames.Overnight))
        {
            services.AddHostedService<OvernightBackgroundService>();
        }

        if (enabled.Contains(ConsumerNames.Tasks))
        {
            services.AddHostedService<TasksBackgroundService>();
        }

        if (enabled.Contains(ConsumerNames.Payment))
        {
            services.AddHostedService<PaymentBackgroundService>();
        }

        if (enabled.Contains(ConsumerNames.Documents))
        {
            services.AddHostedService<DocumentsBackgroundService>();
        }

        if (enabled.Contains(ConsumerNames.Telemetry))
        {
            services.AddHostedService<TelemetryBackgroundService>();
        }

        services.AddHostedService(sp => new ConsumerSelectionLogger(
            sp.GetRequiredService<ILogger<ConsumerSelectionLogger>>(), enabled));

        return services;
    }

    /// <summary>
    /// This is a special consumer that should always run in CATS.
    /// It allows the UI to react to integration events (and each copy of CATS will react).
    /// </summary>
    public static IServiceCollection AddCatsConsumer(this IServiceCollection services)
    {
        services.AddScoped<ContractTargetsChangedConsumer>();
        services.AddHostedService<CatsBackgroundService>();
        return services;
    }

    private static IServiceCollection AddSettings(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment _)
    {
        services
            .Configure<IdentitySettings>(configuration.GetSection(IdentitySettings.Key))
            .AddSingleton(s => s.GetRequiredService<IOptions<IdentitySettings>>().Value)
            .AddSingleton<IIdentitySettings>(s =>
                s.GetRequiredService<IOptions<IdentitySettings>>().Value
            );
        
        services.Configure<AppConfigurationSettings>(configuration.GetSection(AppConfigurationSettings.Key))
            .AddSingleton(s => s.GetRequiredService<IOptions<AppConfigurationSettings>>().Value)
            .AddSingleton<IApplicationSettings>(s => s.GetRequiredService<IOptions<AppConfigurationSettings>>().Value);

        services
            .Configure<DatabaseSettings>(configuration.GetSection(DatabaseSettings.Key))
            .AddSingleton(s => s.GetRequiredService<IOptions<DatabaseSettings>>().Value);

        services.Configure<RightToWorkSettings>(configuration.GetSection(RightToWorkSettings.Key))
            .AddSingleton(s => s.GetRequiredService<IOptions<RightToWorkSettings>>().Value)
            .AddSingleton<IRightToWorkSettings>(s =>
                s.GetRequiredService<RightToWorkSettings>()
            );

        services.Configure<RabbitSettings>(configuration.GetSection("RabbitSettings"));

        services.Configure<OvernightServiceSettings>(configuration.GetSection("OvernightServiceSettings"));

        services.Configure<SuspiciousLoginMonitoringOptions>(configuration.GetSection(SuspiciousLoginMonitoringOptions.Key));

        services.AddOptions<OutcomeQualityDipSampleSettings>()
            .BindConfiguration(OutcomeQualityDipSampleSettings.Key)
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.Configure<DocumentExportOptions>(options => {
            options.TemplateDirectory = Path.Combine(
                    AppContext.BaseDirectory,
                    "Files",
                    "Templates"
                );
        });
            

        services.AddSingleton<IBus>(sp =>
        {
            var rabbitSettings = sp.GetRequiredService<IOptions<RabbitSettings>>().Value;
            var loggerFactory = sp.GetRequiredService<ILoggerFactory>();

            return Configure.With(new BuiltinHandlerActivator())
                .Logging(l => l.MicrosoftExtensionsLogging(loggerFactory))
                .Transport(t => t.UseRabbitMqAsOneWayClient(configuration.GetConnectionString("rabbit"))
                    .ExchangeNames(rabbitSettings.DirectExchange, rabbitSettings.TopicExchange))
                .Start();
        });

        // Create and start the singleton IBus during host startup (off any request path) so
        // the first publish from a Blazor circuit reuses an already-started bus and never
        // triggers Rebus's blocking connect on the render synchronisation context.
        services.AddHostedService<BusWarmupService>();

        return services;
    }

    private static IServiceCollection AddDatabase(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        services.AddScoped<ISaveChangesInterceptor, AuditableEntityInterceptor>();        

        services.AddDbContext<ApplicationDbContext>(
            (p, m) => {
                m.AddInterceptors(p.GetServices<ISaveChangesInterceptor>());
                m.UseSqlServer(configuration.GetConnectionString("CatsDb")!,
                    options =>
                    {
                        options.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery);
                    });
            });
        
        services.AddDbContextFactory<ApplicationDbContext>((serviceProvider, optionsBuilder) =>
        {
            optionsBuilder.AddInterceptors(serviceProvider.GetServices<ISaveChangesInterceptor>());
            optionsBuilder.UseSqlServer(configuration.GetConnectionString("CatsDb")!,
                options =>
                {
                    options.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery);
                });
        }, ServiceLifetime.Scoped);

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped<IApplicationDbContext, ApplicationDbContext>();

        services.AddScoped<IDomainEventDispatcher, DomainEventDispatcher>();
        
        services.AddScoped<ISqlConnectionFactory, SqlConnectionFactory>(sp =>
        {
            var config = sp.GetRequiredService<IConfiguration>();
            var connectionString = config.GetConnectionString("CatsDb") ?? throw new InvalidOperationException("Connection string not found");

            return new SqlConnectionFactory(connectionString);
        });

        services.AddScoped<ILabelRepository, LabelRepository>();
        services.AddScoped<IParticipantLabelRepository, ParticipantLabelRepository>();
        services.AddScoped<IInitiativeRepository, InitiativeRepository>();
        services.AddScoped<IHelpLinkRepository, HelpLinkRepository>();
        services.AddScoped<IAnnouncementRepository, AnnouncementRepository>();
        
        SqlMapper.AddTypeHandler(typeof(LabelScope), new SmartEnumIntHandler<LabelScope>());
        
        return services;
    }

    private static IServiceCollection AddServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddSingleton<PicklistService>()
            .AddSingleton<IPicklistService>(sp => {
                var service = sp.GetRequiredService<PicklistService>();
                var cache = sp.GetRequiredService<IFusionCache>();
                var logger = sp.GetRequiredService<ILogger<CachingPicklistService>>();

                return new CachingPicklistService(cache, service, logger);
            })
            .AddSingleton<TenantService>()
            .AddSingleton<ITenantService>(sp =>
            {
                var service = sp.GetRequiredService<TenantService>();
                var cache = sp.GetRequiredService<IFusionCache>();
                var logger = sp.GetRequiredService<ILogger<CachingTenantService>>();

                return new CachingTenantService(cache, service, logger);
            })
            .AddSingleton<LocationService>()
            .AddSingleton<ILocationService>(sp =>
            {
                var service = sp.GetRequiredService<LocationService>();
                var cache = sp.GetRequiredService<IFusionCache>();
                var logger = sp.GetRequiredService<ILogger<CachingLocationService>>();

                return new CachingLocationService(cache, service, logger);
            })
            .AddSingleton<ContractService>()
            .AddSingleton<IContractService>(sp =>
            {
                var service = sp.GetRequiredService<ContractService>();
                var cache = sp.GetRequiredService<IFusionCache>();
                var logger = sp.GetRequiredService<ILogger<CachingContractService>>();

                return new CachingContractService(cache, service, logger);
            })
            .AddSingleton<InitiativeService>()
            .AddSingleton<IInitiativeService>(sp =>
            {
                var service = sp.GetRequiredService<InitiativeService>();
                var cache = sp.GetRequiredService<IFusionCache>();
                var logger = sp.GetRequiredService<ILogger<CachingInitiativeService>>();

                return new CachingInitiativeService(cache, service, logger);
            })
            .AddSingleton<UserService>()
            .AddSingleton<IUserService>(sp =>
            {
                var service = sp.GetRequiredService<UserService>();
                var cache = sp.GetRequiredService<IFusionCache>();
                var logger = sp.GetRequiredService<ILogger<CachingUserService>>();

                return new CachingUserService(cache, service, logger);
            });

        services.AddSingleton<EfTargetsProvider>();
        services.AddSingleton<ITargetsProvider>( sp =>
        {
           var service = sp.GetRequiredService<EfTargetsProvider>(); 
           var cache = sp.GetRequiredService<IFusionCache>();
           var logger = sp.GetRequiredService<ILogger<CachingTargetsProvider>>();

           return new CachingTargetsProvider(cache, service, logger);
        }); 

        services.Configure<NotifyOptions>(configuration.GetSection(NotifyOptions.Notify));

        var options = configuration.GetAWSOptions();

        var accessKey = configuration.GetValue<string>("AWS:AccessKey");
        var secretKey = configuration.GetValue<string>("AWS:SecretKey");

        if (string.IsNullOrEmpty(accessKey) != string.IsNullOrEmpty(secretKey))
        {
            throw new InvalidOperationException(
                "AWS configuration is invalid: both AWS:AccessKey and AWS:SecretKey must be set together, or neither should be set.");
        }

        if (string.IsNullOrEmpty(accessKey) is false && string.IsNullOrEmpty(secretKey) is false)
        {
            options.Credentials = new BasicAWSCredentials(accessKey, secretKey);
        }

        services.AddDefaultAWSOptions(options);
        services.AddAWSService<IAmazonS3>();

        services.Configure<DmsOptions>(configuration.GetSection(DmsOptions.Dms));

        services.AddHttpClient<ICandidateService, CandidateService>((provider, client) =>
            {
                var dmsOptions = provider.GetRequiredService<IOptions<DmsOptions>>().Value;
                client.DefaultRequestHeaders.Add("X-API-KEY", dmsOptions.ApiKey);
                client.BaseAddress = new Uri(dmsOptions.ApplicationUrl);
            })
            .ConfigurePrimaryHttpMessageHandler(provider =>
                ConfigureDmsClientCertificate(provider.GetRequiredService<IOptions<DmsOptions>>().Value));

        services.AddHttpClient<OfflocService>((provider, client) =>
            {
                var dmsOptions = provider.GetRequiredService<IOptions<DmsOptions>>().Value;
                client.DefaultRequestHeaders.Add("X-API-KEY", dmsOptions.ApiKey);
                client.BaseAddress = new Uri(dmsOptions.ApplicationUrl);
            })
            .ConfigurePrimaryHttpMessageHandler(provider =>
                ConfigureDmsClientCertificate(provider.GetRequiredService<IOptions<DmsOptions>>().Value));

        services.AddHttpClient<DeliusService>((provider, client) =>
            {
                var dmsOptions = provider.GetRequiredService<IOptions<DmsOptions>>().Value;
                client.DefaultRequestHeaders.Add("X-API-KEY", dmsOptions.ApiKey);
                client.BaseAddress = new Uri(dmsOptions.ApplicationUrl);
            })
            .ConfigurePrimaryHttpMessageHandler(provider =>
                ConfigureDmsClientCertificate(provider.GetRequiredService<IOptions<DmsOptions>>().Value));
        
        services.AddSingleton<IOfflocService>(sp =>
        {
            var offloc = sp.GetRequiredService<OfflocService>();
            var cache = sp.GetRequiredService<IFusionCache>();

            return new CachingOffLocService(cache, offloc);
        });

        services.AddSingleton<IDeliusService>(sp =>
        {
            var delius = sp.GetRequiredService<DeliusService>();
            var cache = sp.GetRequiredService<IFusionCache>();

            return new CachingDeliusService(cache, delius);
        });
        
        services.AddHttpClient<IAddressLookupService, AddressLookupService>((provider, client) =>
        {
            client.DefaultRequestHeaders.Add("key", configuration.GetRequiredValue("Ordnance:Places:ApiKey"));
            client.BaseAddress = new Uri(configuration.GetRequiredValue("Ordnance:Places:ApplicationUrl"));
        });

        services.Configure<HmppsExternalApiOptions>(configuration.GetSection(HmppsExternalApiOptions.HmppsExternalApi));

        // Experimental integration - only registered when explicitly enabled via feature flag.
        if (configuration.IsFeatureEnabled(FeatureSections.HmppsExternalApi))
        {
            services.AddHttpClient<IHmppsExternalApiService, HmppsExternalApiService>((provider, client) =>
                {
                    var hmppsExternalApiOptions = provider.GetRequiredService<IOptions<HmppsExternalApiOptions>>().Value;

                    client.BaseAddress = new Uri(hmppsExternalApiOptions.BaseUrl);

                    if (!string.IsNullOrWhiteSpace(hmppsExternalApiOptions.ApiKey))
                    {
                        client.DefaultRequestHeaders.Add("X-API-KEY", hmppsExternalApiOptions.ApiKey);
                    }
                })
                .ConfigurePrimaryHttpMessageHandler(provider =>
                {
                    var hmppsExternalApiOptions = provider.GetRequiredService<IOptions<HmppsExternalApiOptions>>().Value;
                    var handler = new HttpClientHandler();

                    if (!string.IsNullOrWhiteSpace(hmppsExternalApiOptions.ClientCertBase64)
                        && !string.IsNullOrWhiteSpace(hmppsExternalApiOptions.ClientCertPassword))
                    {
                        var pfxBytes = Convert.FromBase64String(hmppsExternalApiOptions.ClientCertBase64);
                        var certificate = X509CertificateLoader.LoadPkcs12(pfxBytes, hmppsExternalApiOptions.ClientCertPassword);
                        handler.ClientCertificates.Add(certificate);
                    }

                    return handler;
                });
        }

        return services
            .AddSingleton<ISerializer, SystemTextJsonSerializer>()
            .AddScoped<ICurrentUserService, CurrentUserService>()
            .AddSingleton<IUsageTracker, UsageTracker>()
            .AddScoped<ITenantProvider, TenantProvider>()
            .AddScoped<IValidationService, ValidationService>()
            .AddScoped<IDateTime, DateTimeService>()
            .AddScoped<ICommunicationsService, CommunicationsService>()
            .AddScoped<IExcelService, ExcelService>()
            .AddScoped<ICumulativeExcelService, CumulativeExcelService>()
            .AddScoped<IOutcomeQualityDipSampleExcelService, OutcomeQualityDipSampleExcelService>()
            .AddScoped<IUploadService, UploadService>();
    }

    /// <summary>
    /// Configures an <see cref="HttpClientHandler"/> with the DMS mTLS client certificate, when one has
    /// been provided. Shared across the <see cref="CandidateService"/>, <see cref="OfflocService"/> and
    /// <see cref="DeliusService"/> registrations, which all authenticate against DMS using the same
    /// certificate and API key.
    /// </summary>
    private static HttpClientHandler ConfigureDmsClientCertificate(DmsOptions dmsOptions)
    {
        var handler = new HttpClientHandler();

        if (!string.IsNullOrWhiteSpace(dmsOptions.ClientCertBase64)
            && !string.IsNullOrWhiteSpace(dmsOptions.ClientCertPassword))
        {
            var pfxBytes = Convert.FromBase64String(dmsOptions.ClientCertBase64);
            var certificate = X509CertificateLoader.LoadPkcs12(pfxBytes, dmsOptions.ClientCertPassword);
            handler.ClientCertificates.Add(certificate);
        }

        return handler;
    }

    private static IServiceCollection AddAuthenticationService(
        this IServiceCollection services,
        IConfiguration configuration,
        bool registerInteractiveServices = true)
    {
        var dataProtectionBuilder = services.AddDataProtection();

        if (registerInteractiveServices)
        {
            dataProtectionBuilder
                .PersistKeysToDbContext<ApplicationDbContext>()
                .SetApplicationName("Cats");
        }

        services.Configure<AllowlistOptions>(configuration.GetSection(nameof(AllowlistOptions)));

        services
            .AddIdentityCore<ApplicationUser>()
            .AddRoles<ApplicationRole>()
            .AddEntityFrameworkStores<ApplicationDbContext>()
            .AddUserManager<ApplicationUserManager>()
            //.AddSignInManager()
            .AddClaimsPrincipalFactory<ApplicationUserClaimsPrincipalFactory>()
            .AddDefaultTokenProviders();

        services.AddScoped<UserManager<ApplicationUser>, ApplicationUserManager>();
        if (registerInteractiveServices)
        {
            services.AddScoped<SignInManager<ApplicationUser>, CustomSigninManager>();
            services.AddScoped<ISecurityStampValidator, SecurityStampValidator<ApplicationUser>>();
        }

        services.Configure<IdentityOptions>(options => {
            var identitySettings = configuration
                .GetRequiredSection(IdentitySettings.Key)
                .Get<IdentitySettings>();

            // Password settings
            options.Password.RequireDigit = identitySettings!.RequireDigit;
            options.Password.RequiredLength = identitySettings.RequiredLength;
            options.Password.RequireNonAlphanumeric = identitySettings.RequireNonAlphanumeric;
            options.Password.RequireUppercase = identitySettings.RequireUpperCase;
            options.Password.RequireLowercase = identitySettings.RequireLowerCase;

            // Lockout settings
            options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromDays(identitySettings.DefaultLockoutTimeSpan * 365);
            options.Lockout.MaxFailedAccessAttempts = identitySettings.MaxFailedAccessAttempts;
            options.Lockout.AllowedForNewUsers = true;

            // Default SignIn settings.
            options.SignIn.RequireConfirmedEmail = true;
            options.SignIn.RequireConfirmedPhoneNumber = false;
            options.SignIn.RequireConfirmedAccount = true;

            // User settings
            options.User.RequireUniqueEmail = true;
            options.User.AllowedUserNameCharacters = identitySettings.AllowedUserNameCharacters;
            //options.Tokens.EmailConfirmationTokenProvider = "Email";
        });

        services
            .AddScoped<IIdentityService, IdentityService>()
            .AddAuthorization(options => options.AddCatsPolicies());

        if (registerInteractiveServices)
        {
            services
                .AddAuthentication(options => {
                    options.DefaultScheme = IdentityConstants.ApplicationScheme;
                    options.DefaultSignInScheme = IdentityConstants.ExternalScheme;
                })
                .AddIdentityCookies(options => {});
        }

        services.AddSingleton<IPasswordService, PasswordService>();

        if (registerInteractiveServices)
        {
            var policy = CookieSecurePolicy.SameAsRequest;
            if(configuration["IdentitySettings:SecureCookies"] is not null && configuration["IdentitySettings:SecureCookies"]!.Equals("True", StringComparison.CurrentCultureIgnoreCase))
            {
                policy = CookieSecurePolicy.Always;
            }

            services.ConfigureApplicationCookie(options => {
                options.LoginPath = "/pages/authentication/login";
                options.Cookie.SameSite = SameSiteMode.Strict;
                options.Cookie.SecurePolicy = policy;
            });
        }

        return services;
    }

    private static IServiceCollection AddQuartzJobsAndTriggers(this IServiceCollection services, IConfiguration configuration)
    {
        var options = configuration.GetRequiredSection("Quartz");
        var quartzTimeZone = ResolveQuartzTimeZone(options);

        services.Configure<QuartzOptions>(options);

        services.AddQuartz(quartz =>
        {
            quartz.ConfigureScheduler(scheduler =>
                scheduler.ShutdownJobInterruption = ShutdownJobInterruption.Always);

            if (options.GetSection(SyncParticipantsJob.Key.Name).Get<JobOptions>() is 
                { Enabled: true } syncParticipantsJobOptions)
            {
                quartz.AddJob<SyncParticipantsJob>(opts => 
                    opts.WithIdentity(SyncParticipantsJob.Key)
                        .WithDescription(SyncParticipantsJob.Description)
                );

               foreach(var schedule in syncParticipantsJobOptions.CronSchedules)
               {
                   quartz.AddTrigger(opts => opts
                       .ForJob(SyncParticipantsJob.Key)
                       .WithDescription(schedule.Description)
                       .WithCronSchedule(schedule.Chron, cron => ApplyQuartzTimeZone(cron, quartzTimeZone)));
               }

            }
            
            if (options.GetSection(PublishOutboxMessagesJob.Key.Name).Get<JobOptions>() is 
                { Enabled: true } publishOutboxMessagesJob)
            {
                quartz.AddJob<PublishOutboxMessagesJob>(opts => 
                    opts.WithIdentity(PublishOutboxMessagesJob.Key)
                        .WithDescription(PublishOutboxMessagesJob.Description)
                );

                foreach(var schedule in publishOutboxMessagesJob.CronSchedules)
                {
                    quartz.AddTrigger(opts => opts
                        .ForJob(PublishOutboxMessagesJob.Key)
                        .WithDescription(schedule.Description)
                        .WithCronSchedule(schedule.Chron, cron => ApplyQuartzTimeZone(cron, quartzTimeZone)));
                }

            }
            
            if (options.GetSection(DisableDormantAccountsJob.Key.Name).Get<JobOptions>() is 
                { Enabled: true } disableDormantAccountsJob)
            {
                quartz.AddJob<DisableDormantAccountsJob>(opts => 
                    opts.WithIdentity(DisableDormantAccountsJob.Key)
                        .WithDescription(DisableDormantAccountsJob.Description)
                );

                foreach(var schedule in disableDormantAccountsJob.CronSchedules)
                {
                    quartz.AddTrigger(opts => opts
                        .ForJob(DisableDormantAccountsJob.Key)
                        .WithDescription(schedule.Description)
                        .WithCronSchedule(schedule.Chron, cron => ApplyQuartzTimeZone(cron, quartzTimeZone)));
                }

            }
            
            if (options.GetSection(NotifyAccountDeactivationJob.Key.Name).Get<JobOptions>() is 
                { Enabled: true } notifyAccountDeactivationJob)
            {
                quartz.AddJob<NotifyAccountDeactivationJob>(opts => 
                    opts.WithIdentity(NotifyAccountDeactivationJob.Key)
                        .WithDescription(NotifyAccountDeactivationJob.Description)
                );

                foreach(var schedule in notifyAccountDeactivationJob.CronSchedules)
                {
                    quartz.AddTrigger(opts => opts
                        .ForJob(NotifyAccountDeactivationJob.Key)
                        .WithDescription(schedule.Description)
                        .WithCronSchedule(schedule.Chron, cron => ApplyQuartzTimeZone(cron, quartzTimeZone)));
                }

            }

            if (options.GetSection(GenerateOutcomeQualityDipSamplesJob.Key.Name).Get<JobOptions>() is
                { Enabled: true } generateOutcomeQualityDipSamplesJob)
            {
                quartz.AddJob<GenerateOutcomeQualityDipSamplesJob>(opts =>
                    opts.WithIdentity(GenerateOutcomeQualityDipSamplesJob.Key)
                        .WithDescription(GenerateOutcomeQualityDipSamplesJob.Description)
                );

                foreach (var schedule in generateOutcomeQualityDipSamplesJob.CronSchedules)
                {
                    quartz.AddTrigger(opts => opts
                        .ForJob(GenerateOutcomeQualityDipSamplesJob.Key)
                        .WithDescription(schedule.Description)
                        .WithCronSchedule(schedule.Chron, cron => ApplyQuartzTimeZone(cron, quartzTimeZone)));
                }
            }

            if (options.GetSection(ArchiveParticipantsJob.Key.Name).Get<JobOptions>() is
                { Enabled: true } archiveParticipantsJob)
            {
                quartz.AddJob<ArchiveParticipantsJob>(opts =>
                    opts.WithIdentity(ArchiveParticipantsJob.Key)
                        .WithDescription(ArchiveParticipantsJob.Description)
                );

                foreach (var schedule in archiveParticipantsJob.CronSchedules)
                {
                    quartz.AddTrigger(opts => opts
                        .ForJob(ArchiveParticipantsJob.Key)
                        .WithDescription(schedule.Description)
                        .WithCronSchedule(schedule.Chron, cron => ApplyQuartzTimeZone(cron, quartzTimeZone)));
                }
            }

            if (options.GetSection(MonitorSuspiciousLoginActivityJob.Key.Name).Get<JobOptions>() is
                { Enabled: true } monitorSuspiciousLoginActivityJob)
            {
                quartz.AddJob<MonitorSuspiciousLoginActivityJob>(opts =>
                    opts.WithIdentity(MonitorSuspiciousLoginActivityJob.Key)
                        .WithDescription(MonitorSuspiciousLoginActivityJob.Description)
                );

                foreach (var schedule in monitorSuspiciousLoginActivityJob.CronSchedules)
                {
                    quartz.AddTrigger(opts => opts
                        .ForJob(MonitorSuspiciousLoginActivityJob.Key)
                        .WithDescription(schedule.Description)
                        .WithCronSchedule(schedule.Chron, cron => ApplyQuartzTimeZone(cron, quartzTimeZone)));
                }
            }
        });

        services.AddQuartzHostedService(options =>
        {
            options.WaitForJobsToComplete = true;
        });

        return services;
    }

    private static TimeZoneInfo? ResolveQuartzTimeZone(IConfiguration options)
    {
        var timeZoneId = options["TimeZoneId"];
        if (string.IsNullOrWhiteSpace(timeZoneId))
        {
            return null;
        }

        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById(timeZoneId);
        }
        catch (TimeZoneNotFoundException ex)
        {
            throw new InvalidOperationException($"Quartz:TimeZoneId '{timeZoneId}' was not found on this host.", ex);
        }
        catch (InvalidTimeZoneException ex)
        {
            throw new InvalidOperationException($"Quartz:TimeZoneId '{timeZoneId}' is invalid on this host.", ex);
        }
    }

    private static void ApplyQuartzTimeZone(CronScheduleBuilder cron, TimeZoneInfo? quartzTimeZone)
    {
        if (quartzTimeZone is not null)
        {
            cron.InTimeZone(quartzTimeZone);
        }
    }

    public static T GetRequiredSection<T>(this IConfiguration configuration, string name) =>
        configuration.GetSection(name).Get<T>() ?? throw new InvalidOperationException($"Configuration missing section for: {(configuration is IConfigurationSection s ? s.Path + ":" + name : name)}");

    public static string GetRequiredValue(this IConfiguration configuration, string name) =>
        configuration[name] ?? throw new InvalidOperationException($"Configuration missing value for: {(configuration is IConfigurationSection s ? s.Path + ":" + name : name)}");
    
    private static IServiceCollection AddFusionCacheService(this IServiceCollection services, IConfiguration configuration)
    {
        var cache = services
            .AddFusionCache()
            .WithDefaultEntryOptions(
                new FusionCacheEntryOptions
                {
                    // CACHE DURATION
                    Duration = TimeSpan.FromMinutes(120),
                    // FAIL-SAFE OPTIONS
                    IsFailSafeEnabled = true,
                    FailSafeMaxDuration = TimeSpan.FromHours(8),
                    FailSafeThrottleDuration = TimeSpan.FromSeconds(30),
                    // FACTORY TIMEOUTS
                    FactorySoftTimeout = TimeSpan.FromMilliseconds(100),
                    FactoryHardTimeout = TimeSpan.FromMilliseconds(1500)
                }
            );

        if(configuration.IsFeatureEnabled(FeatureSections.Redis) && configuration.GetValue<bool>("Features:Redis:SignalRBackplane"))
        {
            cache.WithSerializer(new FusionCacheSystemTextJsonSerializer(CacheJsonSerializerOptions.Options))
                 .WithDistributedCache(new RedisCache(new RedisCacheOptions { Configuration = configuration.GetConnectionString("redis") }))
                 .WithBackplane(new RedisBackplane(new RedisBackplaneOptions { Configuration = configuration.GetConnectionString("redis") }));
        }

        return services;
    }

}
