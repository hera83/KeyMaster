namespace keymaster.ViewModels.Consumers;

public class ConsumerListItemViewModel
{
    public Guid Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string TypeText { get; set; } = string.Empty;
    public string? OwnerName { get; set; }
    public string? PrimaryEmail { get; set; }
    public int ServiceCount { get; set; }
    public int KeyCount { get; set; }
}
