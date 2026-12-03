using Cfo.Cats.Application.Common.Interfaces;
using Cfo.Cats.Application.Common.Interfaces.Identity;
using Cfo.Cats.Application.Common.Interfaces.Contracts;
using Cfo.Cats.Application.Features.Contracts.DTOs;
using Cfo.Cats.Application.Features.ManagementInformation;
using Cfo.Cats.Application.Features.ManagementInformation.DTOs;
using Cfo.Cats.Application.Features.Payments.Queries;
using Cfo.Cats.Application.Common.Exceptions;
using Cfo.Cats.Application.Common.Models;
using Cfo.Cats.Application.Features.Activities.DTOs;
using Cfo.Cats.Application.Features.Activities.Queries;
using Cfo.Cats.Application.Pipeline;
using Cfo.Cats.Application.SecurityConstants;
using Cfo.Cats.Domain.Common.Enums;
using Cfo.Cats.Domain.Entities.Activities;
using Cfo.Cats.Domain.Entities.Administration;
using Cfo.Cats.Domain.Entities.Documents;
using Cfo.Cats.Domain.Entities.ManagementInformation;
using Cfo.Cats.Domain.Entities.Participants;
using Cfo.Cats.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Moq;
using NUnit.Framework;
using Shouldly;

namespace Cfo.Cats.Application.UnitTests.Activities.Queries;

public class ActivityTemplatePreviewTests
{
    private ApplicationDbContext _db = null!;
    private Mock<ICurrentUserService> _user = null!;
    private IUnitOfWork _unitOfWork = null!;
    private EducationTrainingActivity _activity = null!;
    private Document _document = null!;

    [SetUp]
    public async Task SetUp()
    {
        _db = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        _user = new Mock<ICurrentUserService>();
        _user.SetupGet(x => x.TenantId).Returns("1.");
        _user.SetupGet(x => x.IsInternalUser).Returns(true);
        var uow = new Mock<IUnitOfWork>();
        uow.SetupGet(x => x.DbContext).Returns(_db);
        _unitOfWork = uow.Object;

        var contract = Contract.Create("C001", 1, "Test", "T001", DateTime.Today, DateTime.Today.AddYears(1));
        var location = Location.Create("Test", GenderProvision.Male.Value, LocationType.Wing, "C001", DateTime.Today, DateTime.Today.AddYears(1));
        var task = ObjectiveTask.Create("Task", DateTime.Today.AddDays(7));
        var participant = Participant.CreateFrom("P12345678", "First", null, "Last", null,
            DateTime.Today.AddYears(-30), null, "Test", null, 1, null, null, null);
        var context = new Activity.ActivityContext(ActivityDefinition.EducationandTrainingHub, participant.Id,
            task, location, contract, location, contract, EnrolmentStatus.ApprovedStatus, DateTime.Today, "1.2.", "owner");
        _activity = EducationTrainingActivity.Create(context, "Course", "https://example.com", "Level 1",
            DateTime.Today.AddDays(-1), null, CourseCompletionStatus.Yes);
        _activity.Id = Guid.NewGuid();
        _document = Document.Create("template.pdf", "Template", DocumentType.PDF);
        _activity.AddTemplate(_document);
        _db.Participants.Add(participant);
        _db.Activities.Add(_activity);
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();
    }

    [TearDown]
    public async Task TearDown() => await _db.DisposeAsync();

    [Test]
    public async Task Details_ReturnCurrentFieldsAndTemplateName()
    {
        var result = await Details(_document.Id);

        result.Succeeded.ShouldBeTrue();
        result.Data!.DocumentTitle.ShouldBe("template.pdf");
        result.Data.EducationTrainingTemplate.CourseUrl.ShouldBe("https://example.com");
        result.Data.EducationTrainingTemplate.CourseCompletionStatus.ShouldBe(CourseCompletionStatus.Yes);
        result.Data.EducationTrainingTemplate.CourseCompletedOn.ShouldBeNull();
    }

