using Cfo.Cats.Domain.Entities.Activities;

namespace Cfo.Cats.Application.Features.Activities.DTOs;

public class ActivityQueueEntryDto
{
    public Guid Id { get; init; }

    public Guid ActivityId { get; init; } = Guid.Empty!;
    public DateTime Created { get; init; }
    public string TenantId { get; init; } = null!;
    public string TenantName { get; init; } = null!;
    public string ParticipantName { get; init; } = null!;        
    public string? ParticipantId { get; init; }
        
    public string SupportWorker { get; init; } = null!;
    public string SupportWorkerId { get; init; } = null!;

    public string? AssignedTo { get; init; }

    public bool IsCompleted { get; init; }
    public bool IsAccepted { get; init; }

    public ActivitySummaryDto Activity { get; init; } = null!;

    public DateTime CommencedOn => Activity.CommencedOn;

    public DateTime Expiry => Activity.Expiry;

    public int NoOfPreviousSubmissions { get; set; }

    public NoteDto[] Notes { get; init; } = [];

    public string? Qa1CompletedBy { get; set; }

    public DateTime? SubmittedToQa1 { get; set; }
    

}