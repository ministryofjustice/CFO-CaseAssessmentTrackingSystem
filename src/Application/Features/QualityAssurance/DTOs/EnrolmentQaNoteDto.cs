using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Cfo.Cats.Domain.Entities.Participants;
using Cfo.Cats.Domain.ValueObjects;

namespace Cfo.Cats.Application.Features.QualityAssurance.DTOs;
    #nullable disable
public class EnrolmentQaNoteDto
{
    public required DateTime Created {get; set;}
    public required string Message { get; set; }
    public required string CreatedBy { get; set; }
    public required string TenantName { get; set; }
    public required bool IsExternal { get; set; }
    public string ReturnReason { get; set; }

}