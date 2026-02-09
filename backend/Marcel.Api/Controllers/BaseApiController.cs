using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using Marcel.Application.Common;
using Microsoft.AspNetCore.Mvc;

namespace Marcel.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public abstract class BaseApiController : ControllerBase
{
    protected Guid GetCurrentUserId()
    {
        var claim = User.FindFirstValue(JwtRegisteredClaimNames.Sub) ?? User.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!Guid.TryParse(claim, out var userId))
        {
            throw new AppException("User context not found.", 401);
        }

        return userId;
    }
}