    [TestCase(false)]
    [TestCase(true)]
    public async Task Details_ReturnEmploymentAndIswFields(bool isw)
    {
        var task = ObjectiveTask.Create("Task", DateTime.Today.AddDays(7));
        var context = new Activity.ActivityContext(
            isw ? ActivityDefinition.ApprovedPremisesWiderCommunity : ActivityDefinition.EmploymentinCommunityHub,
            "P12345678", task, _activity.TookPlaceAtLocation, _activity.TookPlaceAtContract,
            _activity.ParticipantCurrentLocation, _activity.ParticipantCurrentContract,
            EnrolmentStatus.ApprovedStatus, DateTime.Today, "1.2.", "owner");
        ActivityWithTemplate activity = isw
            ? ISWActivity.Create(context, DateTime.Today.AddDays(-10), 2, 4, 5, DateTime.Today)
            : EmploymentActivity.Create(context, "Full time", "Employer", null, "Teacher", "2314", null, null, DateTime.Today);
        activity.Id = Guid.NewGuid();
        var document = Document.Create("other.pdf", "Template", DocumentType.PDF);
        activity.AddTemplate(document);
        _db.Attach(_activity.TookPlaceAtContract);
        _db.Attach(_activity.TookPlaceAtLocation);
        _db.Activities.Add(activity);
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();

        var result = await new GetActivityTemplateDetails.Handler(_unitOfWork, _user.Object)
            .Handle(new GetActivityTemplateDetails.Query { ActivityId = activity.Id, DocumentId = document.Id }, CancellationToken.None);

        result.Succeeded.ShouldBeTrue();
        if (isw)
        {
            result.Data!.ISWTemplate.TotalHoursIntervention.ShouldBe(11);
        }
        else
        {
            result.Data!.EmploymentTemplate.EmployerName.ShouldBe("Employer");
            result.Data.EmploymentTemplate.Sector.ShouldBeNull();
        }

        var template = await ActivityTemplateAccess.VisibleTemplates(_db, "1.")
            .SingleAsync(t => t.ActivityId == activity.Id);
        template.DocumentId.ShouldBe(document.Id);
    }

    [Test]
    public async Task Queries_RejectOtherTenantAndMismatchedDocument()
    {
        (await Details(Guid.NewGuid())).Succeeded.ShouldBeFalse();
        (await History(Guid.NewGuid())).Succeeded.ShouldBeFalse();
        _user.SetupGet(x => x.TenantId).Returns("1.3.");
        (await Details(_document.Id)).Succeeded.ShouldBeFalse();
        (await History(_document.Id)).Succeeded.ShouldBeFalse();
    }

    [Test]
    public async Task History_ShowsCompletedDecisionsInOrderAndExcludesOpenEntries()
    {
        var pqa = new ActivityPqaQueueEntry(_activity.Id, "1.2.", "owner", DateTime.UtcNow, "P12345678")
        {
            Created = new DateTime(2026, 1, 1),
            CreatedBy = "submitter",
            LastModified = new DateTime(2026, 1, 2),
            LastModifiedBy = "pqa"
        };
        pqa.Accept();
        var firstPass = new ActivityQa1QueueEntry(_activity.Id, "1.2.", "owner", DateTime.UtcNow, "P12345678")
        {
            LastModified = new DateTime(2026, 1, 3),
            LastModifiedBy = "qa1"
        };
        firstPass.Return();
        var qa2 = new ActivityQa2QueueEntry(_activity.Id, "1.2.", "owner", DateTime.UtcNow, "P12345678")
        {
            LastModified = new DateTime(2026, 1, 4),
            LastModifiedBy = "qa2"
        };
        qa2.Escalate();
        var resubmission = new ActivityPqaQueueEntry(_activity.Id, "1.2.", "owner", DateTime.UtcNow, "P12345678")
        {
            Created = new DateTime(2026, 1, 5),
            CreatedBy = "another-submitter"
        };
        var open = new ActivityQa1QueueEntry(_activity.Id, "1.2.", "owner", DateTime.UtcNow, "P12345678");
        _db.AddRange(pqa, firstPass, qa2, resubmission, open);
        await _db.SaveChangesAsync();

        var result = await History(_document.Id);

        result.Succeeded.ShouldBeTrue();
        result.Data!.Select(e => (e.Stage, e.Outcome, e.UserId)).ShouldBe(new[]
        {
            ("Provider QA", "Entered queue", "submitter"),
            ("Provider QA", "Accepted", "pqa"),
            ("First pass", "Returned", "qa1"),
            ("CFO QA", "Escalated", "qa2"),
            ("Provider QA", "Entered queue", "another-submitter")
        });
    }

