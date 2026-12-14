namespace keymaster.ViewModels.Services;

public class EditServicesViewModel : ServiceFormViewModel
{
    public Guid Id { get; set; }

    /// <summary>Servicens concurrency-stempel, da formularen blev hentet.</summary>
    public Guid ConcurrencyStamp { get; set; }
}
