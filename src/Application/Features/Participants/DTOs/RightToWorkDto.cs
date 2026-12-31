using Cfo.Cats.Domain.Entities.Participants;

namespace Cfo.Cats.Application.Features.Participants.DTOs;

public class RightToWorkDto
{
    public DateTime ValidFrom { get; set; }
    public DateTime ValidTo { get; set; }

    public Guid? DocumentId { get; set; }

    public string? FileName { get; set; }

    public DateTime Created { get; set; }

}