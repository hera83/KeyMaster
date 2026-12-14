using keymaster.Data.Models;

namespace keymaster.Infrastructure.Authentication;

/// <summary>Den service, en bruger vil se eller ændre. Bruges med policyen ServiceAccess (resource-based authorization).</summary>
public sealed record ServiceResource(Guid Id, ServiceEnvironment Environment);
