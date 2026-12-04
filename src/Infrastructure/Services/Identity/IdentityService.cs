using AutoMapper;
using AutoMapper.QueryableExtensions;
using Cfo.Cats.Application.Common.Exceptions;
using Cfo.Cats.Application.Common.Security;
using Cfo.Cats.Application.Features.Identity.DTOs;
using Cfo.Cats.Domain.Common.Enums;
using Cfo.Cats.Domain.Identity;
using Cfo.Cats.Infrastructure.Extensions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Localization;
using ZiggyCreatures.Caching.Fusion;

namespace Cfo.Cats.Infrastructure.Services.Identity;

public class IdentityService : IIdentityService
{
    private readonly IAuthorizationService _authorizationService;
    private readonly IStringLocalizer<IdentityService> _localizer;
    private readonly IFusionCache _fusionCache;
    private readonly IMapper _mapper;
    private readonly IUserClaimsPrincipalFactory<ApplicationUser> _userClaimsPrincipalFactory;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<ApplicationRole> _roleManager;
    private readonly IUserService _userService;

    public IdentityService(
        IServiceScopeFactory scopeFactory,
        IFusionCache fusionCache,
        IMapper mapper,
        IStringLocalizer<IdentityService> localizer,
        IUserService userService)
    {
        var scope = scopeFactory.CreateScope();
        _userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        _roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<ApplicationRole>>();
        _userClaimsPrincipalFactory =
            scope.ServiceProvider.GetRequiredService<IUserClaimsPrincipalFactory<ApplicationUser>>();
        _authorizationService = scope.ServiceProvider.GetRequiredService<IAuthorizationService>();
 
        _fusionCache = fusionCache;
        _mapper = mapper;
        _localizer = localizer;
        _userService = userService;
    }

    private TimeSpan RefreshInterval => TimeSpan.FromMinutes(60);

    public async Task<string?> GetUserNameAsync(string userId, CancellationToken cancellation = default)
    {
        var key = $"GetUserNameAsync:{userId}";
        var user = await _fusionCache.GetOrSetAsync(key,
             t => _userManager.Users.SingleOrDefaultAsync(u => u.Id == userId, cancellationToken: t), RefreshInterval, token: cancellation);
        return user?.UserName;
    }

    public string GetUserName(string userId)
    {
        var key = $"GetUserName-byId:{userId}";
        var user = _fusionCache.GetOrSet(key, _ => _userManager.Users.SingleOrDefault(u => u.Id == userId), RefreshInterval);
        return user?.UserName ?? string.Empty;
    }

    public async Task<bool> IsInRoleAsync(string userId, string role, CancellationToken cancellation = default)
    {
        var user = await _userManager.Users.SingleOrDefaultAsync(u => u.Id == userId, cancellation) ??
                   throw new NotFoundException(_localizer["User Not Found."]);
        return await _userManager.IsInRoleAsync(user, role);
    }

    public async Task<bool> AuthorizeAsync(string userId, string policyName, CancellationToken cancellation = default)
    {
        var user = await _userManager.Users.SingleOrDefaultAsync(u => u.Id == userId, cancellation) ??
                   throw new NotFoundException(_localizer["User Not Found."]);
        var principal = await _userClaimsPrincipalFactory.CreateAsync(user);
        var result = await _authorizationService.AuthorizeAsync(principal, policyName);
        return result.Succeeded;
    }

    public async Task<Result> DeleteUserAsync(string userId, CancellationToken cancellation = default)
    {
        var user = await _userManager.Users.SingleOrDefaultAsync(u => u.Id == userId, cancellation) ??
                   throw new NotFoundException(_localizer["User Not Found."]);
        var result = await _userManager.DeleteAsync(user);
        return result.ToApplicationResult();
    }

    public async Task<IDictionary<string, string?>> FetchUsers(string roleName,
        CancellationToken cancellation = default)
    {
        var result = await _userManager.Users
            .Where(x => x.UserRoles.Any(y => y.Role.Name == roleName))
            .Include(x => x.UserRoles)
            .ToDictionaryAsync(x => x.UserName!, y => y.DisplayName, cancellation);
        return result;
    }

