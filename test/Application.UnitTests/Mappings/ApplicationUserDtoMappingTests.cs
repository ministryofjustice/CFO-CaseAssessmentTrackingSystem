using Cfo.Cats.Application.Features.Identity.DTOs;
using Cfo.Cats.Domain.Entities.Administration;
using Cfo.Cats.Domain.Identity;
using Cfo.Cats.Domain.ValueObjects;
using Cfo.Cats.Infrastructure.Persistence;
using Mapster;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;
using NUnit.Framework;
using Shouldly;

namespace Cfo.Cats.Application.UnitTests.Mappings;

public class ApplicationUserDtoMappingTests
{
    private static readonly IMapper Mapper = CreateMapper();

    private static IMapper CreateMapper()
    {
        var config = new TypeAdapterConfig();
        config.Scan(typeof(ApplicationUserDto).Assembly);
        return new Mapper(config);
    }

    [Test]
    public void Map_ReverseIntoExistingUser_PreservesNavigationsAndAppendsNotes()
    {
        var tenant = Tenant.Create("1.2.", "Tenant", "Description", null);
        var superior = new ApplicationUser { Id = "manager", UserName = "manager" };
        var existingNote = new Note { Message = "Existing", CreatedBy = "author", Created = new DateTime(2024, 1, 1) };
        var user = new ApplicationUser { Tenant = tenant, Superior = superior };
        user.AddNote(existingNote);
        var dto = new ApplicationUserDto
        {
            Email = "new@example.com",
            UserName = "ignored@example.com",
            Notes = [new ApplicationUserNoteDto
            {
                Message = "New",
                CreatedBy = "other",
                Created = new DateTime(2024, 1, 2)
            }]
        };

        var result = Mapper.Map(dto, user);

        result.ShouldBeSameAs(user);
        user.UserName.ShouldBe("new@example.com");
        user.Tenant.ShouldBeSameAs(tenant);
        user.Superior.ShouldBeSameAs(superior);
        user.Notes.Count.ShouldBe(2);
        user.Notes.ShouldContain(existingNote);
        user.Notes.Single(n => n.Message == "New").CreatedBy.ShouldBe("other");
    }

    [Test]
    public void ProjectTo_UserDto_TranslatesTenantFilterAndRoleProjectionForSqlServer()
    {
        using var context = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer("Server=localhost;Database=mapping-tests;Integrated Security=true;TrustServerCertificate=true")
            .Options);

        var sql = context.Users
            .Where(user => user.TenantId == "1.2.")
            .Include(user => user.UserRoles).ThenInclude(role => role.Role)
            .ProjectToType<ApplicationUserDto>(Mapper.Config)
            .ToQueryString();

        sql.ShouldContain("WHERE");
        sql.ShouldContain("[TenantId]");
        sql.ShouldContain("[UserRole]");
        sql.ShouldContain("[Role]");
    }
}
