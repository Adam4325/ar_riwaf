using Microsoft.AspNetCore.Authorization;

namespace AlRiwaf.Web.Authorization;

public class CanEditRequirement : IAuthorizationRequirement;

public class CanEditHandler : AuthorizationHandler<CanEditRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        CanEditRequirement reason)
    {
        var level = context.User.FindFirst("level_akses")?.Value;
        if (string.Equals(level, "Edit", StringComparison.OrdinalIgnoreCase))
            context.Succeed(reason);

        return Task.CompletedTask;
    }
}
