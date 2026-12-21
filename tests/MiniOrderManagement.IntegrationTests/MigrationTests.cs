using Microsoft.EntityFrameworkCore;
using MiniOrderManagement.Infrastructure;
using Testcontainers.PostgreSql;

namespace MiniOrderManagement.IntegrationTests.Active;

public sealed class MigrationTests
{
    [Fact]
    public async Task InitialMigration_AppliesToEmptyPostgres()
    {
        await using var database = new PostgreSqlBuilder().WithImage("postgres:17-alpine").Build();
        await database.StartAsync();
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(database.GetConnectionString())
            .Options;
        await using var db = new AppDbContext(options);
        await db.Database.MigrateAsync();
        Assert.True(await db.Database.CanConnectAsync());
    }
}
