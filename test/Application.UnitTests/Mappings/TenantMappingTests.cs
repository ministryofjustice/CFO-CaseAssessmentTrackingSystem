using Cfo.Cats.Application.Features.Tenants.DTOs;
using Cfo.Cats.Domain.Entities.Administration;
using Cfo.Cats.Domain.ValueObjects;
using Cfo.Cats.Infrastructure.Persistence;
using Mapster;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using Shouldly;

namespace Cfo.Cats.Application.UnitTests.Mappings;

public class TenantMappingTests
{
    private static TypeAdapterConfig CreateConfig()
    {
        var config = new TypeAdapterConfig();
        config.Scan(typeof(TenantDto).Assembly);
        return config;
    }

    [Test]
    public void TenantMappingPreservesDomainValuesAndParentId()
    {
        var tenant = Tenant.Create("1.2.", "Tenant", "Description", null);
        tenant.AddDomain(new TenantDomain("example.com"));
        tenant.AddDomain(new TenantDomain("example.org"));
        var config = CreateConfig();

        var mapped = tenant.Adapt<TenantDto>(config);
        var projected = new[] { tenant }.AsQueryable().ProjectToType<TenantDto>(config).Single();

        mapped.Domains.ShouldBe(new[] { "example.com", "example.org" });
        mapped.ParentId.ShouldBe("1.");
        projected.Domains.ShouldBe(mapped.Domains);
        projected.ParentId.ShouldBe(mapped.ParentId);
    }

    [Test]
    public async Task TrackingTenantQueryReturnsOnlyMatchingTenantAndItsDomains()
    {
        using var context = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);
        var tenant = Tenant.Create("1.2.", "Tenant", "Description", null);
        tenant.AddDomain(new TenantDomain("example.com"));
        context.Tenants.Add(tenant);
        context.Tenants.Add(Tenant.Create("1.3.", "No domains", "Description", null));
        context.Tenants.Add(Tenant.Create("2.1.", "Other", "Description", null));
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();

        var tenants = await context.Tenants
            .Where(item => item.Id.StartsWith("1."))
            .OrderBy(item => item.Id)
            .ProjectToType<TenantDto>(CreateConfig())
            .ToListAsync();

        tenants.Count.ShouldBe(2);
        tenants[0].Id.ShouldBe("1.2.");
        tenants[0].ParentId.ShouldBe("1.");
        tenants[0].Domains.ShouldBe(new[] { "example.com" });
        tenants[1].Id.ShouldBe("1.3.");
        tenants[1].Domains.ShouldBeEmpty();
    }

    [Test]
    public void TenantProjectionGeneratesSqlWithTrackingAndTenantFilter()
    {
        using var context = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer("Server=localhost;Database=mapping-tests;Integrated Security=true;TrustServerCertificate=true")
            .Options);

        var sql = context.Tenants
            .Where(tenant => tenant.Id.StartsWith("1."))
            .OrderBy(tenant => tenant.Id)
            .ProjectToType<TenantDto>(CreateConfig())
            .ToQueryString();

        sql.ShouldContain("WHERE");
        sql.ShouldContain("ORDER BY");
        sql.ShouldContain("[Domain]");
    }
}
