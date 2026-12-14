namespace keymaster.Managers.Alarms.Dtos;

/// <summary>Udfaldet af en ændring. Ved Invalid står feltet (navnet på Dto'ens property) og en dansk besked.</summary>
public class AlarmActionResultDto
{
    public AlarmActionResult Result { get; set; }
    public string? Field { get; set; }
    public string? Message { get; set; }
    public Guid? Id { get; set; }

    public static AlarmActionResultDto Of(AlarmActionResult result, Guid? id = null) => new() { Result = result, Id = id };

    public static AlarmActionResultDto Invalid(string field, string message) =>
        new() { Result = AlarmActionResult.Invalid, Field = field, Message = message };
}
