using Microsoft.AspNetCore.Authorization;

namespace keymaster.Infrastructure.Authentication;

/// <summary>Afgør <see cref="ServiceAccessRequirement"/> for en <see cref="ServiceResource"/> ud fra <see cref="ServiceAccess"/>.</summary>
public class ServiceAccessHandler(ServiceAccess serviceAccess) : AuthorizationHandler<ServiceAccessRequirement, ServiceResource>
{
    protected override async Task HandleRequirementAsync(
        AuthorizationHandlerContext context, ServiceAccessRequirement requirement, ServiceResource resource)
    {
        var access = await serviceAccess.GetAsync(context.User);
        if (access.Allows(resource.Id, resource.Environment))
        {
            context.Succeed(requirement);
        }
    }
}
