using Cfo.Cats.Domain.Entities.Participants;

namespace Cfo.Cats.Application.Features.Timelines.DTOs;

public class TimelineDto
{
    public string Title { get; set; } = default!;
    public string User { get; set; } = default!;
    public string Line1 { get; set; } = default!;
    public string? Line2 { get; set; } 
    public string? Line3 { get; set; } 
    public DateTime OccurredOn { get; set; }
    public string UserTenantId { get; set; } = default!;
    

}