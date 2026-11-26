using KeyQuest.Core.Logic;
using KeyQuest.Core.Models;
using Microsoft.Data.Sqlite;

namespace KeyQuest.Core.Data;

/// <summary>
/// Verwaltet die lokale SQLite-Datei. Alle Daten liegen unter
/// <c>%LOCALAPPDATA%\KeyQuest</c>; es gibt keine Netzwerkzugriffe.
/// </summary>
public sealed class Database
{
    private readonly string _connectionString;

    public Database(string? dataDirectory = null)
    {
        DataDirectory = dataDirectory ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "KeyQuest");

        Directory.CreateDirectory(DataDirectory);
        DatabasePath = Path.Combine(DataDirectory, "keyquest.db");

        _connectionString = new SqliteConnectionStringBuilder
        {
            DataSource = DatabasePath,
            Mode = SqliteOpenMode.ReadWriteCreate,
            ForeignKeys = true,
            Pooling = true
        }.ToString();
    }

    public string DataDirectory { get; }
    public string DatabasePath { get; }

    public SqliteConnection Open()
    {
        var connection = new SqliteConnection(_connectionString);
        connection.Open();

        using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA journal_mode=WAL;";
        command.ExecuteScalar();
        command.CommandText = "PRAGMA foreign_keys=ON;";
        command.ExecuteNonQuery();

        return connection;
    }

    /// <summary>
    /// Legt Schema und Seed an. Ist die Datei beschädigt, wird sie mit Zeitstempel
    /// gesichert und eine frische Datenbank erzeugt, damit die App startet.
    /// </summary>
    public void Initialize()
    {
        try
        {
            InitializeCore();
        }
        catch (SqliteException)
        {
            BackupCorruptFiles();
            InitializeCore();
        }
    }

    private void InitializeCore()
    {
        using var connection = Open();
        using var command = connection.CreateCommand();
        command.CommandText = SchemaSql;
        command.ExecuteNonQuery();

        SeedIfEmpty(connection);
        SyncTiers(connection);
        EnsureDefaultSettings(connection);
    }

    /// <summary>
    /// Hält das gespeicherte Tier-Feld mit der Score-Formel synchron. So bleiben
    /// S-Tier-Badge und Tier-Statistik auch nach einer Formeländerung korrekt.
    /// </summary>
    private static void SyncTiers(SqliteConnection connection)
    {
        var rows = new List<(int Id, string Tier)>();

        using (var select = connection.CreateCommand())
        {
            select.CommandText = "SELECT Id, Importance, Frequency, TimeSaving, Difficulty FROM Shortcuts;";
            using var reader = select.ExecuteReader();
            while (reader.Read())
            {
                var score = Scoring.WeightedScore(
                    reader.GetInt32(1),
                    reader.GetInt32(2),
                    reader.GetInt32(3),
                    reader.GetInt32(4));
                rows.Add((reader.GetInt32(0), Scoring.TierFor(score).ToString()));
            }
        }

        using var transaction = connection.BeginTransaction();
        foreach (var (id, tier) in rows)
        {
            using var update = connection.CreateCommand();
            update.Transaction = transaction;
            update.CommandText = "UPDATE Shortcuts SET Tier = $tier WHERE Id = $id AND Tier <> $tier;";
            update.Parameters.AddWithValue("$tier", tier);
            update.Parameters.AddWithValue("$id", id);
            update.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    private static void SeedIfEmpty(SqliteConnection connection)
    {
        using (var check = connection.CreateCommand())
        {
            check.CommandText = "SELECT COUNT(*) FROM Shortcuts;";
            if (Convert.ToInt32(check.ExecuteScalar()) > 0)
            {
                return;
            }
        }

        using var transaction = connection.BeginTransaction();
        var now = DateTime.UtcNow.ToString("O");

        foreach (var seed in SeedData.Shortcuts)
        {
            var score = Scoring.WeightedScore(seed.Importance, seed.Frequency, seed.TimeSaving, seed.Difficulty);
            var tier = Scoring.TierFor(score).ToString();

            using var insert = connection.CreateCommand();
            insert.Transaction = transaction;
            insert.CommandText = """
                INSERT INTO Shortcuts
                    (Keys, Category, Description, Tier, Importance, Frequency, TimeSaving, Difficulty, WindowsVersion, Tags)
                VALUES
                    ($keys, $category, $description, $tier, $importance, $frequency, $timeSaving, $difficulty, $windows, $tags);
                """;
            insert.Parameters.AddWithValue("$keys", seed.Keys);
            insert.Parameters.AddWithValue("$category", seed.Category);
            insert.Parameters.AddWithValue("$description", seed.Description);
            insert.Parameters.AddWithValue("$tier", tier);
            insert.Parameters.AddWithValue("$importance", seed.Importance);
            insert.Parameters.AddWithValue("$frequency", seed.Frequency);
            insert.Parameters.AddWithValue("$timeSaving", seed.TimeSaving);
            insert.Parameters.AddWithValue("$difficulty", seed.Difficulty);
            insert.Parameters.AddWithValue("$windows", seed.WindowsVersion);
            insert.Parameters.AddWithValue("$tags", seed.Tags);
            insert.ExecuteNonQuery();

            using var idCommand = connection.CreateCommand();
            idCommand.Transaction = transaction;
            idCommand.CommandText = "SELECT last_insert_rowid();";
            var id = Convert.ToInt32(idCommand.ExecuteScalar());

            using var progress = connection.CreateCommand();
            progress.Transaction = transaction;
            progress.CommandText = "INSERT INTO Progress (ShortcutId, DueUtc) VALUES ($id, $due);";
            progress.Parameters.AddWithValue("$id", id);
            progress.Parameters.AddWithValue("$due", now);
            progress.ExecuteNonQuery();
        }

        transaction.Commit();
    }

    private static void EnsureDefaultSettings(SqliteConnection connection)
    {
        foreach (var (key, value) in AppSettings.Defaults)
        {
            using var command = connection.CreateCommand();
            command.CommandText = "INSERT OR IGNORE INTO Settings (Key, Value) VALUES ($key, $value);";
            command.Parameters.AddWithValue("$key", key);
            command.Parameters.AddWithValue("$value", value);
            command.ExecuteNonQuery();
        }
    }

    /// <summary>Setzt Lernfortschritt, Sessions, Tagesstatistik und Badges zurück. Einstellungen bleiben.</summary>
    public void ResetProgress()
    {
        using var connection = Open();
        using var transaction = connection.BeginTransaction();

        foreach (var table in new[] { "Progress", "ReviewLog", "Sessions", "DailyStats", "UnlockedBadges" })
        {
            using var delete = connection.CreateCommand();
            delete.Transaction = transaction;
            delete.CommandText = $"DELETE FROM {table};";
            delete.ExecuteNonQuery();
        }

        using var seedProgress = connection.CreateCommand();
        seedProgress.Transaction = transaction;
        seedProgress.CommandText = "INSERT INTO Progress (ShortcutId, EaseFactor, DueUtc) SELECT Id, 2.5, $due FROM Shortcuts;";
        seedProgress.Parameters.AddWithValue("$due", DateTime.UtcNow.ToString("O"));
        seedProgress.ExecuteNonQuery();

        transaction.Commit();
    }

    private void BackupCorruptFiles()
    {
        try
        {
            SqliteConnection.ClearAllPools();
            var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");

            foreach (var suffix in new[] { string.Empty, "-wal", "-shm" })
            {
                var path = DatabasePath + suffix;
                if (File.Exists(path))
                {
                    File.Move(path, $"{path}.bak-{stamp}", overwrite: true);
                }
            }
        }
        catch (IOException)
        {
            // Wenn das Sichern scheitert, versucht InitializeCore trotzdem einen Neustart.
        }
    }

    private const string SchemaSql = """
        CREATE TABLE IF NOT EXISTS Shortcuts (
            Id INTEGER PRIMARY KEY AUTOINCREMENT,
            Keys TEXT NOT NULL UNIQUE,
            Category TEXT NOT NULL,
            Description TEXT NOT NULL,
            Tier TEXT NOT NULL,
            Importance INTEGER NOT NULL,
            Frequency INTEGER NOT NULL,
            TimeSaving INTEGER NOT NULL,
            Difficulty INTEGER NOT NULL,
            WindowsVersion TEXT NOT NULL,
            Tags TEXT NOT NULL DEFAULT ''
        );

        CREATE TABLE IF NOT EXISTS Progress (
            ShortcutId INTEGER PRIMARY KEY,
            Repetitions INTEGER NOT NULL DEFAULT 0,
            EaseFactor REAL NOT NULL DEFAULT 2.5,
            IntervalDays INTEGER NOT NULL DEFAULT 0,
            DueUtc TEXT NOT NULL,
            CorrectCount INTEGER NOT NULL DEFAULT 0,
            WrongCount INTEGER NOT NULL DEFAULT 0,
            StreakCorrect INTEGER NOT NULL DEFAULT 0,
            LastSeenUtc TEXT NULL,
            AvgReactionMs INTEGER NOT NULL DEFAULT 0,
            ReactionSamples INTEGER NOT NULL DEFAULT 0,
            Mastered INTEGER NOT NULL DEFAULT 0,
            FOREIGN KEY (ShortcutId) REFERENCES Shortcuts (Id) ON DELETE CASCADE
        );

        CREATE TABLE IF NOT EXISTS ReviewLog (
            Id INTEGER PRIMARY KEY AUTOINCREMENT,
            ShortcutId INTEGER NOT NULL,
            Mode TEXT NOT NULL,
            IsCorrect INTEGER NOT NULL,
            ReactionMs INTEGER NOT NULL DEFAULT 0,
            CreatedUtc TEXT NOT NULL,
            LocalDay TEXT NOT NULL,
            LocalHour INTEGER NOT NULL,
            FOREIGN KEY (ShortcutId) REFERENCES Shortcuts (Id) ON DELETE CASCADE
        );

        CREATE TABLE IF NOT EXISTS Sessions (
            Id INTEGER PRIMARY KEY AUTOINCREMENT,
            Mode TEXT NOT NULL,
            StartedUtc TEXT NOT NULL,
            EndedUtc TEXT NOT NULL,
            Total INTEGER NOT NULL,
            Correct INTEGER NOT NULL,
            Xp INTEGER NOT NULL
        );

        CREATE TABLE IF NOT EXISTS DailyStats (
            Day TEXT PRIMARY KEY,
            Xp INTEGER NOT NULL DEFAULT 0,
            Correct INTEGER NOT NULL DEFAULT 0,
            Total INTEGER NOT NULL DEFAULT 0,
            Drills INTEGER NOT NULL DEFAULT 0,
            ReactionMsSum INTEGER NOT NULL DEFAULT 0,
            ReactionSamples INTEGER NOT NULL DEFAULT 0
        );

        CREATE TABLE IF NOT EXISTS UnlockedBadges (
            BadgeId TEXT PRIMARY KEY,
            UnlockedUtc TEXT NOT NULL
        );

        CREATE TABLE IF NOT EXISTS Settings (
            Key TEXT PRIMARY KEY,
            Value TEXT NOT NULL
        );

        CREATE INDEX IF NOT EXISTS IX_Progress_Due ON Progress (DueUtc);
        CREATE INDEX IF NOT EXISTS IX_ReviewLog_Day ON ReviewLog (LocalDay);
        CREATE INDEX IF NOT EXISTS IX_Sessions_Started ON Sessions (StartedUtc);

        PRAGMA user_version = 1;
        """;
}
