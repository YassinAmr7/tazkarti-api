using System.Security.Claims;
using Tazkarti.API.Common.Exceptions;

namespace Tazkarti.API.Common;

public static class ClaimsPrincipalExtensions
{
    // lets controllers write User.GetUserId()
    public static int GetUserId(this ClaimsPrincipal user)
    {
        string? value = user.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(value, out int userId))
        {
            throw new UnauthorizedException("Invalid token.");
        }

        return userId;
    }
}
