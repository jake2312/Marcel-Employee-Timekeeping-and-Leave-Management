using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Marcel.Application.Common;
using Marcel.Application.DTOs.Auth;
using Marcel.Application.Interfaces;
using Marcel.Infrastructure.Identity;
using Marcel.Infrastructure.Options;
using Marcel.Infrastructure.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace Marcel.Infrastructure.Services;

public class AuthService : IAuthService
{
    private readonly UserManager<AppUser> _userManager;
    private readonly MarcelDbContext _dbContext;
    private readonly IJwtTokenService _jwtTokenService;
    private readonly JwtOptions _jwtOptions;

    public AuthService(
        UserManager<AppUser> userManager,
        MarcelDbContext dbContext,
        IJwtTokenService jwtTokenService,
        IOptions<JwtOptions> jwtOptions)
    {
        _userManager = userManager;
        _dbContext = dbContext;
        _jwtTokenService = jwtTokenService;
        _jwtOptions = jwtOptions.Value;
    }

    public async Task<LoginResponseDto> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.FindByEmailAsync(request.Email);
        if (user is null)
        {
            throw new AppException("Invalid email or password.", 401);
        }

        var passwordValid = await _userManager.CheckPasswordAsync(user, request.Password);
        if (!passwordValid)
        {
            throw new AppException("Invalid email or password.", 401);
        }

        var profile = await BuildProfileAsync(user, cancellationToken);
        var (token, expiresAtUtc) = await _jwtTokenService.GenerateTokenAsync(
            user.Id,
            user.Email ?? string.Empty,
            profile.Roles,
            profile.EmployeeId,
            cancellationToken);

        return new LoginResponseDto
        {
            AccessToken = token,
            ExpiresAtUtc = expiresAtUtc,
            Profile = profile
        };
    }

    public async Task<UserProfileDto> GetProfileAsync(Guid userId, CancellationToken cancellationToken = default)
    {
        var user = await _userManager.Users.FirstOrDefaultAsync(x => x.Id == userId, cancellationToken)
            ?? throw new AppException("User not found.", 404);

        return await BuildProfileAsync(user, cancellationToken);
    }

    public async Task<LoginResponseDto> RefreshAsync(string accessToken, CancellationToken cancellationToken = default)
    {
        var principal = ValidateToken(accessToken);
        var userId = principal.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new AppException("Invalid token.", 401);

        if (!Guid.TryParse(userId, out var parsedUserId))
        {
            throw new AppException("Invalid token subject.", 401);
        }

        var user = await _userManager.Users.FirstOrDefaultAsync(x => x.Id == parsedUserId, cancellationToken)
            ?? throw new AppException("User no longer exists.", 401);

        var profile = await BuildProfileAsync(user, cancellationToken);

        var (token, expiresAtUtc) = await _jwtTokenService.GenerateTokenAsync(
            user.Id,
            user.Email ?? string.Empty,
            profile.Roles,
            profile.EmployeeId,
            cancellationToken);

        return new LoginResponseDto
        {
            AccessToken = token,
            ExpiresAtUtc = expiresAtUtc,
            Profile = profile
        };
    }

    private async Task<UserProfileDto> BuildProfileAsync(AppUser user, CancellationToken cancellationToken)
    {
        var roles = await _userManager.GetRolesAsync(user);
        var employee = await _dbContext.Employees
            .Include(x => x.Department)
            .FirstOrDefaultAsync(x => x.UserId == user.Id, cancellationToken);

        return new UserProfileDto
        {
            UserId = user.Id,
            EmployeeId = employee?.Id,
            EmployeeCode = employee?.EmployeeCode ?? string.Empty,
            Name = employee?.FullName ?? user.UserName ?? user.Email ?? string.Empty,
            Email = user.Email ?? string.Empty,
            Department = employee?.Department?.Name ?? string.Empty,
            SupervisorId = employee?.SupervisorId,
            EmploymentStatus = employee?.EmploymentStatus ?? Domain.Enums.EmploymentStatus.Active,
            Roles = roles.ToArray()
        };
    }

    private ClaimsPrincipal ValidateToken(string accessToken)
    {
        var tokenHandler = new JwtSecurityTokenHandler();
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwtOptions.Key));

        try
        {
            return tokenHandler.ValidateToken(accessToken, new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = _jwtOptions.Issuer,
                ValidateAudience = true,
                ValidAudience = _jwtOptions.Audience,
                ValidateIssuerSigningKey = true,
                IssuerSigningKey = key,
                ValidateLifetime = false,
                ClockSkew = TimeSpan.Zero
            }, out _);
        }
        catch
        {
            throw new AppException("Invalid token.", 401);
        }
    }
}
