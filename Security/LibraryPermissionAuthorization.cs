using HDT_v2.Models;
using Microsoft.AspNetCore.Authorization;

namespace HDT_v2.Security;

public sealed record LibraryPermissionRequirement(string Permission) : IAuthorizationRequirement;

public sealed class LibraryPermissionHandler : AuthorizationHandler<LibraryPermissionRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, LibraryPermissionRequirement requirement)
    {
        if (context.User.HasClaim("LibraryPermission", requirement.Permission))
            context.Succeed(requirement);
        return Task.CompletedTask;
    }
}