    public async Task UpdateLiveStatus(string userId, bool isLive, CancellationToken cancellation = default)
    {
        var user = await _userManager.Users.FirstOrDefaultAsync(x => x.Id == userId && x.IsLive != isLive, cancellationToken: cancellation);
        if (user is not null)
        {
            user.IsLive = isLive;
            await _userManager.UpdateAsync(user);
            _userService.Refresh();
        }
    }

    public async Task<ApplicationUserDto?> GetApplicationUserDto(string userName,
        CancellationToken cancellation = default)
    {
        var key = GetApplicationUserCacheKey(userName);
        var result = await _fusionCache.GetOrSetAsync(key,
            _ =>  _userManager.Users.Where(x => x.UserName == userName).Include(x => x.UserRoles)
                .ThenInclude(x => x.Role).ProjectTo<ApplicationUserDto>(_mapper.ConfigurationProvider)
                .FirstOrDefaultAsync(cancellation), RefreshInterval, token: cancellation);
        return result;
    }

    public async Task<List<ApplicationUserDto>?> GetUsers(string? tenantId, CancellationToken cancellation = default)
    {
        var key = $"GetApplicationUserDtoListWithTenantId:{tenantId}";
        Func<string?, CancellationToken, Task<List<ApplicationUserDto>?>> getUsersByTenantId =
            async (tenantId, token) =>
            {
                if (string.IsNullOrEmpty(tenantId))
                {
                    return await _userManager.Users.Include(x => x.UserRoles).ThenInclude(x => x.Role)
                        .ProjectTo<ApplicationUserDto>(_mapper.ConfigurationProvider).ToListAsync(cancellationToken: token);
                }
                return await _userManager.Users.Where(x => x.TenantId == tenantId).Include(x => x.UserRoles)
                    .ThenInclude(x => x.Role)
                    .ProjectTo<ApplicationUserDto>(_mapper.ConfigurationProvider).ToListAsync(cancellationToken: token);
            };
        var result = await _fusionCache.GetOrSetAsync(key, _=>getUsersByTenantId(tenantId, cancellation), RefreshInterval, token: cancellation);
        return result;
    }

    public async Task<Result<ApplicationRoleDto[]>> GetApplicationRolesAsync(CancellationToken cancellation = default)
    {
        var roles = await _roleManager.Roles
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .ProjectTo<ApplicationRoleDto>(_mapper.ConfigurationProvider)
            .ToArrayAsync(cancellationToken: cancellation);

        return Result<ApplicationRoleDto[]>.Success(roles);
    }

    public async Task<Result<string>> CreateUserAsync(ApplicationUserDto userDto, CancellationToken cancellation = default)
    {
        var applicationUser = _mapper.Map<ApplicationUser>(userDto);
        applicationUser.EmailConfirmed = true;
        applicationUser.Status = UserStatus.PendingActivation;
        applicationUser.TwoFactorEnabled = true;
        applicationUser.PhoneNumberConfirmed = string.IsNullOrWhiteSpace(applicationUser.PhoneNumber) == false;

        var identityResult = await _userManager.CreateAsync(applicationUser);
        if (identityResult.Succeeded is false)
        {
            return Result<string>.Failure(identityResult.Errors.Select(x => x.Description).ToArray());
        }

        if (userDto.AssignedRoles.Length > 0)
        {
            var roleResult = await _userManager.AddToRolesAsync(applicationUser, userDto.AssignedRoles);
            if (roleResult.Succeeded is false)
            {
                return Result<string>.Failure(roleResult.Errors.Select(x => x.Description).ToArray());
            }
        }

        _userService.Refresh();
        return Result<string>.Success(applicationUser.Id);
    }

    public async Task<Result> UpdateUserAsync(ApplicationUserDto userDto, CancellationToken cancellation = default)
    {
        var user = await _userManager.FindByIdAsync(userDto.Id);
        if (user is null)
        {
            return Result.Failure(_localizer["User Not Found."]);
        }

        _mapper.Map(userDto, user);
        user.PhoneNumberConfirmed = string.IsNullOrWhiteSpace(user.PhoneNumber) == false;

        var identityResult = await _userManager.UpdateAsync(user);
        if (identityResult.Succeeded is false)
        {
            return identityResult.ToApplicationResult();
        }

        var roles = await _userManager.GetRolesAsync(user);
        if (roles.Count > 0)
        {
            var removeResult = await _userManager.RemoveFromRolesAsync(user, roles);
            if (removeResult.Succeeded is false)
            {
                return removeResult.ToApplicationResult();
            }
        }

        if (userDto.AssignedRoles.Length > 0)
        {
            var addResult = await _userManager.AddToRolesAsync(user, userDto.AssignedRoles);
            if (addResult.Succeeded is false)
            {
                return addResult.ToApplicationResult();
            }
        }

        _userService.Refresh();
        return Result.Success();
    }

