namespace keymaster.Services.KeyController;

/// <summary>
/// En version af KeyController-kontrakten og det, den understøtter. Hver service gemmer sin version (Services.ContractVersion),
/// så en ny version kan tilføjes uden at ændre de eksisterende services.
/// </summary>
public sealed class KeyControllerContract(string version, string displayName, IReadOnlySet<KeyControllerCapability> capabilities)
{
    /// <summary>Templatens KeysController: GetAll, GetById, Create, Update, Delete og Rollover med Master Key i x-api-key.</summary>
    public const string StandardV1Version = "standard-v1";

    public static KeyControllerContract StandardV1 { get; } = new(StandardV1Version, "Standard v1", new HashSet<KeyControllerCapability>
    {
        KeyControllerCapability.ListKeys,
        KeyControllerCapability.GetKey,
        KeyControllerCapability.CreateKey,
        KeyControllerCapability.UpdateKey,
        KeyControllerCapability.DeleteKey,
        KeyControllerCapability.RolloverKey
    });

    public static IReadOnlyList<KeyControllerContract> All { get; } = [StandardV1];

    public string Version { get; } = version;

    public string DisplayName { get; } = displayName;

    public IReadOnlySet<KeyControllerCapability> Capabilities { get; } = capabilities;

    public bool Supports(KeyControllerCapability capability) => Capabilities.Contains(capability);

    /// <summary>Kontrakten med versionen, eller null, hvis KeyMaster ikke kender den.</summary>
    public static KeyControllerContract? Find(string? version) =>
        All.FirstOrDefault(x => string.Equals(x.Version, version, StringComparison.OrdinalIgnoreCase));
}
