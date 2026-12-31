using Cfo.Cats.Application.Features.Identity.DTOs;
using Cfo.Cats.Domain.Entities.Notifications;

namespace Cfo.Cats.Application.Features.Notifications.DTOs;

public class NotificationDto
{
    public Guid Id { get; set; }
    public string Heading { get; set; } = default!;
    public string Details { get; set; } = default!;
    
    public DateTime NotificationDate { get; set; }
    public DateTime? ReadDate { get; set; }
    public string? Link { get;set; }

}