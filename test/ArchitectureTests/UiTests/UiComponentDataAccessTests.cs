using System.Reflection;
using Cfo.Cats.Application.Common.Interfaces;
using Cfo.Cats.Application.Common.Interfaces.Identity;
using Cfo.Cats.Application.Common.Interfaces.Locations;
using Cfo.Cats.Application.Common.Interfaces.MultiTenant;
using Cfo.Cats.Domain.Identity;
using Cfo.Cats.Infrastructure.Persistence;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Identity;
using NUnit.Framework;
using Shouldly;

namespace Cfo.Cats.Domain.ArchitectureTests.UiTests;

public class UiComponentDataAccessTests
{
    private static readonly Assembly ServerUiAssembly = typeof(Server.UI.Components.CatsComponentBase).Assembly;
    private static readonly Type[] BannedTypes =
    [
        typeof(IUnitOfWork),
        typeof(IApplicationDbContext),
        typeof(ApplicationDbContext),
        typeof(IUserService),
        typeof(ITenantService),
        typeof(ILocationService)
    ];
    
    private static readonly Type[] BannedIdentityManagerOpenGenerics =
    [
        typeof(UserManager<>),
        typeof(RoleManager<>),
        typeof(SignInManager<>)
    ];

    [Test]
    public void UiComponents_Should_Not_Depend_On_Banned_Data_Access_Types()
    {
        var componentTypes = ServerUiAssembly.GetTypes()
            .Where(t => t.IsAbstract == false && typeof(ComponentBase).IsAssignableFrom(t))
            .ToList();

        List<string> failures = [];

        foreach (var componentType in componentTypes)
        {
            foreach (var constructor in componentType.GetConstructors())
            {
                foreach (var parameter in constructor.GetParameters())
                {
                    if(BannedTypes.Contains(parameter.ParameterType))
                    {
                        failures.Add($"{componentType.FullName} constructor depends on {parameter.ParameterType.Name}.");
                    }
                }
            }

            var injectedProperties = componentType
                .GetProperties(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
                .Where(p => p.GetCustomAttribute<InjectAttribute>() is not null);

            foreach (var property in injectedProperties)
            {
                if(BannedTypes.Contains(property.PropertyType))
                {
                    failures.Add($"{componentType.FullName}.{property.Name} injects {property.PropertyType.Name}.");
                }
            }

            for (var baseType = componentType.BaseType; baseType is not null; baseType = baseType.BaseType)
            {
                if(baseType.IsGenericType == false)
                {
                    continue;
                }

                foreach (var genericType in baseType.GetGenericArguments())
                {
                    if(BannedTypes.Contains(genericType))
                    {
                        failures.Add($"{componentType.FullName} inherits {baseType.Name}<{genericType.Name}>.");
                    }
                }
            }
        }

        failures.ShouldBeEmpty(string.Join(Environment.NewLine, failures));
    }

    [Test]
    public void NonAuthenticationUiComponents_Should_Not_Depend_On_IdentityManagers()
    {
        var componentTypes = ServerUiAssembly.GetTypes()
            .Where(t => t.IsAbstract == false && typeof(ComponentBase).IsAssignableFrom(t))
            .Where(t => t.Namespace?.Contains(".Pages.Identity.Authentication", StringComparison.Ordinal) is false)
            .ToList();

        List<string> failures = [];

        foreach (var componentType in componentTypes)
        {
            foreach (var constructor in componentType.GetConstructors())
            {
                foreach (var parameter in constructor.GetParameters())
                {
                    if(IsBannedIdentityManagerType(parameter.ParameterType))
                    {
                        failures.Add($"{componentType.FullName} constructor depends on {parameter.ParameterType.Name}.");
                    }
                }
            }

            var injectedProperties = componentType
                .GetProperties(BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)
                .Where(p => p.GetCustomAttribute<InjectAttribute>() is not null);

            foreach (var property in injectedProperties)
            {
                if(IsBannedIdentityManagerType(property.PropertyType))
                {
                    failures.Add($"{componentType.FullName}.{property.Name} injects {property.PropertyType.Name}.");
                }
            }
        }

        failures.ShouldBeEmpty(string.Join(Environment.NewLine, failures));
    }

    private static bool IsBannedIdentityManagerType(Type type)
    {
        if (type.IsGenericType is false)
        {
            return false;
        }

        var openType = type.GetGenericTypeDefinition();
        if (BannedIdentityManagerOpenGenerics.Contains(openType) is false)
        {
            return false;
        }

        return type.GetGenericArguments().SingleOrDefault() == typeof(ApplicationUser)
               || openType == typeof(RoleManager<>);
    }
}