    public async Task<Result> UpdateUserPermissionsAsync(string userId, IEnumerable<PermissionModel> permissions, CancellationToken cancellation = default)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return Result.Failure(_localizer["User Not Found."]);
        }

        var assignedClaims = await _userManager.GetClaimsAsync(user);

        foreach (var permission in permissions)
        {
            if (string.IsNullOrWhiteSpace(permission.ClaimType) || string.IsNullOrWhiteSpace(permission.ClaimValue))
            {
                return Result.Failure("Invalid claim configuration.");
            }

            var claim = assignedClaims.FirstOrDefault(x =>
                x.Type.Equals(permission.ClaimType, StringComparison.Ordinal) &&
                x.Value.Equals(permission.ClaimValue, StringComparison.Ordinal));

            if (permission.Assigned)
            {
                if (claim is null)
                {
                    var addResult = await _userManager.AddClaimAsync(user, new Claim(permission.ClaimType, permission.ClaimValue));
                    if (addResult.Succeeded is false)
                    {
                        return addResult.ToApplicationResult();
                    }

                    assignedClaims.Add(new Claim(permission.ClaimType, permission.ClaimValue));
                }
            }
            else if (claim is not null)
            {
                var removeResult = await _userManager.RemoveClaimAsync(user, claim);
                if (removeResult.Succeeded is false)
                {
                    return removeResult.ToApplicationResult();
                }

                assignedClaims.Remove(claim);
            }
        }

        _userService.Refresh();
        return Result.Success();
    }

    public async Task<Result> ChangePasswordAsync(string userId, string currentPassword, string newPassword, CancellationToken cancellation = default)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return Result.Failure(_localizer["User Not Found."]);
        }

        var result = await _userManager.ChangePasswordAsync(user, currentPassword, newPassword);
        _userService.Refresh();
        return result.ToApplicationResult();
    }

    public async Task<Result> UnlockUserAsync(string userId, CancellationToken cancellation = default)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return Result.Failure(_localizer["User Not Found."]);
        }

        user.LockoutEnd = null;
        var result = await _userManager.UpdateAsync(user);
        _userService.Refresh();
        return result.ToApplicationResult();
    }

    public async Task<Result> SetUserStatusAsync(
        string userId,
        UserStatus status,
        DateTimeOffset? lockoutEnd,
        bool confirmEmail,
        CancellationToken cancellation = default)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return Result.Failure(_localizer["User Not Found."]);
        }

        user.Status = status;
        user.LockoutEnd = lockoutEnd;

        if (confirmEmail)
        {
            user.EmailConfirmed = true;
        }

        var result = await _userManager.UpdateAsync(user);
        _userService.Refresh();
        return result.ToApplicationResult();
    }

    public async Task<Result> ResetPasswordAsync(string userId, string password, CancellationToken cancellation = default)
    {
        var user = await _userManager.FindByIdAsync(userId);
        if (user is null)
        {
            return Result.Failure(_localizer["User Not Found."]);
        }

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var identityResult = await _userManager.ResetPasswordAsync(user, token, password);
        if (identityResult.Succeeded is false)
        {
            return identityResult.ToApplicationResult();
        }

        if (user.EmailConfirmed is false)
        {
            user.EmailConfirmed = true;
        }

        user.RequiresPasswordReset = true;
        var updateResult = await _userManager.UpdateAsync(user);
        _userService.Refresh();
        return updateResult.ToApplicationResult();
    }

    public void RemoveApplicationUserCache(string userName) => _fusionCache.Remove(GetApplicationUserCacheKey(userName));

    private string GetApplicationUserCacheKey(string userName) => $"GetApplicationUserDto:{userName}";
}