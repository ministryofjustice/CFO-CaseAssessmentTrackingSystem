using Cfo.Cats.Domain.Entities.Participants;

namespace Cfo.Cats.Application.Features.PathwayPlans.DTOs;

public class PathwayPlanSummaryDto
{
    public required DateTime Created { get; set; }
    public required string CreatedBy { get; set; }
    public DateTime? LastReviewed { get; set; }
    public string? LastReviewedBy { get; set; }

}
