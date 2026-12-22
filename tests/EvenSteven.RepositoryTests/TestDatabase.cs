using Dapper;
using EvenSteven.Infrastructure.Storage.Migrations;
using EvenSteven.Infrastructure.Storage.TypeHandlers;
using FluentMigrator.Runner;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.DependencyInjection;

namespace EvenSteven.RepositoryTests
{
    public class TestDatabase(string dbPath, string connectionString) : IAsyncDisposable
    {
        public string DbPath { get; } = dbPath;
        public string ConnectionString { get; } = connectionString;

        public static TestDatabase Create()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string projectRoot = Path.GetFullPath(Path.Combine(baseDir, "../../../"));
            string folderPath = Path.Combine(projectRoot, "Test Databases");

            Directory.CreateDirectory(folderPath);

            string databaseFileName = $"test_{Guid.NewGuid():N}.sqlite";
            string fullDatabasePath = Path.Combine(folderPath, databaseFileName);

            var testConnectionString = new SqliteConnectionStringBuilder
            {
                DataSource = fullDatabasePath,
                ForeignKeys = true
            }.ConnectionString;

            RunMigration(testConnectionString);

            return new TestDatabase(fullDatabasePath, testConnectionString);
        }

        public async Task ResetAsync()
        {
            await using var connection = new SqliteConnection(ConnectionString);
            await connection.OpenAsync();

            await connection.ExecuteAsync("PRAGMA foreign_keys = OFF;");

            var tables = (await connection.QueryAsync<string>(
                "SELECT name FROM sqlite_master WHERE type = 'table' AND name NOT IN ('sqlite_sequence', 'VersionInfo');")).ToList();

            foreach (var table in tables)
            {
                await connection.ExecuteAsync($"DELETE FROM {table};");
            }

            await connection.ExecuteAsync("PRAGMA foreign_keys = ON;");
        }

        public ValueTask DisposeAsync()
        {
            SqliteConnection.ClearAllPools();

            if (File.Exists(DbPath))
            {
                try
                {
                    File.Delete(DbPath);
                }
                catch
                {
                    // ignored
                }
            }

            GC.SuppressFinalize(this);
            return ValueTask.CompletedTask;
        }

        private static void RunMigration(string connectionString)
        {
            var serviceProvider = CreateServices(connectionString);

            using var scope = serviceProvider.CreateScope();
            var runner = scope.ServiceProvider.GetRequiredService<IMigrationRunner>();
            runner.MigrateUp();
        }

        private static ServiceProvider CreateServices(string connectionString)
        {
            return new ServiceCollection()
                .RegisterSqliteTypeHandlers()
                .AddFluentMigratorCore()
                .ConfigureRunner(rb => rb
                    .AddSQLite()
                    .WithGlobalConnectionString(connectionString)
                    .ScanIn(typeof(MigrationAssemblyMarker).Assembly).For.Migrations())
                .BuildServiceProvider(false);
        }
    }
}
