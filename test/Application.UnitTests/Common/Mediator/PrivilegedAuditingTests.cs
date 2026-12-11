using Cfo.Cats.Application.Common.Interfaces;
using Cfo.Cats.Application.Pipeline;
using Cfo.Cats.Domain.Common.Enums;
using Cfo.Cats.Domain.Entities;
using Cfo.Cats.Domain.Entities.Administration;
using Cfo.Cats.Domain.Entities.Participants;
using Cfo.Cats.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Moq;
using NUnit.Framework;
using Shouldly;

namespace Cfo.Cats.Application.UnitTests.Common.Mediator;

public class PrivilegedAuditingTests
{
    private static readonly DateTime DateOfBirth = new(1990, 1, 1);

    [Test]
    public async Task Handle_WhenNoParticipantMatches_RecordsUnlinkedAuditEntry()
    {
        await using var context = CreateContext();
        var behaviour = CreateBehaviour(context);

        await behaviour.Handle(new TestQuery("a1234bc", "CallRef123"), () => Task.FromResult("ok"), CancellationToken.None);
        await context.SaveChangesAsync();

        var entry = context.AccessAuditTrails.Single();
        entry.ParticipantId.ShouldBeNull();
        entry.Identifier.ShouldBe("A1234BC");
        entry.Justification.ShouldBe("CallRef123");
        entry.UserId.ShouldBe("test-user");
        entry.RequestType.ShouldEndWith(nameof(TestQuery));
    }

    [Test]
    public async Task Handle_WhenCatsIdMatches_LinksAuditEntryToParticipant()
    {
        await using var context = CreateContext();
        await AddParticipantAsync(context, "AB1234567");
        var behaviour = CreateBehaviour(context);

        await behaviour.Handle(new TestQuery("AB1234567", "CallRef123"), () => Task.FromResult("ok"), CancellationToken.None);
        await context.SaveChangesAsync();

        var entry = context.AccessAuditTrails.Single();
        entry.ParticipantId.ShouldBe("AB1234567");
        entry.Identifier.ShouldBe("AB1234567");
    }

    [Test]
    public async Task Handle_WhenExternalIdentifierMatches_LinksAuditEntryToParticipant()
    {
        await using var context = CreateContext();
        await AddParticipantAsync(context, "AB1234567", ExternalIdentifier.Create("A1234BC", ExternalIdentifierType.NomisNumber));
        var behaviour = CreateBehaviour(context);

        await behaviour.Handle(new TestQuery("A1234BC", "CallRef123"), () => Task.FromResult("ok"), CancellationToken.None);
        await context.SaveChangesAsync();

        var entry = context.AccessAuditTrails.Single();
        entry.ParticipantId.ShouldBe("AB1234567");
        entry.Identifier.ShouldBe("A1234BC");
    }

    [Test]
    public async Task Handle_WhenJustificationTooLong_TruncatesToColumnLength()
    {
        await using var context = CreateContext();
        var behaviour = CreateBehaviour(context);

        await behaviour.Handle(new TestQuery("A1234BC", new string('J', 1000)), () => Task.FromResult("ok"), CancellationToken.None);
        await context.SaveChangesAsync();

        context.AccessAuditTrails.Single().Justification!.Length.ShouldBe(ParticipantAccessAuditTrail.JustificationMaxLength);
    }

    [Test]
    public async Task Handle_RecordsAuditBeforeHandlerRuns()
    {
        await using var context = CreateContext();
        var behaviour = CreateBehaviour(context);
        var auditedWhenHandlerRan = false;

        await behaviour.Handle(
            new TestQuery("A1234BC", "CallRef123"),
            () =>
            {
                auditedWhenHandlerRan = context.ChangeTracker.Entries<ParticipantAccessAuditTrail>().Any();
                return Task.FromResult("ok");
            },
            CancellationToken.None);

        auditedWhenHandlerRan.ShouldBeTrue();
    }

    [Test]
    public async Task Handle_WhenAuditCannotBeRecorded_DoesNotRunHandler()
    {
        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork.SetupGet(x => x.DbContext).Throws(new InvalidOperationException("db down"));
        var behaviour = new AccessAuditingBehaviour<TestQuery, string>(unitOfWork.Object, CreateCurrentUser());
        var handlerRan = false;

        await Should.ThrowAsync<InvalidOperationException>(() => behaviour.Handle(
            new TestQuery("A1234BC", "CallRef123"),
            () =>
            {
                handlerRan = true;
                return Task.FromResult("ok");
            },
            CancellationToken.None));

        handlerRan.ShouldBeFalse();
    }

    private static AccessAuditingBehaviour<TestQuery, string> CreateBehaviour(ApplicationDbContext context)
    {
        var dbContext = new Mock<IApplicationDbContext>();
        dbContext.SetupGet(x => x.Participants).Returns(context.Participants);
        dbContext.SetupGet(x => x.AccessAuditTrails).Returns(context.AccessAuditTrails);

        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork.SetupGet(x => x.DbContext).Returns(dbContext.Object);

        return new AccessAuditingBehaviour<TestQuery, string>(unitOfWork.Object, CreateCurrentUser());
    }

    private static ICurrentUserService CreateCurrentUser()
    {
        var currentUser = new Mock<ICurrentUserService>();
        currentUser.SetupGet(x => x.UserId).Returns("test-user");
        return currentUser.Object;
    }

    private static async Task AddParticipantAsync(ApplicationDbContext context, string id, ExternalIdentifier identifier = null)
    {
        var location = Location.Create("Test location", 0, LocationType.Community, "TEST", DateTime.UtcNow.AddDays(-1), DateTime.UtcNow.AddDays(1));
        context.Locations.Add(location);
        await context.SaveChangesAsync();

        var participant = Participant.CreateFrom(id, "Test", null, "Person", "Male", DateOfBirth, null, "Test", null, location.Id, null, null, null);
        if (identifier is not null)
        {
            participant.AddOrUpdateExternalIdentifier(identifier);
        }

        context.Participants.Add(participant);
        await context.SaveChangesAsync();
        context.ChangeTracker.Clear();
    }

    private static ApplicationDbContext CreateContext()
        => new(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private sealed class TestQuery(string identifier, string justification) : IPrivilegedAuditableRequest<string>
    {
        public string Identifier() => identifier;

        public string Justification() => justification;
    }
}
