using System.Security.Claims;
using Microsoft.IdentityModel.JsonWebTokens;
using NossoSabor.Application.Abstractions;
using NossoSabor.Domain.Users;

namespace NossoSabor.Api.Web;

internal sealed class CurrentUser(IHttpContextAccessor httpContextAccessor) : ICurrentUser
{
    public UserId? Id =>
        httpContextAccessor.HttpContext?.User.FindFirstValue(JwtRegisteredClaimNames.Sub) is { } sub
        && Guid.TryParse(sub, out var id)
            ? new UserId(id)
            : null;
}
