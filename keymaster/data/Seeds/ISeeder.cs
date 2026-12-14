namespace keymaster.Data.Seeds;

public interface ISeeder
{
    Task SeedAsync(KeyMasterDbContext context, CancellationToken cancellationToken = default);
}
