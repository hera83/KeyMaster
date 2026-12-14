using keymaster.Data.Models;
using Microsoft.EntityFrameworkCore;

namespace keymaster.Data.Seeds;

/// <summary>
/// Den globale mailregel for nøgler med fast id. Den oprettes, hvis den mangler, og ændres aldrig bagefter, så
/// administratorens indstillinger bevares. Standarden følger POC'en: 30, 14, 7 og 1 dag før udløb og ved udløb.
/// </summary>
public class NotificationProfileSeeder : ISeeder
{
    public const string GlobalScopeKey = "global";

    public static readonly Guid GlobalId = new("0193b9b0-0000-7000-8000-000000000201");

    public async Task SeedAsync(KeyMasterDbContext context, CancellationToken cancellationToken = default)
    {
        if (await context.NotificationProfiles.AnyAsync(x => x.ScopeKey == GlobalScopeKey, cancellationToken))
        {
            return;
        }

        context.NotificationProfiles.Add(new NotificationProfile
        {
            Id = GlobalId,
            Scope = NotificationProfileScope.Global,
            ScopeKey = GlobalScopeKey,
            Enabled = true,
            ReminderDays = "30,14,7,1",
            NotifyOnExpiry = true,
            NotifyOnRenewal = true,
            NotifyOnRevocation = false,
            NotifyOwner = true,
            NotifySecondary = false,
            NotifyServiceOwner = true,
            NotifyOperations = false,
            EscalationDays = 7
        });
        await context.SaveChangesAsync(cancellationToken);
    }
}