    [Test]
    public async Task History_ShowsReturnBeforeProviderReentryWithTheSameTimestamp()
    {
        var submitted = new DateTime(2026, 11, 30, 10, 4, 52);
        var returned = new DateTime(2026, 11, 30, 10, 8, 56).AddTicks(3735430);
        var pqa = new ActivityPqaQueueEntry(_activity.Id, "1.2.", "owner", submitted, "P12345678")
        {
            Created = submitted,
            LastModified = submitted.AddMinutes(2)
        };
        pqa.Accept();
        var qa1 = new ActivityQa1QueueEntry(_activity.Id, "1.2.", "owner", submitted, "P12345678")
        {
            LastModified = submitted.AddMinutes(3)
        };
        qa1.Accept();
        var qa2 = new ActivityQa2QueueEntry(_activity.Id, "1.2.", "owner", submitted, "P12345678")
        {
            LastModified = returned
        };
        qa2.Return();
        var resubmission = new ActivityPqaQueueEntry(_activity.Id, "1.2.", "owner", submitted, "P12345678")
        {
            Created = returned,
            LastModified = returned.AddMinutes(2)
        };
        resubmission.Accept();
        var secondQa1 = new ActivityQa1QueueEntry(_activity.Id, "1.2.", "owner", submitted, "P12345678")
        {
            LastModified = returned.AddMinutes(3)
        };
        secondQa1.Accept();
        var secondQa2 = new ActivityQa2QueueEntry(_activity.Id, "1.2.", "owner", submitted, "P12345678")
        {
            LastModified = returned.AddMinutes(4)
        };
        secondQa2.Accept();
        _db.AddRange(pqa, qa1, qa2, resubmission, secondQa1, secondQa2);
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();

        var result = await History(_document.Id);

        result.Succeeded.ShouldBeTrue();
        result.Data!.Select(e => (e.Stage, e.Outcome)).ShouldBe(new[]
        {
            ("Provider QA", "Entered queue"),
            ("Provider QA", "Accepted"),
            ("First pass", "Accepted"),
            ("CFO QA", "Returned"),
            ("Provider QA", "Entered queue"),
            ("Provider QA", "Accepted"),
            ("First pass", "Accepted"),
            ("CFO QA", "Accepted")
        });
        result.Data[3].LastUpdated.ShouldBe(returned);
        result.Data[4].LastUpdated.ShouldBe(returned);
    }

    [Test]
    public async Task History_ShowsEntryBeforeItsAcceptanceWhenTimestampsMatch()
    {
        var timestamp = new DateTime(2026, 11, 30, 10, 4, 52);
        var pqa = new ActivityPqaQueueEntry(_activity.Id, "1.2.", "owner", timestamp, "P12345678")
        {
            Created = timestamp,
            LastModified = timestamp
        };
        pqa.Accept();
        _db.Add(pqa);
        await _db.SaveChangesAsync();

        var result = await History(_document.Id);

        result.Succeeded.ShouldBeTrue();
        result.Data!.Select(e => e.Outcome).ShouldBe(new[] { "Entered queue", "Accepted" });
    }

    [Test]
    public async Task History_AssociatesNotesAndReturnReasonsWithTheirQueueEntries()
    {
        var pqa = new ActivityPqaQueueEntry(_activity.Id, "1.2.", "owner", DateTime.UtcNow, "P12345678");
        pqa.AddNote("Provider review comment");
        pqa.Return();

        var qa1 = new ActivityQa1QueueEntry(_activity.Id, "1.2.", "owner", DateTime.UtcNow, "P12345678");
        qa1.AddNote("First pass comment");
        qa1.Accept();

        var qa2 = new ActivityQa2QueueEntry(_activity.Id, "1.2.", "owner", DateTime.UtcNow, "P12345678");
        qa2.AddNote("Internal review");
        qa2.AddNote("Please amend the template", isExternal: true, feedbackType: FeedbackType.Returned, returnReason: "Evidence missing");
        qa2.Notes.Last().CreatedBy = "reviewer";
        qa2.Notes.Last().Created = new DateTime(2026, 1, 4);
        qa2.Return();

        var qa2Second = new ActivityQa2QueueEntry(_activity.Id, "1.2.", "owner", DateTime.UtcNow, "P12345678");
        qa2Second.AddNote("Second review");
        qa2Second.Accept();

        var escalation = new ActivityEscalationQueueEntry(_activity.Id, "1.2.", "owner", DateTime.UtcNow, "P12345678");
        escalation.AddNote("Escalation comment");
        escalation.AddNote("Please correct the evidence", isExternal: true, feedbackType: FeedbackType.Returned, returnReason: "Incorrect evidence");
        escalation.Return();

        var openEscalation = new ActivityEscalationQueueEntry(_activity.Id, "1.2.", "owner", DateTime.UtcNow, "P12345678");
        openEscalation.AddNote("Pending review comment");
        var otherActivity = new ActivityQa2QueueEntry(Guid.NewGuid(), "1.2.", "owner", DateTime.UtcNow, "P12345678");
        otherActivity.AddNote("Unrelated note", isExternal: true, returnReason: "Unrelated reason");
        otherActivity.Return();
        _db.AddRange(pqa, qa1, qa2, qa2Second, escalation, openEscalation, otherActivity);
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();

        var result = await History(_document.Id);

        result.Succeeded.ShouldBeTrue();
        var entries = result.Data!;
        entries.Single(e => e.Stage == "Provider QA" && e.Outcome == "Entered queue").Notes.ShouldBeEmpty();
        entries.Single(e => e.Stage == "Provider QA" && e.Outcome == "Returned").Notes.Single().Kind.ShouldBe("Provider QA note");
        entries.Single(e => e.Stage == "First pass").Notes.Single().Message.ShouldBe("First pass comment");
        var qa2Notes = entries.Single(e => e.Stage == "CFO QA" && e.Outcome == "Returned").Notes;
        qa2Notes.Length.ShouldBe(2);
        qa2Notes.Single(n => n.Kind == "Internal note").Message.ShouldBe("Internal review");
        var providerNote = qa2Notes.Single(n => n.Kind == "Message to provider");
        providerNote.Message.ShouldBe("Please amend the template");
        providerNote.ReturnReason.ShouldBe("Evidence missing");
        providerNote.UserId.ShouldBe("reviewer");
        providerNote.Created.ShouldBe(new DateTime(2026, 1, 4));
        entries.Single(e => e.Stage == "CFO QA" && e.Outcome == "Accepted").Notes.Single().Message.ShouldBe("Second review");
        entries.Single(e => e.Stage == "Escalation" && e.Outcome == "Returned")
            .Notes.Single(n => n.Kind == "Message to provider").ReturnReason.ShouldBe("Incorrect evidence");
        entries.Single(e => e.Stage == "Escalation" && e.Outcome == "In progress")
            .Notes.Single().Message.ShouldBe("Pending review comment");
        entries.SelectMany(e => e.Notes).ShouldNotContain(n => n.Message == "Unrelated note");
    }

