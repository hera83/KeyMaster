namespace keymaster.Services.KeyController;

/// <summary>Resultat med en værdi, der kun er sat ved succes.</summary>
public class KeyControllerResult<T> : KeyControllerResult
{
    public T? Value { get; init; }

    public static KeyControllerResult<T> Succeeded(T value, int statusCode, TimeSpan duration) =>
        new() { Outcome = KeyControllerOutcome.Success, Value = value, StatusCode = statusCode, Duration = duration };

    public static KeyControllerResult<T> From(KeyControllerResult failure) => new()
    {
        Outcome = failure.Outcome,
        Message = failure.Message,
        StatusCode = failure.StatusCode,
        Duration = failure.Duration
    };
}
