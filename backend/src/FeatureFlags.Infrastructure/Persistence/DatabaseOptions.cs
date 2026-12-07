namespace FeatureFlags.Infrastructure.Persistence;

public sealed class DatabaseOptions
{
    public const string SectionName = "Database";

    public string ConnectionString { get; set; } = "Data Source=featureflags.db";

    /// <summary>Insert the demo user and sample flags when the database is empty.</summary>
    public bool SeedDemoData { get; set; } = true;
}
