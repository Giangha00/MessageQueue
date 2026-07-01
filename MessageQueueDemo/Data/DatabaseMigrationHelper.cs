using System.Data;
using Microsoft.EntityFrameworkCore;

namespace RabbitMqDemo.Data;

public static class DatabaseMigrationHelper
{
    private const string InitialMigrationId = "20260701124258_InitialCreate";
    private const string ProductVersion = "9.0.17";

    public static async Task MigrateAsync(AppDbContext db, CancellationToken cancellationToken = default)
    {
        await BaselineLegacySchemaAsync(db, cancellationToken);
        await EnsureArticlesColumnsAsync(db, cancellationToken);
        await DropLegacyColumnsAsync(db, cancellationToken);
        await db.Database.MigrateAsync(cancellationToken);
    }

    private static async Task BaselineLegacySchemaAsync(AppDbContext db, CancellationToken cancellationToken)
    {
        if (!await TableExistsAsync(db, "Articles", cancellationToken))
            return;

        var applied = await db.Database.GetAppliedMigrationsAsync(cancellationToken);
        if (applied.Contains(InitialMigrationId))
            return;

        if (!await TableExistsAsync(db, "__EFMigrationsHistory", cancellationToken))
        {
            await db.Database.ExecuteSqlRawAsync(
                """
                CREATE TABLE IF NOT EXISTS `__EFMigrationsHistory` (
                    `MigrationId` varchar(150) CHARACTER SET utf8mb4 NOT NULL,
                    `ProductVersion` varchar(32) CHARACTER SET utf8mb4 NOT NULL,
                    CONSTRAINT `PK___EFMigrationsHistory` PRIMARY KEY (`MigrationId`)
                ) CHARACTER SET=utf8mb4
                """,
                cancellationToken);
        }

        await db.Database.ExecuteSqlRawAsync(
            """
            INSERT INTO `__EFMigrationsHistory` (`MigrationId`, `ProductVersion`)
            VALUES ({0}, {1})
            """,
            [InitialMigrationId, ProductVersion],
            cancellationToken);

        if (!await IndexExistsAsync(db, "Articles", "IX_Articles_Url", cancellationToken))
        {
            await db.Database.ExecuteSqlRawAsync(
                "CREATE UNIQUE INDEX `IX_Articles_Url` ON `Articles` (`Url`)",
                cancellationToken);
        }
    }

    private static async Task EnsureArticlesColumnsAsync(AppDbContext db, CancellationToken cancellationToken)
    {
        if (!await TableExistsAsync(db, "Articles", cancellationToken))
            return;

        var columns = new (string Name, string Sql)[]
        {
            ("Title", "ALTER TABLE `Articles` ADD COLUMN `Title` varchar(500) CHARACTER SET utf8mb4 NOT NULL DEFAULT ''"),
            ("Description", "ALTER TABLE `Articles` ADD COLUMN `Description` varchar(1000) CHARACTER SET utf8mb4 NOT NULL DEFAULT ''"),
            ("Content", "ALTER TABLE `Articles` ADD COLUMN `Content` longtext CHARACTER SET utf8mb4 NOT NULL"),
            ("Url", "ALTER TABLE `Articles` ADD COLUMN `Url` varchar(500) CHARACTER SET utf8mb4 NOT NULL DEFAULT ''"),
            ("CrawledAt", "ALTER TABLE `Articles` ADD COLUMN `CrawledAt` datetime(6) NOT NULL DEFAULT CURRENT_TIMESTAMP(6)")
        };

        foreach (var (name, sql) in columns)
        {
            if (!await ColumnExistsAsync(db, "Articles", name, cancellationToken))
                await db.Database.ExecuteSqlRawAsync(sql, cancellationToken);
        }
    }

    private static async Task DropLegacyColumnsAsync(AppDbContext db, CancellationToken cancellationToken)
    {
        if (!await TableExistsAsync(db, "Articles", cancellationToken))
            return;

        string[] legacyColumns =
        [
            "ImageUrl",
            "ListTitle",
            "ListContent",
            "ListImageUrl",
            "CategoryName",
            "CreatedAt",
            "OrderId"
        ];

        foreach (var column in legacyColumns)
        {
            if (await ColumnExistsAsync(db, "Articles", column, cancellationToken))
            {
                await db.Database.ExecuteSqlRawAsync(
                    $"ALTER TABLE `Articles` DROP COLUMN `{column}`",
                    cancellationToken);
            }
        }
    }

    private static async Task<bool> ColumnExistsAsync(
        DbContext db,
        string tableName,
        string columnName,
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
        tableParam.Value = tableName;

        var columnParam = command.CreateParameter();
        columnParam.ParameterName = "@column";
        columnParam.Value = columnName;

        command.Parameters.Add(tableParam);
        command.Parameters.Add(columnParam);

        var result = await command.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt32(result) > 0;
    }

    private static async Task<bool> TableExistsAsync(
        DbContext db,
        string tableName,
        CancellationToken cancellationToken)
    {
        var connection = db.Database.GetDbConnection();
        if (connection.State != ConnectionState.Open)
            await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT COUNT(*)
            FROM information_schema.TABLES
            WHERE TABLE_SCHEMA = DATABASE()
              AND TABLE_NAME = @table
            """;

        var parameter = command.CreateParameter();
        parameter.ParameterName = "@table";
        parameter.Value = tableName;
        command.Parameters.Add(parameter);

        var result = await command.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt32(result) > 0;
    }

    private static async Task<bool> IndexExistsAsync(
        DbContext db,
        string tableName,
        string indexName,
        CancellationToken cancellationToken)
    {
        var connection = db.Database.GetDbConnection();
        if (connection.State != ConnectionState.Open)
            await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT COUNT(*)
            FROM information_schema.STATISTICS
            WHERE TABLE_SCHEMA = DATABASE()
              AND TABLE_NAME = @table
              AND INDEX_NAME = @index
            """;

        var tableParam = command.CreateParameter();
        tableParam.ParameterName = "@table";
        tableParam.Value = tableName;

        var indexParam = command.CreateParameter();
        indexParam.ParameterName = "@index";
        indexParam.Value = indexName;

        command.Parameters.Add(tableParam);
        command.Parameters.Add(indexParam);

        var result = await command.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt32(result) > 0;
    }
}
