using Cfo.Cats.Application.Features.Participants.DTOs;
using Cfo.Cats.Application.Common.Interfaces;
using Cfo.Cats.Application.Features.Participants.Queries;
using Cfo.Cats.Domain.Common.Enums;
using Cfo.Cats.Domain.Entities.Administration;
using Cfo.Cats.Domain.Entities.Participants;
using Cfo.Cats.Infrastructure.Persistence;
using Mapster;
using MapsterMapper;
using Microsoft.EntityFrameworkCore;
using Moq;
using NUnit.Framework;
using Shouldly;

namespace Cfo.Cats.Application.UnitTests.Mappings;

public class ParticipantConsentMappingTests
{
    private static TypeAdapterConfig CreateConfig()
    {
        var config = new TypeAdapterConfig();
        config.Scan(typeof(ParticipantDto).Assembly);
        return config;
    }

    private static Participant CreateParticipant() => Participant.CreateFrom(
        "123456789", "Jane", null, "Doe", null, new DateTime(1990, 1, 1),
        null, "Referral", null, 1, null, null, null);

    [Test]
    public void ParticipantProjectionUsesFirstConsentDateWhenApproved()
    {
        var participant = CreateParticipant();
        participant.AddConsent(new DateTime(2024, 2, 10, 15, 30, 0), Guid.NewGuid());
        participant.ApproveEnrolment();
        participant.AddConsent(new DateTime(2024, 3, 10, 16, 0, 0), Guid.NewGuid());

        var config = CreateConfig();
        var dto = new[] { participant }.AsQueryable().ProjectToType<ParticipantDto>(config).Single();

        dto.CalculatedConsentDate.ShouldBe(new DateTime(2024, 2, 10));
        dto.CalculatedConsentDate.ShouldBe(participant.CalculateConsentDate());
        participant.Adapt<ParticipantDto>(config).CalculatedConsentDate.ShouldBe(dto.CalculatedConsentDate);
    }

    [Test]
    public void ParticipantProjectionFallsBackToMostRecentlyCreatedConsent()
    {
        var participant = CreateParticipant();
        participant.AddConsent(new DateTime(2024, 2, 10, 15, 30, 0), Guid.NewGuid());
        participant.Consents.Single().Created = new DateTime(2024, 4, 1);
        participant.AddConsent(new DateTime(2024, 3, 10, 16, 0, 0), Guid.NewGuid());
        participant.Consents.Last().Created = new DateTime(2024, 3, 1);

        var config = CreateConfig();
        var dto = new[] { participant }.AsQueryable().ProjectToType<ParticipantDto>(config).Single();

        dto.CalculatedConsentDate.ShouldBe(new DateTime(2024, 2, 10, 15, 30, 0));
        dto.CalculatedConsentDate.ShouldBe(participant.CalculateConsentDate());
        participant.Adapt<ParticipantDto>(config).CalculatedConsentDate.ShouldBe(dto.CalculatedConsentDate);
        dto.Consents[0].ConsentDate.ShouldBe(new DateTime(2024, 2, 10, 15, 30, 0));
        dto.Consents[0].DocumentId.ShouldBeNull();
    }

    [Test]
    public void ParticipantProjectionLeavesConsentDateNullWhenNoConsentExists()
    {
        var dto = new[] { CreateParticipant() }.AsQueryable().ProjectToType<ParticipantDto>(CreateConfig()).Single();

        dto.CalculatedConsentDate.ShouldBeNull();
    }

    [Test]
    public async Task ParticipantHandlerReturnsConsentDateFromDatabase()
    {
        using var context = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);
        context.Locations.Add(Location.Create("Test location", GenderProvision.Any.Value,
            LocationType.Wing, "C001", new DateTime(2020, 1, 1), new DateTime(2030, 1, 1)));
        await context.SaveChangesAsync();
        var participant = CreateParticipant();
        participant.AddConsent(new DateTime(2024, 2, 10, 15, 30, 0), Guid.NewGuid());
        context.Participants.Add(participant);
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork.SetupGet(unit => unit.DbContext).Returns(context);
        var handler = new GetParticipantById.Handler(unitOfWork.Object, new Mapper(CreateConfig()));

        var dto = await handler.Handle(new GetParticipantById.Query { Id = participant.Id }, CancellationToken.None);

        dto.CalculatedConsentDate.ShouldBe(new DateTime(2024, 2, 10, 15, 30, 0));
    }

    [Test]
    public void ParticipantConsentProjectionTranslatesToSqlServer()
    {
        using var context = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer("Server=localhost;Database=mapping-tests;Integrated Security=true;TrustServerCertificate=true")
            .Options);

        var projection = context.Participants
            .Where(participant => participant.Id == "123456789")
            .ProjectToType<ParticipantDto>(CreateConfig());
        var sql = projection.ToQueryString();

        sql.ShouldContain("DateOfFirstConsent");
        sql.ShouldContain("ValidFrom");
        sql.ShouldContain("WHERE");

        var filteredSql = projection
            .Select(participant => participant.CalculatedConsentDate)
            .Where(date => date != null)
            .ToQueryString();

        filteredSql.ShouldContain("DateOfFirstConsent");
        filteredSql.ShouldContain("ValidFrom");
    }
}
