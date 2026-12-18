using Cfo.Cats.Application.Common.Interfaces;
using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.Features.QualityAssurance.Queries;
using Cfo.Cats.Domain.Entities.Participants;
using Cfo.Cats.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Moq;
using NUnit.Framework;
using Shouldly;

namespace Cfo.Cats.Application.UnitTests.QualityAssurance;

public class GetServiceDeskProcessedTodayTests
{
    private const string Me = "me";
    private const string Colleague = "colleague";
    private static readonly DateTime Now = new(2026, 1, 10, 12, 0, 0, DateTimeKind.Utc);

    private ApplicationDbContext _context = null!;
    private GetServiceDeskProcessedToday.Handler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        _context = new ApplicationDbContext(options);

        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork.SetupGet(u => u.DbContext).Returns(_context);

        var dateTime = new Mock<IDateTime>();
        dateTime.SetupGet(d => d.Now).Returns(Now);

        _handler = new GetServiceDeskProcessedToday.Handler(unitOfWork.Object, dateTime.Object);
    }

    [TearDown]
    public async Task TearDown() => await _context.DisposeAsync();

    [Test]
    public async Task CountsMineAndTeamForCompletedEntriesToday()
    {
        await AddEnrolmentQa1("1.2.", Me, completed: true, Now.AddHours(-1));
        await AddEnrolmentQa1("1.2.", Colleague, completed: true, Now.AddHours(-2));
        await AddEnrolmentQa1("1.2.", Colleague, completed: true, Now.AddHours(-3));

        var result = await _handler.Handle(Query("1."), CancellationToken.None);

        result.Data!.EnrolmentQa1.Mine.ShouldBe(1);
        result.Data.EnrolmentQa1.Team.ShouldBe(3);
    }

    [Test]
    public async Task IgnoresIncompleteEntries()
    {
        await AddEnrolmentQa1("1.2.", Me, completed: false, Now);

        var result = await _handler.Handle(Query("1."), CancellationToken.None);

        result.Data!.EnrolmentQa1.Mine.ShouldBe(0);
        result.Data.EnrolmentQa1.Team.ShouldBe(0);
    }

    [Test]
    public async Task OnlyIncludesEntriesFromToday()
    {
        await AddEnrolmentQa1("1.", Me, completed: true, Now.Date.AddSeconds(-1));
        await AddEnrolmentQa1("1.", Me, completed: true, Now.Date);
        await AddEnrolmentQa1("1.", Me, completed: true, Now.Date.AddDays(1));

        var result = await _handler.Handle(Query("1."), CancellationToken.None);

        result.Data!.EnrolmentQa1.Team.ShouldBe(1);
    }

    [Test]
    public async Task OnlyIncludesTenantsWithinTheUsersHierarchy()
    {
        await AddEnrolmentQa1("1.2.3.", Me, completed: true, Now);
        await AddEnrolmentQa1("1.3.", Me, completed: true, Now);
        await AddEnrolmentQa1("11.", Me, completed: true, Now);

        var result = await _handler.Handle(Query("1.2."), CancellationToken.None);

        result.Data!.EnrolmentQa1.Team.ShouldBe(1);
    }

    [Test]
    public async Task EscalationsAreAttributedToLastModifiedBy()
    {
        var entry = new EnrolmentEscalationQueueEntry("P1", "1.", "support", Now);
        entry.Accept();
        entry.OwnerId = Colleague;
        _context.EnrolmentEscalationQueue.Add(entry);
        SetAudit(entry, Me, Now);
        await _context.SaveChangesAsync();

        var result = await _handler.Handle(Query("1."), CancellationToken.None);

        result.Data!.EnrolmentEscalation.Mine.ShouldBe(1);
        result.Data.EnrolmentEscalation.Team.ShouldBe(1);
    }

    private async Task AddEnrolmentQa1(string tenantId, string ownerId, bool completed, DateTime lastModified)
    {
        var entry = new EnrolmentQa1QueueEntry("P1", tenantId, "support", Now);
        if (completed)
        {
            entry.Accept();
        }

        entry.OwnerId = ownerId;
        _context.EnrolmentQa1Queue.Add(entry);
        SetAudit(entry, ownerId, lastModified);
        await _context.SaveChangesAsync();
    }

    private void SetAudit(object entry, string modifiedBy, DateTime lastModified)
    {
        var e = _context.Entry(entry);
        e.Property("LastModified").CurrentValue = lastModified;
        e.Property("LastModifiedBy").CurrentValue = modifiedBy;
    }

    private static GetServiceDeskProcessedToday.Query Query(string tenantId) => new()
    {
        CurrentUser = new UserProfile
        {
            UserId = Me,
            UserName = "me",
            Email = "me@example.com",
            TenantId = tenantId
        }
    };
}
