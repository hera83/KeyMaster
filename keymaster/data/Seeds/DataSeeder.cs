namespace keymaster.Data.Seeds;

public static class DataSeeder
{
    private static readonly ISeeder[] Seeders = [new AlarmRuleSeeder(), new EmailTemplateSeeder()];

    public static async Task SeedAsync(KeyMasterDbContext context, CancellationToken cancellationToken = default)
    {
        foreach (var seeder in Seeders)
        {
            await seeder.SeedAsync(context, cancellationToken);
        }
    }
}
