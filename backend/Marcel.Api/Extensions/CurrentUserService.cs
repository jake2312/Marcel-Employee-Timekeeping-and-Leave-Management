using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Marcel.Application.Common;
using Marcel.Application.Interfaces;

namespace Marcel.Api.Extensions;

public class CurrentUserService : ICurrentUserService
{
    private readonly IHttpContextAccessor _httpContextAccessor;

    public CurrentUserService(IHttpContextAccessor httpContextAccessor)
    {
        _httpContextAccessor = httpContextAccessor;
    }

    public CurrentUserContext GetCurrentUser()
    {
        var user = _httpContextAccessor.HttpContext?.User;
        if (user?.Identity?.IsAuthenticated != true)
        {
            return new CurrentUserContext();
        }

        Guid.TryParse(
            user.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? user.FindFirstValue(ClaimTypes.NameIdentifier),
            out var userId);

        Guid.TryParse(user.FindFirstValue("employeeId"), out var employeeId);

        return new CurrentUserContext
        {
            UserId = userId,
            EmployeeId = employeeId == Guid.Empty ? null : employeeId,
            Email = user.FindFirstValue(JwtRegisteredClaimNames.Email) ?? user.FindFirstValue(ClaimTypes.Email) ?? string.Empty,
            Roles = user.FindAll(ClaimTypes.Role).Select(x => x.Value).Distinct(StringComparer.OrdinalIgnoreCase).ToArray()
        };
    }
}
