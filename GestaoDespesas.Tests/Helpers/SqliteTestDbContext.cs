using GestaoDespesas.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace GestaoDespesas.Tests.Helpers;

/// <summary>
/// Test-only DbContext. SQLite cannot SUM or ORDER BY decimal columns, so here every
/// decimal is stored as double. Production (SQL Server) keeps decimal(18,2) untouched.
/// </summary>
public class SqliteTestDbContext : ApplicationDbContext
{
    public SqliteTestDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        base.ConfigureConventions(configurationBuilder);
        configurationBuilder.Properties<decimal>().HaveConversion<double>();
    }
}