    [TestCase("1.", false, true)]
    [TestCase("1.3.", false, false)]
    [TestCase("1.", true, false)]
    public async Task Payments_OnlyExposeTemplatesForAccessibleActivities(string tenantId, bool archived, bool canPreview)
    {
        _activity.Created = DateTime.UtcNow;
        _activity.Approve("owner");
        _db.EducationPayments.Add(EducationPayment.CreatePayableEducationPayment(_activity, DateTime.Today));
        if (archived)
        {
            var participant = await _db.Participants.SingleAsync();
            participant.TransitionTo(EnrolmentStatus.ArchivedStatus, null, null);
        }
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();
        _user.SetupGet(x => x.TenantId).Returns(tenantId);
        var contracts = new Mock<IContractService>();
        contracts.Setup(x => x.GetVisibleContracts(tenantId)).Returns(new[]
        {
            new ContractDto { Id = "C001", Name = "Test", TenantId = tenantId }
        });

        var result = await new GetParticipantPayments.Handler(_unitOfWork, _user.Object, contracts.Object)
            .Handle(new GetParticipantPayments.Query { ParticipantId = "P12345678" }, CancellationToken.None);

        result.Succeeded.ShouldBeTrue();
        var payment = result.Data!.Items.Single();
        payment.ActivityId.ShouldBe(_activity.Id);
        payment.DocumentId.ShouldBe(canPreview ? _document.Id : null);
    }

