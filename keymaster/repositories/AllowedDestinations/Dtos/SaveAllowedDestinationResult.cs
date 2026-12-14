namespace keymaster.Repositories.AllowedDestinations.Dtos;

public enum SaveAllowedDestinationResult
{
    Success,
    NotFound,

    /// <summary>En anden destination har allerede samme vært, port og formål.</summary>
    Duplicate
}
