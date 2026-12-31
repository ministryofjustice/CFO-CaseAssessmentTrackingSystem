using Cfo.Cats.Domain.Entities.Assessments;
using Cfo.Cats.Domain.ValueObjects;

namespace Cfo.Cats.Application.Features.Assessments.DTOs;

public class ParticipantAssessmentDto
{
    public required Guid Id { get; set; }
    public required string ParticipantId { get; set; } 
    public required PathwayScore[] PathwayScore { get; set; }
    public required DateTime CreatedDate { get; set; }
    public DateTime? Completed { get;  set; }
    public string? CompletedBy { get; set; }
    public int LocationId { get; set; }
    public string LocationName { get; set; } = string.Empty;

}

