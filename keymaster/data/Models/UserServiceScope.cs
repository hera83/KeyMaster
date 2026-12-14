namespace keymaster.Data.Models;

/// <summary>
/// Adgang for en bruger til et helt miljø (alle services i miljøet, også nye) eller til én service. Præcis én af de to er sat.
/// Administratorer har altid adgang til alle services og har ingen rækker.
/// </summary>
public class UserServiceScope : EntityBase
{
    public Guid UserId { get; set; }
    public User? User { get; set; }
    public ServiceEnvironment? Environment { get; set; }
    public Guid? ServiceId { get; set; }
    public Service? Service { get; set; }
}
