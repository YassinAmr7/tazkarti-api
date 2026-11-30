using System.Security.Claims;
using Tazkarti.API.Common.Exceptions;

namespace Tazkarti.API.Common;

public static class ClaimsPrincipalExtensions
{
    public static int GetUserId(this ClaimsPrincipal user)
    {
        var value = user.FindFirstValue(ClaimTypes.NameIdentifier);
        return int.TryParse(value, out var id)
            ? id
            : throw new UnauthorizedException("Invalid token.");
    }
}
