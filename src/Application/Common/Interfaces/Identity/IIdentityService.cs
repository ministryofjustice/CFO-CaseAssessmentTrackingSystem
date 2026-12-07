using Cfo.Cats.Application.Features.Identity.DTOs;
using Cfo.Cats.Application.Common.Security;

namespace Cfo.Cats.Application.Common.Interfaces.Identity;

public interface IIdentityService
{
    Task<bool> IsInRoleAsync(string userId, string role, CancellationToken cancellation = default);
    Task<bool> AuthorizeAsync(string userId, string policyName, CancellationToken cancellation = default);
    Task<Result> DeleteUserAsync(string userId, CancellationToken cancellation = default);
    string GetUserName(string userId);
    Task<List<ApplicationUserDto>?> GetUsers(string? tenantId, CancellationToken cancellation = default);
    Task<Result<ApplicationRoleDto[]>> GetApplicationRolesAsync(CancellationToken cancellation = default);
    Task<Result<List<PermissionModel>>> GetRolePermissionsAsync(string roleId, CancellationToken cancellation = default);
    Task<Result> CreateRoleAsync(ApplicationRoleDto role, CancellationToken cancellation = default);
    Task<Result> UpdateRoleAsync(ApplicationRoleDto role, CancellationToken cancellation = default);
    Task<Result> DeleteRoleAsync(string roleId, CancellationToken cancellation = default);
    Task<Result> UpdateRolePermissionsAsync(string roleId, IEnumerable<PermissionModel> permissions, CancellationToken cancellation = default);
    Task<Result<string>> CreateUserAsync(ApplicationUserDto user, CancellationToken cancellation = default);
    Task<Result> UpdateUserAsync(ApplicationUserDto user, CancellationToken cancellation = default);
    Task<Result> UpdateUserPermissionsAsync(string userId, IEnumerable<PermissionModel> permissions, CancellationToken cancellation = default);
    Task<Result> ChangePasswordAsync(string userId, string currentPassword, string newPassword, CancellationToken cancellation = default);
    Task<Result> UnlockUserAsync(string userId, CancellationToken cancellation = default);
    Task<Result> SetUserStatusAsync(string userId, UserStatus status, DateTimeOffset? lockoutEnd, bool confirmEmail, CancellationToken cancellation = default);
    Task<Result> ResetPasswordAsync(string userId, string password, CancellationToken cancellation = default);
}
