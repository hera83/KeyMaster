namespace keymaster.Data.Models;

/// <summary>En gendannelseskode til totrinsbekræftelse. Kun hashet gemmes, og koden kan bruges én gang.</summary>
public class UserRecoveryCode : EntityBase
{
    public Guid UserId { get; set; }
    public string CodeHash { get; set; } = string.Empty;
    public DateTime? UsedAt { get; set; }
}
