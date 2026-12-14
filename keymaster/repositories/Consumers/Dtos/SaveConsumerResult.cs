namespace keymaster.Repositories.Consumers.Dtos;

public enum SaveConsumerResult
{
    Success,
    NotFound,

    /// <summary>En anden forbruger har samme navn (uden forskel på store og små bogstaver).</summary>
    DuplicateName
}
