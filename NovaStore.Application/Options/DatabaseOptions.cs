namespace NovaStore.Application.Options;

public class DatabaseOptions
{
    public const string SectionName = "Database";
    public string Provider { get; set; } = "SqlServer";
    public bool AutoMigrateAndSeed { get; set; } = true;
}
