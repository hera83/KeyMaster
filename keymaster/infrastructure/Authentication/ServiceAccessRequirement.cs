using Microsoft.AspNetCore.Authorization;

namespace keymaster.Infrastructure.Authentication;

/// <summary>Brugeren skal have adgang til servicen: Administrator, servicens miljø eller servicen selv (UserServiceScopes).</summary>
public sealed class ServiceAccessRequirement : IAuthorizationRequirement;
