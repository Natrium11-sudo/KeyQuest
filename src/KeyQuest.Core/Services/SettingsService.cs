using KeyQuest.Core.Data;
using KeyQuest.Core.Localization;
using KeyQuest.Core.Logic;
using KeyQuest.Core.Models;
using Microsoft.Data.Sqlite;

namespace KeyQuest.Core.Services;

/// <summary>Hält die Einstellungen im Speicher und schreibt Änderungen sofort in SQLite.</summary>
public sealed class SettingsService
{
    private readonly Database _database;

    public SettingsService(Database database)
    {
        _database = database;
        Reload();
    }

    public AppSettings Current { get; private set; } = new();

    /// <summary>Wird nach jedem Speichern ausgelöst (Theme, Sounds, Tastennamen …).</summary>
    public event EventHandler? Changed;

    public void Reload()
    {
        var values = ReadAll();
        Current = AppSettings.FromDictionary(values);
        Loc.SetLanguage(Current.Language);
        KeyFormatter.UseEnglish = Current.EnglishKeyNames || Loc.IsEnglish;
    }

    public void Save()
    {
        var values = Current.ToDictionary();

        using var connection = _database.Open();
        using var transaction = connection.BeginTransaction();

        foreach (var (key, value) in values)
        {
            using var command = connection.CreateCommand();
            command.Transaction = transaction;
            command.CommandText = """
                INSERT INTO Settings (Key, Value) VALUES ($key, $value)
                ON CONFLICT(Key) DO UPDATE SET Value = excluded.Value;
                """;
            command.Parameters.AddWithValue("$key", key);
            command.Parameters.AddWithValue("$value", value);
            command.ExecuteNonQuery();
        }

        transaction.Commit();
        Loc.SetLanguage(Current.Language);
        KeyFormatter.UseEnglish = Current.EnglishKeyNames || Loc.IsEnglish;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Update(Action<AppSettings> change)
    {
        change(Current);
        Save();
    }

    public void Update(Action<AppSettings> change, bool save)
    {
        change(Current);
        if (save)
        {
            Save();
        }
    }

    public IReadOnlyDictionary<string, string> ReadAll()
    {
        var result = new Dictionary<string, string>(StringComparer.Ordinal);
        using var connection = _database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT Key, Value FROM Settings;";
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            result[reader.GetString(0)] = reader.GetString(1);
        }

        return result;
    }

    /// <summary>Ersetzt alle Einstellungen, z. B. nach einem JSON-Import.</summary>
    public void ReplaceAll(IReadOnlyDictionary<string, string> values)
    {
        using var connection = _database.Open();
        using var transaction = connection.BeginTransaction();

        using (var delete = connection.CreateCommand())
        {
            delete.Transaction = transaction;
            delete.CommandText = "DELETE FROM Settings;";
            delete.ExecuteNonQuery();
        }

        foreach (var (key, value) in values)
        {
            using var insert = connection.CreateCommand();
            insert.Transaction = transaction;
            insert.CommandText = "INSERT OR REPLACE INTO Settings (Key, Value) VALUES ($key, $value);";
            insert.Parameters.AddWithValue("$key", key);
            insert.Parameters.AddWithValue("$value", value);
            insert.ExecuteNonQuery();
        }

        foreach (var (key, value) in AppSettings.Defaults)
        {
            using var fallback = connection.CreateCommand();
            fallback.Transaction = transaction;
            fallback.CommandText = "INSERT OR IGNORE INTO Settings (Key, Value) VALUES ($key, $value);";
            fallback.Parameters.AddWithValue("$key", key);
            fallback.Parameters.AddWithValue("$value", value);
            fallback.ExecuteNonQuery();
        }

        transaction.Commit();
        Reload();
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
