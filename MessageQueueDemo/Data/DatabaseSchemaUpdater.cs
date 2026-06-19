using System.Data;
using Microsoft.EntityFrameworkCore;

namespace RabbitMqDemo.Data;

public static class DatabaseSchemaUpdater
{
    public static async Task EnsureArticlesSchemaAsync(AppDbContext db, CancellationToken cancellationToken = default)
    {
        await db.Database.EnsureCreatedAsync(cancellationToken);

        var columnsToAdd = new (string Name, string Definition)[]
        {
            ("ListTitle", "LONGTEXT NOT NULL"),
            ("ListContent", "LONGTEXT NOT NULL"),
            ("ListImageUrl", "LONGTEXT NOT NULL"),
            ("CategoryName", "VARCHAR(255) NOT NULL DEFAULT ''")
        };

        foreach (var (name, definition) in columnsToAdd)
        {
            if (!await ColumnExistsAsync(db, "Articles", name, cancellationToken))
            {
                await db.Database.ExecuteSqlRawAsync(
                    $"ALTER TABLE `Articles` ADD COLUMN `{name}` {definition}",
                    cancellationToken);
            }
        }

        if (await ColumnExistsAsync(db, "Articles", "OrderId", cancellationToken))
        {
            await db.Database.ExecuteSqlRawAsync(
                "ALTER TABLE `Articles` DROP COLUMN `OrderId`",
                cancellationToken);
        }
    }

    private static async Task<bool> ColumnExistsAsync(
        AppDbContext db,
        string table,
        string column,
        CancellationToken cancellationToken)
    {
        var connection = db.Database.GetDbConnection();
        if (connection.State != ConnectionState.Open)
            await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT COUNT(*)
            FROM information_schema.COLUMNS
            WHERE TABLE_SCHEMA = DATABASE()
              AND TABLE_NAME = @table
              AND COLUMN_NAME = @column
            """;

        var tableParam = command.CreateParameter();
        tableParam.ParameterName = "@table";
        tableParam.Value = table;

        var columnParam = command.CreateParameter();
        columnParam.ParameterName = "@column";
        columnParam.Value = column;

        command.Parameters.Add(tableParam);
        command.Parameters.Add(columnParam);

        var result = await command.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt32(result) > 0;
    }
}
