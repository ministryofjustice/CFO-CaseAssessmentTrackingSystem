using Cfo.Cats.Domain.Entities.Inductions;

namespace Cfo.Cats.Application.Features.Inductions.DTOs;

public record HubInductionDto(string ParticipantId, string HubName, DateTime InductionDate, string InductedBy)
{

}
