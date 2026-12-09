#nullable enable
using Cfo.Cats.Application.Common.Interfaces;
using Cfo.Cats.Application.Common.Models;
using Cfo.Cats.Application.Features.HmppsExternalApi.Caching;
using Cfo.Cats.Application.Features.HmppsExternalApi.DTOs;
using Cfo.Cats.Application.Features.HmppsExternalApi.Queries;
using Cfo.Cats.Domain.Common.Enums;
using Cfo.Cats.Domain.Entities.Participants;
using Cfo.Cats.Domain.ValueObjects;
using Cfo.Cats.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using NUnit.Framework;
using Shouldly;

namespace Cfo.Cats.Application.UnitTests.HmppsExternalApi;

public class HmppsRiskQueryTests
{
    private const string TenantId = "1.1.";

    private ApplicationDbContext _context = null!;
    private Mock<IHmppsExternalApiService> _service = null!;
    private Mock<IUnitOfWork> _unitOfWork = null!;
    private Mock<ICurrentUserService> _currentUser = null!;

    [SetUp]
    public async Task SetUp()
    {
        _context = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

        _context.Participants.AddRange(
            CreateParticipant("AAAAAAAA1", "X111111"),
            CreateParticipant("BBBBBBBB2", "X222222"));
        await _context.SaveChangesAsync();

        _unitOfWork = new Mock<IUnitOfWork>();
        _unitOfWork.SetupGet(x => x.DbContext).Returns(_context);

        _unitOfWork.Setup(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()))
            .Returns((CancellationToken ct) => _context.SaveChangesAsync(ct));

        _currentUser = new Mock<ICurrentUserService>();
        _currentUser.SetupGet(x => x.TenantId).Returns(TenantId);

