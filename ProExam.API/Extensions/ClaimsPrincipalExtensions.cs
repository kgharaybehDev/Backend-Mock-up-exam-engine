using System.Security.Claims;
using ProExam.API.Exceptions;

namespace ProExam.API.Extensions;

public static class ClaimsPrincipalExtensions
{
    public static Guid GetUserId(this ClaimsPrincipal principal)
    {
        var claim = principal.FindFirst(ClaimTypes.NameIdentifier);
        if (claim is null || !Guid.TryParse(claim.Value, out var id))
            throw new ApiException(401, "Authentication required.");

        return id;
    }
}
