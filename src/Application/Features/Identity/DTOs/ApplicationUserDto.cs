using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Domain.Identity;
using Cfo.Cats.Domain.ValueObjects;

namespace Cfo.Cats.Application.Features.Identity.DTOs;

[Description("Users")]
public class ApplicationUserDto
{
    [Description("User Id")] public string Id { get; set; } = Guid.CreateVersion7().ToString();

    [Description("User Name")] public string UserName { get; set; } = string.Empty;

    [Description("Display Name")] public string DisplayName { get; set; } = string.Empty;

    [Description("Provider")] public string? ProviderId { get; set; }

    [Description("Tenant Id")] public string? TenantId { get; set; }

    [Description("Tenant Name")] public string? TenantName { get; set; }

    [Description("Profile Photo")] public string? ProfilePictureDataUrl { get; set; }

    [Description("Email")] public string Email { get; set; } = string.Empty;

    [Description("Phone Number")] public string? PhoneNumber { get; set; }

    [Description("Superior Id")] public string? SuperiorId { get; set; }

    [Description("Superior Name")] public string? SuperiorName { get; set; }

    [Description("Assigned Roles")] public string[] AssignedRoles { get; set; } = [];

    [Description("Default Role")] public string? DefaultRole => AssignedRoles?.FirstOrDefault();

    [Description("Memorable Date")] public string MemorableDate { get; set; } = string.Empty;

    [Description("Memorable Place")] public string MemorablePlace { get; set; } = string.Empty;

    [Description("Account Status")] public UserStatus Status { get; set; } = UserStatus.PendingActivation;

    [Description("Is Live")] public bool IsLive { get; set; }

    [Description("Status")] public DateTimeOffset? LockoutEnd { get; set; }

    [Description("Notes")] public List<ApplicationUserNoteDto> Notes { get; set; } = [];

    [Description("Last Login")] public DateTime? LastLogin { get; set; }
    
    public UserProfile ToUserProfile() =>
        new()
        {
            UserId = Id,
            ProfilePictureDataUrl = ProfilePictureDataUrl,
            Email = Email,
            PhoneNumber = PhoneNumber,
            DisplayName = DisplayName,
            Provider = ProviderId,
            UserName = UserName,
            TenantId = TenantId,
            TenantName = TenantName,
            SuperiorId = SuperiorId,
            SuperiorName = SuperiorName,
            AssignedRoles = AssignedRoles,
            DefaultRole = DefaultRole
        };

    public bool IsInRole(string role) => AssignedRoles?.Contains(role) ?? false;

}