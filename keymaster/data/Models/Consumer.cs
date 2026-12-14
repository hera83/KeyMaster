namespace keymaster.Data.Models;

/// <summary>
/// Et system eller en person, der bruger nøgler på en eller flere services. Findes kun i KeyMaster: servicens KeyController
/// kender ikke forbrugerne. Navnet er unikt uden forskel på store og små bogstaver.
/// </summary>
public class Consumer : EntityBase
{
    public string Name { get; set; } = string.Empty;
    public ConsumerType Type { get; set; } = ConsumerType.Application;

    /// <summary>Den ansvarlige (person eller team).</summary>
    public string? OwnerName { get; set; }

    public string? PrimaryEmail { get; set; }
    public string? SecondaryEmail { get; set; }
    public string? Purpose { get; set; }
    public string? Notes { get; set; }
}
