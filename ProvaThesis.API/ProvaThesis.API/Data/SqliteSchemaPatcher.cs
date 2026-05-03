using Microsoft.EntityFrameworkCore;

namespace ProvaThesis.API.Data;

/// <summary>
/// SQLite databases created before new columns were added are not upgraded by <see cref="DatabaseFacade.EnsureCreatedAsync"/>.
/// This patches <see cref="Models.Entities.CodeSnippet"/> columns in place when missing.
/// </summary>
public static class SqliteSchemaPatcher
{
    public static async Task EnsureCodeSnippetColumnsAsync(ApplicationDbContext db, CancellationToken cancellationToken = default)
    {
        await db.Database.OpenConnectionAsync(cancellationToken);
        try
        {
            var connection = db.Database.GetDbConnection();

            await using (var existsCmd = connection.CreateCommand())
            {
                existsCmd.CommandText =
                    "SELECT 1 FROM sqlite_master WHERE type='table' AND name='CodeSnippets' LIMIT 1;";
                var exists = await existsCmd.ExecuteScalarAsync(cancellationToken) is not null;
                if (!exists)
                {
                    return;
                }
            }

            var columns = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            await using (var pragmaCmd = connection.CreateCommand())
            {
                pragmaCmd.CommandText = "PRAGMA table_info('CodeSnippets');";
                await using var reader = await pragmaCmd.ExecuteReaderAsync(cancellationToken);
                while (await reader.ReadAsync(cancellationToken))
                {
                    columns.Add(reader.GetString(1));
                }
            }

            if (!columns.Contains("SnippetClassName"))
            {
                await db.Database.ExecuteSqlRawAsync(
                    "ALTER TABLE CodeSnippets ADD COLUMN SnippetClassName TEXT NULL;",
                    cancellationToken);
            }

            if (!columns.Contains("SnippetModuleName"))
            {
                await db.Database.ExecuteSqlRawAsync(
                    "ALTER TABLE CodeSnippets ADD COLUMN SnippetModuleName TEXT NULL;",
                    cancellationToken);
            }
        }
        finally
        {
            await db.Database.CloseConnectionAsync();
        }
    }
}