    [TestCase("1.", false, true, false)]
    [TestCase("1.3.", false, false, false)]
    [TestCase("1.", true, false, false)]
    [TestCase("1.", false, true, true)]
    public async Task DeliveryPayments_OnlyExposeAccessibleTemplates(string tenantId, bool archived, bool canPreview, bool ambiguous)
    {
        _db.Tenants.AddRange(Tenant.Create("T001", "Contract", "Contract", null),
            Tenant.Create("1.2.", "Activity", "Activity", null));
        _activity.Created = DateTime.UtcNow;
        _activity.Approve("owner");
        var task = ObjectiveTask.Create("Task", DateTime.Today.AddDays(7));
        var context = new Activity.ActivityContext(ActivityDefinition.EmploymentinCommunityHub,
            "P12345678", task, _activity.TookPlaceAtLocation, _activity.TookPlaceAtContract,
            _activity.ParticipantCurrentLocation, _activity.ParticipantCurrentContract,
            EnrolmentStatus.ApprovedStatus, DateTime.Today, "1.2.", "owner");
        var employment = EmploymentActivity.Create(context, "Full time", "Employer", null, "Teacher", "2314", null, null, DateTime.Today);
        employment.Id = Guid.NewGuid();
        employment.Created = DateTime.UtcNow;
        employment.Approve("owner");
        var employmentDocument = Document.Create("employment.pdf", "Template", DocumentType.PDF);
        employment.AddTemplate(employmentDocument);
        _db.Update(_activity);
        _db.Activities.Add(employment);

        var activityPayment = ActivityPayment.CreatePayableActivityPayment(_activity, DateTime.Today);
        var educationPayment = EducationPayment.CreatePayableEducationPayment(_activity, DateTime.Today);
        var employmentPayment = EmploymentPayment.CreateEmploymentPayment(employment, DateTime.Today);
        _db.ActivityPayments.Add(activityPayment);
        _db.EducationPayments.Add(educationPayment);
        _db.EmploymentPayments.Add(employmentPayment);
        if (ambiguous)
        {
            var duplicateContext = new Activity.ActivityContext(ActivityDefinition.EducationandTrainingHub,
                "P12345678", task, _activity.TookPlaceAtLocation, _activity.TookPlaceAtContract,
                _activity.ParticipantCurrentLocation, _activity.ParticipantCurrentContract,
                EnrolmentStatus.ApprovedStatus, _activity.CommencedOn, "1.2.", "owner");
            var duplicate = EducationTrainingActivity.Create(duplicateContext, "Course", "https://example.com", "Level 1",
                DateTime.Today.AddDays(-1), null, CourseCompletionStatus.Yes);
            duplicate.Id = Guid.NewGuid();
            duplicate.Created = _activity.Created;
            duplicate.Approve("owner");
            duplicate.AddTemplate(Document.Create("duplicate.pdf", "Template", DocumentType.PDF));
            _db.Activities.Add(duplicate);
            _db.ActivityPayments.Add(ActivityPayment.CreatePayableActivityPayment(duplicate, DateTime.Today));
        }
        _db.DateDimensions.Add(new DateDimension
        {
            TheDate = activityPayment.PaymentPeriod,
            TheMonth = activityPayment.PaymentPeriod.Month,
            TheYear = activityPayment.PaymentPeriod.Year,
            TheDaySuffix = "", TheDayName = "", TheMonthName = "",
            MMYYYY = "", Style101 = "", Style103 = "", Style112 = "", Style120 = ""
        });
        if (archived)
        {
            var participant = await _db.Participants.SingleAsync();
            participant.TransitionTo(EnrolmentStatus.ArchivedStatus, null, null);
        }
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();
        _user.SetupGet(x => x.TenantId).Returns(tenantId);
        var targets = new Mock<ITargetsProvider>();
        targets.Setup(x => x.GetTarget(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>()))
            .Returns((string contract, int _, int _) => ContractTargetDto.EmptyTarget(contract));
        var month = activityPayment.PaymentPeriod.Month;
        var year = activityPayment.PaymentPeriod.Year;

        var activities = await new GetActivityPayments.Handler(_unitOfWork, targets.Object, _user.Object)
            .Handle(new GetActivityPayments.Query { Month = month, Year = year, TenantId = tenantId, ContractId = "C001" }, CancellationToken.None);
        var education = await new GetEducationPayments.Handler(_unitOfWork, targets.Object, _user.Object)
            .Handle(new GetEducationPayments.Query { Month = month, Year = year, TenantId = tenantId, ContractId = "C001" }, CancellationToken.None);
        var employmentResult = await new GetEmploymentPayments.Handler(_unitOfWork, targets.Object, _user.Object)
            .Handle(new GetEmploymentPayments.Query { Month = month, Year = year, TenantId = tenantId, ContractId = "C001" }, CancellationToken.None);

        activities.Succeeded.ShouldBeTrue();
        education.Succeeded.ShouldBeTrue();
        employmentResult.Succeeded.ShouldBeTrue();
        activities.Data!.Items.Single().DocumentId.ShouldBe(canPreview && !ambiguous ? _document.Id : null);
        if (ambiguous)
        {
            activities.Data.Items.Single().ActivityId.ShouldBeNull();
        }
        education.Data!.Items.Single().DocumentId.ShouldBe(canPreview ? _document.Id : null);
        employmentResult.Data!.Items.Single().DocumentId.ShouldBe(canPreview ? employmentDocument.Id : null);

        var exportActivities = await new GetActivityPayments.Handler(_unitOfWork, targets.Object, null)
            .Handle(new GetActivityPayments.Query { Month = month, Year = year, TenantId = tenantId, ContractId = "C001" }, CancellationToken.None);
        var exportEducation = await new GetEducationPayments.Handler(_unitOfWork, targets.Object, null)
            .Handle(new GetEducationPayments.Query { Month = month, Year = year, TenantId = tenantId, ContractId = "C001" }, CancellationToken.None);
        var exportEmployment = await new GetEmploymentPayments.Handler(_unitOfWork, targets.Object, null)
            .Handle(new GetEmploymentPayments.Query { Month = month, Year = year, TenantId = tenantId, ContractId = "C001" }, CancellationToken.None);
        exportActivities.Data!.Items.Length.ShouldBe(activities.Data.Items.Length);
        exportEducation.Data!.Items.Length.ShouldBe(education.Data.Items.Length);
        exportEmployment.Data!.Items.Length.ShouldBe(employmentResult.Data.Items.Length);
        exportActivities.Data.Items.Single().DocumentId.ShouldBeNull();
        exportEducation.Data.Items.Single().DocumentId.ShouldBeNull();
        exportEmployment.Data.Items.Single().DocumentId.ShouldBeNull();
    }

