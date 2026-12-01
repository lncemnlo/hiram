using Hiram.Api.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Hiram.Api.Tests;

/// <summary>
/// Runs the real API against a fresh SQL Server database, created from the real migrations
/// and dropped afterwards. The server comes from HIRAM_TEST_SQL (CI) or the local SQL Express.
/// </summary>
public sealed class HiramApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private const string LocalServer =
        "Server=localhost\\SQLEXPRESS;Trusted_Connection=True;TrustServerCertificate=True";

    private readonly string _connectionString;

    public HiramApiFactory()
    {
        var server = Environment.GetEnvironmentVariable("HIRAM_TEST_SQL") ?? LocalServer;
        _connectionString = new SqlConnectionStringBuilder(server)
        {
            InitialCatalog = $"hiram_test_{Guid.NewGuid():N}",
        }.ConnectionString;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting("ConnectionStrings:Hiram", _connectionString);
    }

    public HiramDbContext CreateDbContext() =>
        Services.CreateScope().ServiceProvider.GetRequiredService<HiramDbContext>();

    async Task IAsyncLifetime.InitializeAsync()
    {
        await using var db = CreateDbContext();
        await db.Database.MigrateAsync();
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await using (var db = CreateDbContext())
        {
            await db.Database.EnsureDeletedAsync();
        }
        await base.DisposeAsync();
    }
}
