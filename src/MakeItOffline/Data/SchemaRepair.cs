using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using MakeItOffline.Avalonia.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace MakeItOffline.Avalonia.Data;

/// <summary>
/// Adds the tables and columns that the model has but the database lacks. Nothing is ever changed or removed.
/// </summary>
public sealed class SchemaRepair
{
    private readonly MakeItOfflineDbContext _context;
    private readonly ILoggerService _logger;

    public SchemaRepair(MakeItOfflineDbContext context)
    {
        _context = context;
        _logger = LoggerService.ForContext<SchemaRepair>();
    }

    public async Task AddMissingPartsAsync()
    {
        await _context.Database.OpenConnectionAsync().ConfigureAwait(false);
        try
        {
            var connection = (SqliteConnection)_context.Database.GetDbConnection();
            foreach (var part in await FindMissingTablesAsync(_context, connection).ConfigureAwait(false))
            {
                await ExecuteAsync(connection, part.Sql).ConfigureAwait(false);
                _logger.LogInformation("Added to the database: {Part}", part.Description);
            }

            // Read after the tables are added, so a new table's columns are not added a second time
            foreach (var entity in _context.Model.GetEntityTypes())
            {
                foreach (var part in await FindMissingColumnsAsync(entity, connection).ConfigureAwait(false))
                {
                    await ExecuteAsync(connection, part.Sql).ConfigureAwait(false);
                    _logger.LogInformation("Added to the database: {Part}", part.Description);
                }
            }
        }
        finally
        {
            await _context.Database.CloseConnectionAsync().ConfigureAwait(false);
        }
    }

    /// <summary>
    /// What <see cref="AddMissingPartsAsync"/> would add to the database behind <paramref name="connection"/>, without
    /// changing it. <paramref name="model"/> only supplies the model, e.g. <see cref="MakeItOfflineDbContext.CreateModelOnly"/>.
    /// </summary>
    public static async Task<IReadOnlyList<SchemaPart>> FindMissingPartsAsync(DbContext model, SqliteConnection connection)
    {
        var parts = new List<SchemaPart>(await FindMissingTablesAsync(model, connection).ConfigureAwait(false));
        var created = parts.Select(p => p.Table).ToHashSet(StringComparer.OrdinalIgnoreCase);
        foreach (var entity in model.Model.GetEntityTypes())
        {
            if (entity.GetTableName() is { } table && !created.Contains(table))
            {
                parts.AddRange(await FindMissingColumnsAsync(entity, connection).ConfigureAwait(false));
            }
        }

        return parts;
    }

    private static async Task<List<SchemaPart>> FindMissingTablesAsync(DbContext model, SqliteConnection connection)
    {
        var existing = await ReadNamesAsync(connection, "SELECT name FROM sqlite_master WHERE type = 'table'").ConfigureAwait(false);
        var statements = model.Database.GenerateCreateScript()
            .Split(";", StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

        var parts = new List<SchemaPart>();
        foreach (var statement in statements)
        {
            // Indexes are only added together with their table: on existing data they could fail, or take long
            var table = Regex.Match(statement, @"^CREATE TABLE ""(?<table>\w+)""|^CREATE (?:UNIQUE )?INDEX ""\w+"" ON ""(?<table>\w+)""")
                .Groups["table"].Value;
            if (table.Length == 0 || existing.Contains(table))
            {
                continue;
            }

            parts.Add(new SchemaPart(table, statement, statement.Split('(')[0].Trim()));
        }

        return parts;
    }

    private static async Task<List<SchemaPart>> FindMissingColumnsAsync(IEntityType entity, SqliteConnection connection)
    {
        var parts = new List<SchemaPart>();
        var table = entity.GetTableName();
        if (table == null)
        {
            return parts;
        }

        var existing = await ReadNamesAsync(connection, $"SELECT name FROM pragma_table_info('{table}')").ConfigureAwait(false);
        var storeObject = StoreObjectIdentifier.Table(table);

        foreach (var property in entity.GetProperties())
        {
            var column = property.GetColumnName(storeObject);
            if (column == null || existing.Contains(column))
            {
                continue;
            }

            var type = property.GetColumnType();
            var constraint = property.IsNullable ? "NULL" : $"NOT NULL DEFAULT {GetDefault(property, type)}";
            parts.Add(new SchemaPart(
                table,
                $"ALTER TABLE \"{table}\" ADD COLUMN \"{column}\" {type} {constraint}",
                $"column {table}.{column}"));
        }

        return parts;
    }

    private static string GetDefault(IProperty property, string type)
    {
        if (type is "INTEGER" or "REAL")
        {
            return "0";
        }

        var clrType = Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType;
        return clrType == typeof(DateTime) || clrType == typeof(DateTimeOffset) ? "'0001-01-01 00:00:00'"
            : clrType == typeof(Guid) ? $"'{Guid.Empty}'"
            : "''";
    }

    private static async Task<HashSet<string>> ReadNamesAsync(SqliteConnection connection, string sql)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await using var reader = await command.ExecuteReaderAsync().ConfigureAwait(false);

        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        while (await reader.ReadAsync().ConfigureAwait(false))
        {
            names.Add(reader.GetString(0));
        }

        return names;
    }

    private static async Task ExecuteAsync(SqliteConnection connection, string sql)
    {
        await using var command = connection.CreateCommand();
        command.CommandText = sql;
        await command.ExecuteNonQueryAsync().ConfigureAwait(false);
    }
}

/// <summary>
/// A table, index or column that the model has and the database lacks.
/// </summary>
public sealed record SchemaPart(string Table, string Sql, string Description);
