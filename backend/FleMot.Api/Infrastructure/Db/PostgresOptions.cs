using System.ComponentModel.DataAnnotations;

namespace FleMot.Api.Infrastructure.Db;


public sealed class PostgresOptions
{
    public const string SectionName = "Postgres";
    
    [Required]
    public string ConnectionString { get; init; } = string.Empty;

    public bool MigrateOnStartUp { get; init; } = true;
}