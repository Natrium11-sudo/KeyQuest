using System.Globalization;
using System.Text.Json;
using KeyQuest.Core.Data;
using KeyQuest.Core.Localization;
using KeyQuest.Core.Logic;
using KeyQuest.Core.Models;
using Microsoft.Data.Sqlite;

namespace KeyQuest.Core.Services;

public sealed class ExportBundle
{
    public string App { get; set; } = "KeyQuest";
    public int Version { get; set; } = 1;
    public DateTime ExportedUtc { get; set; } = DateTime.UtcNow;
    public List<ProgressExport> Progress { get; set; } = new();
    public List<SessionExport> Sessions { get; set; } = new();
    public List<DailyExport> Daily { get; set; } = new();
    public List<BadgeExport> Badges { get; set; } = new();
    public Dictionary<string, string> Settings { get; set; } = new();
}

public sealed class ProgressExport
{
    public string Keys { get; set; } = string.Empty;
    public int Repetitions { get; set; }
    public double EaseFactor { get; set; } = 2.5;
    public int IntervalDays { get; set; }
    public DateTime DueUtc { get; set; }
    public int CorrectCount { get; set; }
    public int WrongCount { get; set; }
    public int StreakCorrect { get; set; }
    public DateTime? LastSeenUtc { get; set; }
    public int AvgReactionMs { get; set; }
    public int ReactionSamples { get; set; }
    public bool Mastered { get; set; }
}

public sealed class SessionExport
{
    public string Mode { get; set; } = string.Empty;
    public DateTime StartedUtc { get; set; }
    public DateTime EndedUtc { get; set; }
    public int Total { get; set; }
    public int Correct { get; set; }
    public int Xp { get; set; }
}

public sealed class DailyExport
{
    public string Day { get; set; } = string.Empty;
    public int Xp { get; set; }
    public int Correct { get; set; }
    public int Total { get; set; }
    public int Drills { get; set; }
    public int ReactionMsSum { get; set; }
    public int ReactionSamples { get; set; }
}

public sealed class BadgeExport
{
    public string Id { get; set; } = string.Empty;
    public DateTime UnlockedUtc { get; set; }
}

public sealed record ImportResult(int Progress, int Sessions, int Days, int Badges, int Settings);

