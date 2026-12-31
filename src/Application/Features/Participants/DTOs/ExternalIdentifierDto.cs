using Cfo.Cats.Domain.Entities.Participants;

namespace Cfo.Cats.Application.Features.Participants.DTOs;

public class ExternalIdentifierDto
{
    public string Type {get; set;} = default!;
    public string Value {get;set;} = default!;
    

}