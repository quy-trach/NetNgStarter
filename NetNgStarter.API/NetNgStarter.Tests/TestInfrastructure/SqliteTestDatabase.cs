using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Metadata;
using NetNgStarter.Infrastructure.Data;

namespace NetNgStarter.Tests.TestInfrastructure;

/// <summary>
/// Provides an isolated in-memory SQLite relational database for fast, offline
/// tests that exercise real transactions, ExecuteUpdateAsync, unique indexes,
/// and EF Core SaveChangesInterceptors without requiring SQL Server.
/// </summary>
internal sealed class SqliteTestDatabase : IAsyncDisposable
{
    private readonly SqliteConnection _connection;

    public NetNgStarterDbContext DbContext { get; }

    private SqliteTestDatabase(SqliteConnection connection, NetNgStarterDbContext dbContext)
    {
        _connection = connection;
        DbContext = dbContext;
    }

    public static async Task<SqliteTestDatabase> CreateAsync(params IInterceptor[] interceptors)
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        await connection.OpenAsync();

        var optionsBuilder = new DbContextOptionsBuilder<NetNgStarterDbContext>()
            .UseSqlite(connection);

        if (interceptors.Length > 0)
        {
            optionsBuilder.AddInterceptors(interceptors);
        }

        var dbContext = new TestNetNgStarterDbContext(optionsBuilder.Options);
        await dbContext.Database.EnsureCreatedAsync();

        return new SqliteTestDatabase(connection, dbContext);
    }

    public async ValueTask DisposeAsync()
    {
        await DbContext.DisposeAsync();
        await _connection.DisposeAsync();
    }

    private sealed class TestNetNgStarterDbContext(DbContextOptions<NetNgStarterDbContext> options)
        : NetNgStarterDbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            foreach (var entity in modelBuilder.Model.GetEntityTypes())
            {
                foreach (var property in entity.GetProperties())
                {
                    if (string.Equals(
                            property.GetDefaultValueSql(),
                            "(sysutcdatetime())",
                            StringComparison.OrdinalIgnoreCase))
                    {
                        property.SetDefaultValueSql("CURRENT_TIMESTAMP");
                    }

                    if (property.ClrType == typeof(byte[]) && property.IsConcurrencyToken)
                    {
                        property.ValueGenerated = ValueGenerated.Never;
                        property.SetDefaultValueSql("X'01'");
                    }
                }
            }
        }
    }
}
