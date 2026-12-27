using GestaoDespesas.Api.Data;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace GestaoDespesas.Tests.Helpers;

/// <summary>
/// Creates an isolated, in-memory SQLite database for a single test.
/// Each test gets a fresh, empty database that is destroyed on Dispose.
/// </summary>
public sealed class TestDb : IDisposable
{
    // An in-memory SQLite database lives only while its connection is open,
    // so we keep the connection open for the whole lifetime of the test.
    private readonly SqliteConnection _connection;

    public ApplicationDbContext Context { get; }

    public TestDb()
    {
        _connection = new SqliteConnection("DataSource=:memory:");
        _connection.Open();

        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseSqlite(_connection)
            .Options;

        Context = new ApplicationDbContext(options);

        // Builds the schema from the EF model (tables, indexes, constraints).
        Context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        Context.Dispose();
        _connection.Dispose();
    }
}