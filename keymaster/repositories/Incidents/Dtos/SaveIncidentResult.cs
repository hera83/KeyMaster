namespace keymaster.Repositories.Incidents.Dtos;

public enum SaveIncidentResult
{
    Saved,

    /// <summary>Der findes allerede en aktiv hændelse med samme nøgle (eller samme nummer), fx fra en samtidig evaluering.</summary>
    Duplicate,

    NotFound
}
