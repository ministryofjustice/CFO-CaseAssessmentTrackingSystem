using Cfo.Cats.Domain.Entities.Inductions;
using System.Linq;

namespace Cfo.Cats.Application.Features.Inductions.DTOs;

public record WingInductionDto(Guid Id, string ParticipantId, string WingName, DateTime InductionDate, string InductedBy, InductionPhase[] Phases)
{

}