    [Test]
    public async Task VisibleTemplates_OnlyReturnsAccessibleDocuments()
    {
        (await ActivityTemplateAccess.VisibleTemplates(_db, "1.").SingleAsync()).DocumentId.ShouldBe(_document.Id);
        (await ActivityTemplateAccess.VisibleTemplates(_db, "1.3.").ToArrayAsync()).ShouldBeEmpty();
        (await ActivityTemplateAccess.VisibleTemplates(_db, null).ToArrayAsync()).ShouldBeEmpty();
        var participant = await _db.Participants.SingleAsync();
        participant.TransitionTo(EnrolmentStatus.ArchivedStatus, null, null);
        await _db.SaveChangesAsync();
        (await ActivityTemplateAccess.VisibleTemplates(_db, "1.").ToArrayAsync()).ShouldBeEmpty();
    }

    [Test]
    public void VisibleTemplates_TranslatesForSqlServer()
    {
        using var sqlDb = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer("Server=localhost;Database=Cats;Trusted_Connection=True;TrustServerCertificate=True").Options);

        var sql = ActivityTemplateAccess.VisibleTemplates(sqlDb, "1.").ToQueryString();
        sql.ShouldContain("EnrolmentStatus");
        sql.ShouldContain("TenantId");
        sql.ShouldContain("DocumentId");
        sql.ShouldNotContain("DateOfBirth");
    }

    [Test]
    public void ActivityPayments_WithTemplateIdentifiers_TranslatesForSqlServer()
    {
        using var sqlDb = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer("Server=localhost;Database=Cats;Trusted_Connection=True;TrustServerCertificate=True").Options);
        var uow = new Mock<IUnitOfWork>();
        uow.SetupGet(x => x.DbContext).Returns(sqlDb);

        var sql = GetActivityPayments.BuildItems(uow.Object, new GetActivityPayments.Query
        {
            Month = 11,
            Year = 2026,
            TenantId = "1."
        }, "1.").ToQueryString();

        sql.ShouldContain("ActivityId");
        sql.ShouldContain("Reassessment");
        sql.ShouldContain("DocumentId");
    }

    [Test]
    [Explicit("Requires the local SQL Server test database via CATS_TEST_SQL_CONNECTION")]
    public async Task DeliveryPayments_ExecuteAgainstSqlServer()
    {
        var connection = Environment.GetEnvironmentVariable("CATS_TEST_SQL_CONNECTION")
            ?? throw new InvalidOperationException("Set CATS_TEST_SQL_CONNECTION to the local test database.");
        await using var sqlDb = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer(connection).Options);
        var uow = new Mock<IUnitOfWork>();
        uow.SetupGet(x => x.DbContext).Returns(sqlDb);
        var targets = new Mock<ITargetsProvider>();
        targets.Setup(x => x.GetTarget(It.IsAny<string>(), It.IsAny<int>(), It.IsAny<int>()))
            .Returns((string contract, int _, int _) => ContractTargetDto.EmptyTarget(contract));

        var activityQuery = new GetActivityPayments.Query { Month = 11, Year = 2026, TenantId = "1." };
        var withTemplates = await new GetActivityPayments.Handler(uow.Object, targets.Object, _user.Object)
            .Handle(activityQuery, CancellationToken.None);
        var export = await new GetActivityPayments.Handler(uow.Object, targets.Object, null)
            .Handle(activityQuery, CancellationToken.None);
        withTemplates.Succeeded.ShouldBeTrue();
        export.Succeeded.ShouldBeTrue();
        withTemplates.Data!.Items.Length.ShouldBe(export.Data!.Items.Length);
        export.Data.Items.ShouldAllBe(item => item.DocumentId == null);

        var educationQuery = new GetEducationPayments.Query { Month = 11, Year = 2026, TenantId = "1." };
        var employmentQuery = new GetEmploymentPayments.Query { Month = 11, Year = 2026, TenantId = "1." };
        var education = await new GetEducationPayments.Handler(uow.Object, targets.Object, _user.Object)
            .Handle(educationQuery, CancellationToken.None);
        var employment = await new GetEmploymentPayments.Handler(uow.Object, targets.Object, _user.Object)
            .Handle(employmentQuery, CancellationToken.None);
        var educationExport = await new GetEducationPayments.Handler(uow.Object, targets.Object, null)
            .Handle(educationQuery, CancellationToken.None);
        var employmentExport = await new GetEmploymentPayments.Handler(uow.Object, targets.Object, null)
            .Handle(employmentQuery, CancellationToken.None);
        education.Succeeded.ShouldBeTrue();
        employment.Succeeded.ShouldBeTrue();
        educationExport.Data!.Items.Length.ShouldBe(education.Data!.Items.Length);
        employmentExport.Data!.Items.Length.ShouldBe(employment.Data!.Items.Length);
        educationExport.Data.Items.ShouldAllBe(item => item.DocumentId == null);
        employmentExport.Data.Items.ShouldAllBe(item => item.DocumentId == null);
    }

    [Test]
    public async Task History_AttachesNotesToOpenProviderQueueEntry()
    {
        var pqa = new ActivityPqaQueueEntry(_activity.Id, "1.2.", "owner", DateTime.UtcNow, "P12345678");
        pqa.AddNote("Pending provider comment");
        _db.Add(pqa);
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();

        var result = await History(_document.Id);

        result.Succeeded.ShouldBeTrue();
        var entry = result.Data!.Single();
        entry.Outcome.ShouldBe("Entered queue");
        entry.Notes.Single().Message.ShouldBe("Pending provider comment");
    }

    [Test]
    public async Task Details_AllowNonInternalUsersWithinTheirTenant()
    {
        _user.SetupGet(x => x.IsInternalUser).Returns(false);

        var result = await Details(_document.Id);

        result.Succeeded.ShouldBeTrue();
        result.Data!.EducationTrainingTemplate.CourseUrl.ShouldBe("https://example.com");

        _user.SetupGet(x => x.TenantId).Returns("1.3.");
        (await Details(_document.Id)).Succeeded.ShouldBeFalse();
    }

    [Test]
    public async Task History_RequiresTenant()
    {
        _user.SetupGet(x => x.TenantId).Returns(string.Empty);
        (await History(_document.Id)).Succeeded.ShouldBeFalse();
    }

    [Test]
    public async Task Queries_RejectArchivedParticipants()
    {
        var participant = await _db.Participants.SingleAsync();
        participant.TransitionTo(EnrolmentStatus.ArchivedStatus, null, null);
        await _db.SaveChangesAsync();

        (await Details(_document.Id)).Succeeded.ShouldBeFalse();
        (await History(_document.Id)).Succeeded.ShouldBeFalse();
    }

    [Test]
    public void AccessFilter_TranslatesForSqlServer()
    {
        using var sqlDb = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer("Server=localhost;Database=Cats;Trusted_Connection=True;TrustServerCertificate=True").Options);

        var sql = ActivityTemplateAccess.VisibleTemplate(sqlDb, _activity.Id, _document.Id, "1.")
            .Select(a => a.Id).ToQueryString();

        sql.ShouldContain("EnrolmentStatus");
        sql.ShouldContain("TenantId");
        sql.ShouldContain("DocumentId");
        sql.ShouldNotContain("[Consent]");
        sql.ShouldNotContain("[Note]");
        sql.ShouldNotContain("DateOfBirth");
    }

    [Test]
    public void DetailsProjection_TranslatesWithoutParticipantOrDocumentEntities()
    {
        using var sqlDb = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer("Server=localhost;Database=Cats;Trusted_Connection=True;TrustServerCertificate=True").Options);

        var sql = GetActivityTemplateDetails.ProjectDetails(
            ActivityTemplateAccess.VisibleTemplate(sqlDb, _activity.Id, _document.Id, "1."),
            sqlDb, _document.Id).ToQueryString();

        sql.ShouldContain("CourseUrl");
        sql.ShouldContain("EmployerName");
        sql.ShouldContain("HoursPerformedPre");
        sql.ShouldNotContain("DateOfBirth");
        sql.ShouldNotContain("NINo");
        sql.ShouldNotContain("[Consent]");
        sql.ShouldNotContain("[Note]");
    }

    [Test]
    public async Task Details_DoNotLoadParticipantOrDocumentEntities()
    {
        var result = await Details(_document.Id);

        result.Succeeded.ShouldBeTrue();
        result.Data!.Participant.ShouldBeNull();
        result.Data.Document.ShouldBeNull();
        result.Data.EducationTrainingTemplate.Document.ShouldBeNull();
        result.Data.Location!.Name.ShouldBe("Test");
        _db.ChangeTracker.Entries().ShouldBeEmpty();
    }

    [Test]
    public void QueueNotes_TranslateForSqlServer()
    {
        using var sqlDb = new ApplicationDbContext(new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlServer("Server=localhost;Database=Cats;Trusted_Connection=True;TrustServerCertificate=True").Options);
        var activityId = _activity.Id;

        sqlDb.ActivityPqaQueue.AsNoTracking().Where(e => e.ActivityId == activityId).Include(e => e.Notes)
            .ToQueryString().ShouldContain("PqaQueueNote");
        sqlDb.ActivityQa1Queue.AsNoTracking().Where(e => e.ActivityId == activityId).Include(e => e.Notes)
            .ToQueryString().ShouldContain("Qa1QueueNote");
        sqlDb.ActivityQa2Queue.AsNoTracking().Where(e => e.ActivityId == activityId).Include(e => e.Notes)
            .ToQueryString().ShouldContain("Qa2QueueNote");
        sqlDb.ActivityEscalationQueue.AsNoTracking().Where(e => e.ActivityId == activityId).Include(e => e.Notes)
            .ToQueryString().ShouldContain("EscalationNote");
    }

    [Test]
    public async Task Queries_EnforceTheirDistinctPoliciesBeforeRunning()
    {
        _user.SetupGet(x => x.UserId).Returns("user");
        var identity = new Mock<IIdentityService>();
        _user.SetupGet(x => x.IsInternalUser).Returns(false);
        identity.Setup(x => x.AuthorizeAsync("user", SecurityPolicies.AuthorizedUser, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        identity.Setup(x => x.AuthorizeAsync("user", SecurityPolicies.ServiceDeskManagement, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);

        var details = new QueryAuthorizationBehaviour<GetActivityTemplateDetails.Query, Result<ActivityQaDetailsDto>>(_user.Object, identity.Object);
        var detailResult = await details.Handle(
            new GetActivityTemplateDetails.Query { ActivityId = _activity.Id, DocumentId = _document.Id },
            () => Task.FromResult(Result<ActivityQaDetailsDto>.Success(new ActivityQaDetailsDto
            {
                TaskId = Guid.Empty,
                Created = DateTime.UtcNow,
                Status = ActivityStatus.PendingStatus,
                ParticipantId = "P12345678",
                Definition = ActivityDefinition.EducationandTrainingHub,
                EmploymentTemplate = null!,
                EducationTrainingTemplate = null!,
                ISWTemplate = null!
            })), CancellationToken.None);
        detailResult.Succeeded.ShouldBeTrue();
        identity.Verify(x => x.AuthorizeAsync("user", SecurityPolicies.AuthorizedUser, It.IsAny<CancellationToken>()), Times.Once);

        var history = new QueryAuthorizationBehaviour<GetActivityDecisionHistory.Query, Result<GetActivityDecisionHistory.Entry[]>>(_user.Object, identity.Object);
        await Should.ThrowAsync<ForbiddenException>(() => history.Handle(
            new GetActivityDecisionHistory.Query { ActivityId = _activity.Id, DocumentId = _document.Id },
            () => throw new InvalidOperationException("The handler must not run."), CancellationToken.None));

        identity.Setup(x => x.AuthorizeAsync("user", SecurityPolicies.ServiceDeskManagement, It.IsAny<CancellationToken>()))
            .ReturnsAsync(true);
        var historyQuery = new GetActivityDecisionHistory.Query { ActivityId = _activity.Id, DocumentId = _document.Id };
        var historyResult = await history.Handle(historyQuery,
            () => new GetActivityDecisionHistory.Handler(_unitOfWork, _user.Object).Handle(historyQuery, CancellationToken.None),
            CancellationToken.None);
        historyResult.Succeeded.ShouldBeTrue();

        _user.SetupGet(x => x.TenantId).Returns("1.3.");
        var inaccessible = await history.Handle(historyQuery,
            () => new GetActivityDecisionHistory.Handler(_unitOfWork, _user.Object).Handle(historyQuery, CancellationToken.None),
            CancellationToken.None);
        inaccessible.Succeeded.ShouldBeFalse();

        identity.Setup(x => x.AuthorizeAsync("user", SecurityPolicies.AuthorizedUser, It.IsAny<CancellationToken>()))
            .ReturnsAsync(false);
        await Should.ThrowAsync<ForbiddenException>(() => details.Handle(
            new GetActivityTemplateDetails.Query { ActivityId = _activity.Id, DocumentId = _document.Id },
            () => throw new InvalidOperationException("The handler must not run."), CancellationToken.None));
    }

    private Task<Cfo.Cats.Application.Common.Models.Result<ActivityQaDetailsDto>> Details(Guid documentId) =>
        new GetActivityTemplateDetails.Handler(_unitOfWork, _user.Object)
            .Handle(new GetActivityTemplateDetails.Query { ActivityId = _activity.Id, DocumentId = documentId }, CancellationToken.None);

    private Task<Cfo.Cats.Application.Common.Models.Result<GetActivityDecisionHistory.Entry[]>> History(Guid documentId) =>
        new GetActivityDecisionHistory.Handler(_unitOfWork, _user.Object)
            .Handle(new GetActivityDecisionHistory.Query { ActivityId = _activity.Id, DocumentId = documentId }, CancellationToken.None);
}
