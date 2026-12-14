namespace keymaster.Data.Seeds;

public static class DataSeeder
{
    private static readonly ISeeder[] Seeders = [];

    public static async Task SeedAsync(KeyMasterDbContext context, CancellationToken cancellationToken = default)
    {
        foreach (var seeder in Seeders)
        {
            await seeder.SeedAsync(context, cancellationToken);
        }
    }
}
