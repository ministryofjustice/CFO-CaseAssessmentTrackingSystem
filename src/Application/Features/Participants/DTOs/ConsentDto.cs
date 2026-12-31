using Cfo.Cats.Application.Features.Documents.DTOs;
using Cfo.Cats.Domain.Entities.Participants;

namespace Cfo.Cats.Application.Features.Participants.DTOs;

public class ConsentDto
{
    public DateTime ConsentDate { get; set; }
    public Guid? DocumentId { get; set; } 
    
    public DateTime Created { get; set; }
    
    public string? FileName { get; set; }
    
    public string? Version { get; set; }

}