        _service = new Mock<IHmppsExternalApiService>();
        _service.Setup(x => x.GetSeriousHarmRiskAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<RisksDto>.Success(new RisksDto()));
        _service.Setup(x => x.GetTierDetailsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<TierDetailsDto>.Success(new TierDetailsDto()));
        _service.Setup(x => x.GetDynamicRisksAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<DynamicRiskDto[]>.Success([]));
    }

    [TearDown]
    public void TearDown() => _context.Dispose();

    [Test]
    public async Task Arns_WhenCrnBelongsToParticipant_FetchesThatCrn()
    {
        var result = await ArnsHandler().Handle(new GetArnsRisk.Query { ParticipantId = "AAAAAAAA1", Crn = "X111111" }, CancellationToken.None);

        result.Succeeded.ShouldBeTrue();
        _service.Verify(x => x.GetSeriousHarmRiskAsync("X111111", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task Tier_WhenCrnBelongsToParticipant_FetchesThatCrn()
    {
        var result = await TierHandler().Handle(new GetTierDetails.Query { ParticipantId = "AAAAAAAA1", Crn = "X111111" }, CancellationToken.None);

        result.Succeeded.ShouldBeTrue();
        _service.Verify(x => x.GetTierDetailsAsync("X111111", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task DynamicRisks_WhenCrnBelongsToParticipant_FetchesThatCrn()
    {
        var result = await DynamicRisksHandler().Handle(new GetDynamicRisks.Query { ParticipantId = "AAAAAAAA1", Crn = "X111111" }, CancellationToken.None);

        result.Succeeded.ShouldBeTrue();
        _service.Verify(x => x.GetDynamicRisksAsync("X111111", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task DynamicRisks_WhenCrnDoesNotBelongToParticipant_NeverCallsApi()
    {
        var result = await DynamicRisksHandler().Handle(new GetDynamicRisks.Query { ParticipantId = "AAAAAAAA1", Crn = "X222222" }, CancellationToken.None);

        result.Succeeded.ShouldBeFalse();
        _service.VerifyNoOtherCalls();
    }

    [TestCase("X222222")]
    [TestCase("X999999")]
    public async Task Arns_WhenCrnDoesNotBelongToParticipant_NeverCallsApi(string crn)
    {
        var result = await ArnsHandler().Handle(new GetArnsRisk.Query { ParticipantId = "AAAAAAAA1", Crn = crn }, CancellationToken.None);

        result.Succeeded.ShouldBeFalse();
        _service.VerifyNoOtherCalls();
    }

    [Test]
    public async Task Tier_WhenCalledTwice_ServesSecondFromCache()
    {
        var query = new GetTierDetails.Query { ParticipantId = "AAAAAAAA1", Crn = "X111111" };

        await TierHandler().Handle(query, CancellationToken.None);
        var second = await TierHandler().Handle(query, CancellationToken.None);

        second.Succeeded.ShouldBeTrue();
        _service.Verify(x => x.GetTierDetailsAsync("X111111", It.IsAny<CancellationToken>()), Times.Once);
    }

    [Test]
    public async Task Tier_WhenInvalidatedAndDataUnchanged_RefetchesAndRevivesSameRow()
    {
        var query = new GetTierDetails.Query { ParticipantId = "AAAAAAAA1", Crn = "X111111" };
        await TierHandler().Handle(query, CancellationToken.None);

        await _context.InvalidateHmppsCacheAsync("X111111");
        await _context.SaveChangesAsync();
        await TierHandler().Handle(query, CancellationToken.None);

        _service.Verify(x => x.GetTierDetailsAsync("X111111", It.IsAny<CancellationToken>()), Times.Exactly(2));
        _context.HmppsCachedResponses.Single().IsValid.ShouldBeTrue();
    }

    [Test]
    public async Task Tier_WhenCachedResponseExceedsMaxAge_Refetches()
    {
        var query = new GetTierDetails.Query { ParticipantId = "AAAAAAAA1", Crn = "X111111" };
        await TierHandler().Handle(query, CancellationToken.None);

        var stored = _context.HmppsCachedResponses.Single();
        stored.LastVerifiedAtUtc = DateTime.UtcNow.AddDays(-2);
        await _context.SaveChangesAsync();
        await TierHandler().Handle(query, CancellationToken.None);

        _service.Verify(x => x.GetTierDetailsAsync("X111111", It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Test]
    public async Task Tier_WhenRefetchedDataIsUnchanged_KeepsOneRowAndRefreshesVerification()
    {
        var query = new GetTierDetails.Query { ParticipantId = "AAAAAAAA1", Crn = "X111111" };
        await TierHandler().Handle(query, CancellationToken.None);

        var stored = _context.HmppsCachedResponses.Single();
        stored.LastVerifiedAtUtc = DateTime.UtcNow.AddDays(-2);
        await _context.SaveChangesAsync();
        await TierHandler().Handle(query, CancellationToken.None);

        var row = _context.HmppsCachedResponses.Single();
        row.IsValid.ShouldBeTrue();
        row.LastVerifiedAtUtc.ShouldBeGreaterThan(DateTime.UtcNow.AddMinutes(-1));
    }

    [Test]
    public async Task Tier_WhenInvalidatedAndDataChanged_AddsNewVersion()
    {
        var query = new GetTierDetails.Query { ParticipantId = "AAAAAAAA1", Crn = "X111111" };
        await TierHandler().Handle(query, CancellationToken.None);

        await _context.InvalidateHmppsCacheAsync("X111111");
        await _context.SaveChangesAsync();
        _service.Setup(x => x.GetTierDetailsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<TierDetailsDto>.Success(new TierDetailsDto { TierScore = "A1" }));
        await TierHandler().Handle(query, CancellationToken.None);

        _context.HmppsCachedResponses.Count(c => c.IsValid).ShouldBe(1);
        _context.HmppsCachedResponses.Count(c => !c.IsValid).ShouldBe(1);
    }

    [Test]
    public async Task Tier_WhenApiFails_DoesNotCache()
    {
        _service.Setup(x => x.GetTierDetailsAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<TierDetailsDto>.Failure("boom"));

        await TierHandler().Handle(new GetTierDetails.Query { ParticipantId = "AAAAAAAA1", Crn = "X111111" }, CancellationToken.None);

        _context.HmppsCachedResponses.ShouldBeEmpty();
    }

    [TestCase("X222222")]
    [TestCase("X999999")]
    public async Task Tier_WhenCrnDoesNotBelongToParticipant_NeverCallsApi(string crn)
    {
        var result = await TierHandler().Handle(new GetTierDetails.Query { ParticipantId = "AAAAAAAA1", Crn = crn }, CancellationToken.None);

        result.Succeeded.ShouldBeFalse();
        _service.VerifyNoOtherCalls();
    }

    [Test]
    public async Task WhenFeatureNotEnabledForTenant_NeverCallsApi()
    {
        _currentUser.SetupGet(x => x.TenantId).Returns("2.");

        var result = await ArnsHandler().Handle(new GetArnsRisk.Query { ParticipantId = "AAAAAAAA1", Crn = "X111111" }, CancellationToken.None);

        result.Succeeded.ShouldBeFalse();
        _service.VerifyNoOtherCalls();
    }

    [Test]
    public async Task WhenIntegrationNotRegistered_ReturnsFailure()
    {
        var handler = new GetArnsRisk.Handler(_unitOfWork.Object, _currentUser.Object, Configuration(), new ServiceCollection().BuildServiceProvider());

        var result = await handler.Handle(new GetArnsRisk.Query { ParticipantId = "AAAAAAAA1", Crn = "X111111" }, CancellationToken.None);

        result.Succeeded.ShouldBeFalse();
    }

    private GetArnsRisk.Handler ArnsHandler() => new(_unitOfWork.Object, _currentUser.Object, Configuration(), ServiceProvider());

    private GetDynamicRisks.Handler DynamicRisksHandler() => new(_unitOfWork.Object, _currentUser.Object, Configuration(), ServiceProvider());

    private GetTierDetails.Handler TierHandler() => new(_unitOfWork.Object, _currentUser.Object, Configuration(), ServiceProvider());

    private IServiceProvider ServiceProvider() => new ServiceCollection()
        .AddSingleton(_service.Object)
        .BuildServiceProvider();

    private static IConfiguration Configuration() => new ConfigurationBuilder()
        .AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Features:HmppsRisk:Enabled"] = "true",
            ["Features:HmppsRisk:Tenants:0"] = TenantId,
        })
        .Build();

    private static Participant CreateParticipant(string id, string crn) =>
        Participant.CreateFrom(
                id: id,
                firstName: "Test",
                middleName: null,
                lastName: "Participant",
                gender: "Male",
                dateOfBirth: new DateTime(1990, 1, 1),
                registrationDetailsJson: null,
                referralSource: "Test",
                referralComments: null,
                locationId: 1,
                nationality: null,
                primaryRecordKeyAtCreation: null,
                ethnicity: null)
            .AddOrUpdateExternalIdentifier(ExternalIdentifier.Create(crn, ExternalIdentifierType.Crn));
}