/// <summary>Exportiert und importiert den kompletten Lernstand als JSON.</summary>
public sealed class ExportService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    private readonly Database _database;

    public ExportService(Database database) => _database = database;

    public ExportBundle CreateBundle()
    {
        var bundle = new ExportBundle();
        using var connection = _database.Open();

        using (var progress = connection.CreateCommand())
        {
            progress.CommandText = """
                SELECT s.Keys, p.Repetitions, p.EaseFactor, p.IntervalDays, p.DueUtc,
                       p.CorrectCount, p.WrongCount, p.StreakCorrect, p.LastSeenUtc,
                       p.AvgReactionMs, p.ReactionSamples, p.Mastered
                FROM Progress p
                JOIN Shortcuts s ON s.Id = p.ShortcutId
                ORDER BY s.Keys;
                """;
            using var reader = progress.ExecuteReader();
            while (reader.Read())
            {
                bundle.Progress.Add(new ProgressExport
                {
                    Keys = reader.GetString(0),
                    Repetitions = reader.GetInt32(1),
                    EaseFactor = reader.GetDouble(2),
                    IntervalDays = reader.GetInt32(3),
                    DueUtc = ShortcutRepository.ParseUtc(reader.GetString(4)),
                    CorrectCount = reader.GetInt32(5),
                    WrongCount = reader.GetInt32(6),
                    StreakCorrect = reader.GetInt32(7),
                    LastSeenUtc = reader.IsDBNull(8) ? null : ShortcutRepository.ParseUtc(reader.GetString(8)),
                    AvgReactionMs = reader.GetInt32(9),
                    ReactionSamples = reader.GetInt32(10),
                    Mastered = reader.GetInt32(11) == 1
                });
            }
        }

        using (var sessions = connection.CreateCommand())
        {
            sessions.CommandText = "SELECT Mode, StartedUtc, EndedUtc, Total, Correct, Xp FROM Sessions ORDER BY Id;";
            using var reader = sessions.ExecuteReader();
            while (reader.Read())
            {
                bundle.Sessions.Add(new SessionExport
                {
                    Mode = reader.GetString(0),
                    StartedUtc = ShortcutRepository.ParseUtc(reader.GetString(1)),
                    EndedUtc = ShortcutRepository.ParseUtc(reader.GetString(2)),
                    Total = reader.GetInt32(3),
                    Correct = reader.GetInt32(4),
                    Xp = reader.GetInt32(5)
                });
            }
        }

        using (var daily = connection.CreateCommand())
        {
            daily.CommandText = "SELECT Day, Xp, Correct, Total, Drills, ReactionMsSum, ReactionSamples FROM DailyStats ORDER BY Day;";
            using var reader = daily.ExecuteReader();
            while (reader.Read())
            {
                bundle.Daily.Add(new DailyExport
                {
                    Day = reader.GetString(0),
                    Xp = reader.GetInt32(1),
                    Correct = reader.GetInt32(2),
                    Total = reader.GetInt32(3),
                    Drills = reader.GetInt32(4),
                    ReactionMsSum = reader.GetInt32(5),
                    ReactionSamples = reader.GetInt32(6)
                });
            }
        }

        using (var badges = connection.CreateCommand())
        {
            badges.CommandText = "SELECT BadgeId, UnlockedUtc FROM UnlockedBadges ORDER BY BadgeId;";
            using var reader = badges.ExecuteReader();
            while (reader.Read())
            {
                bundle.Badges.Add(new BadgeExport
                {
                    Id = reader.GetString(0),
                    UnlockedUtc = ShortcutRepository.ParseUtc(reader.GetString(1))
                });
            }
        }

        using (var settings = connection.CreateCommand())
        {
            settings.CommandText = "SELECT Key, Value FROM Settings;";
            using var reader = settings.ExecuteReader();
            while (reader.Read())
            {
                bundle.Settings[reader.GetString(0)] = reader.GetString(1);
            }
        }

        return bundle;
    }

    public void ExportToFile(string path)
    {
        var json = JsonSerializer.Serialize(CreateBundle(), JsonOptions);
        File.WriteAllText(path, json);
    }

    public ImportResult ImportFromFile(string path)
    {
        var json = File.ReadAllText(path);
        var bundle = JsonSerializer.Deserialize<ExportBundle>(json, JsonOptions)
                     ?? throw new InvalidDataException(
                         Loc.T("Die Datei enthält kein gültiges JSON.", "The file does not contain valid JSON."));

        if (!string.Equals(bundle.App, "KeyQuest", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidDataException(
                Loc.T("Die Datei ist kein KeyQuest-Export.", "The file is not a KeyQuest export."));
        }

        if (bundle.Version > 1)
        {
            throw new InvalidDataException(
                Loc.T("Diese Exportversion ist neuer als die App.", "This export version is newer than the app."));
        }

        using var connection = _database.Open();
        using var transaction = connection.BeginTransaction();

        foreach (var table in new[] { "Progress", "ReviewLog", "Sessions", "DailyStats", "UnlockedBadges", "Settings" })
        {
            using var delete = connection.CreateCommand();
            delete.Transaction = transaction;
            delete.CommandText = $"DELETE FROM {table};";
            delete.ExecuteNonQuery();
        }

        var idByKeys = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        using (var shortcuts = connection.CreateCommand())
        {
            shortcuts.Transaction = transaction;
            shortcuts.CommandText = "SELECT Id, Keys FROM Shortcuts;";
            using var reader = shortcuts.ExecuteReader();
            while (reader.Read())
            {
                idByKeys[reader.GetString(1)] = reader.GetInt32(0);
            }
        }

        var importedProgress = 0;
        foreach (var item in bundle.Progress)
        {
            if (!idByKeys.TryGetValue(item.Keys, out var id))
            {
                continue;
            }

            using var insert = connection.CreateCommand();
            insert.Transaction = transaction;
            insert.CommandText = """
                INSERT INTO Progress
                    (ShortcutId, Repetitions, EaseFactor, IntervalDays, DueUtc, CorrectCount, WrongCount,
                     StreakCorrect, LastSeenUtc, AvgReactionMs, ReactionSamples, Mastered)
                VALUES
                    ($id, $reps, $ease, $interval, $due, $correct, $wrong, $streak, $seen, $avg, $samples, $mastered);
                """;
            insert.Parameters.AddWithValue("$id", id);
            insert.Parameters.AddWithValue("$reps", item.Repetitions);
            insert.Parameters.AddWithValue("$ease", item.EaseFactor < 1.3 || item.EaseFactor > 2.8 ? 2.5 : item.EaseFactor);
            insert.Parameters.AddWithValue("$interval", item.IntervalDays);
            insert.Parameters.AddWithValue("$due", item.DueUtc.ToUniversalTime().ToString("O"));
            insert.Parameters.AddWithValue("$correct", item.CorrectCount);
            insert.Parameters.AddWithValue("$wrong", item.WrongCount);
            insert.Parameters.AddWithValue("$streak", item.StreakCorrect);
            insert.Parameters.AddWithValue("$seen", (object?)item.LastSeenUtc?.ToUniversalTime().ToString("O") ?? DBNull.Value);
            insert.Parameters.AddWithValue("$avg", item.AvgReactionMs);
            insert.Parameters.AddWithValue("$samples", item.ReactionSamples);
            insert.Parameters.AddWithValue("$mastered", item.Mastered ? 1 : 0);
            insert.ExecuteNonQuery();
            importedProgress++;
        }

        foreach (var session in bundle.Sessions)
        {
            using var insert = connection.CreateCommand();
            insert.Transaction = transaction;
            insert.CommandText = """
                INSERT INTO Sessions (Mode, StartedUtc, EndedUtc, Total, Correct, Xp)
                VALUES ($mode, $started, $ended, $total, $correct, $xp);
                """;
            insert.Parameters.AddWithValue("$mode", session.Mode);
            insert.Parameters.AddWithValue("$started", session.StartedUtc.ToUniversalTime().ToString("O"));
            insert.Parameters.AddWithValue("$ended", session.EndedUtc.ToUniversalTime().ToString("O"));
            insert.Parameters.AddWithValue("$total", session.Total);
            insert.Parameters.AddWithValue("$correct", session.Correct);
            insert.Parameters.AddWithValue("$xp", session.Xp);
            insert.ExecuteNonQuery();
        }

        foreach (var day in bundle.Daily)
        {
            if (!DateOnly.TryParseExact(day.Day, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
            {
                continue;
            }

            using var insert = connection.CreateCommand();
            insert.Transaction = transaction;
            insert.CommandText = """
                INSERT OR REPLACE INTO DailyStats
                    (Day, Xp, Correct, Total, Drills, ReactionMsSum, ReactionSamples)
                VALUES ($day, $xp, $correct, $total, $drills, $reaction, $samples);
                """;
            insert.Parameters.AddWithValue("$day", day.Day);
            insert.Parameters.AddWithValue("$xp", day.Xp);
            insert.Parameters.AddWithValue("$correct", day.Correct);
            insert.Parameters.AddWithValue("$total", day.Total);
            insert.Parameters.AddWithValue("$drills", day.Drills);
            insert.Parameters.AddWithValue("$reaction", day.ReactionMsSum);
            insert.Parameters.AddWithValue("$samples", day.ReactionSamples);
            insert.ExecuteNonQuery();
        }

        foreach (var badge in bundle.Badges)
        {
            if (BadgeCatalog.ById(badge.Id) is null)
            {
                continue;
            }

            using var insert = connection.CreateCommand();
            insert.Transaction = transaction;
            insert.CommandText = "INSERT OR REPLACE INTO UnlockedBadges (BadgeId, UnlockedUtc) VALUES ($id, $utc);";
            insert.Parameters.AddWithValue("$id", badge.Id);
            insert.Parameters.AddWithValue("$utc", badge.UnlockedUtc.ToUniversalTime().ToString("O"));
            insert.ExecuteNonQuery();
        }

        foreach (var (key, value) in bundle.Settings)
        {
            using var insert = connection.CreateCommand();
            insert.Transaction = transaction;
            insert.CommandText = "INSERT OR REPLACE INTO Settings (Key, Value) VALUES ($key, $value);";
            insert.Parameters.AddWithValue("$key", key);
            insert.Parameters.AddWithValue("$value", value);
            insert.ExecuteNonQuery();
        }

        // Fehlende Fortschrittszeilen sofort fällig stellen, damit jede Karte lernbar bleibt.
        using (var fill = connection.CreateCommand())
        {
            fill.Transaction = transaction;
            fill.CommandText = """
                INSERT INTO Progress (ShortcutId, EaseFactor, DueUtc)
                SELECT s.Id, 2.5, $now FROM Shortcuts s
                WHERE NOT EXISTS (SELECT 1 FROM Progress p WHERE p.ShortcutId = s.Id);
                """;
            fill.Parameters.AddWithValue("$now", DateTime.UtcNow.ToString("O"));
            fill.ExecuteNonQuery();
        }

        transaction.Commit();

        return new ImportResult(
            importedProgress,
            bundle.Sessions.Count,
            bundle.Daily.Count,
            bundle.Badges.Count,
            bundle.Settings.Count);
    }
}
