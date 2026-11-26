using System.Globalization;
using KeyQuest.Core.Logic;
using KeyQuest.Core.Models;
using Microsoft.Data.Sqlite;

namespace KeyQuest.Core.Data;

/// <summary>Liest Shortcuts inklusive Lernstand. Bei Bedarf werden Fortschrittszeilen angelegt.</summary>
public sealed class ShortcutRepository
{
    private readonly Database _database;

    public ShortcutRepository(Database database) => _database = database;

    public IReadOnlyList<ShortcutItem> GetAll()
    {
        var now = DateTime.UtcNow;
        var result = new List<ShortcutItem>();

        using var connection = _database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = ShortcutSelect;
        using var reader = command.ExecuteReader();

        while (reader.Read())
        {
            result.Add(Map(reader, now));
        }

        return result
            .OrderByDescending(item => item.Score)
            .ThenBy(item => item.Category, StringComparer.CurrentCulture)
            .ThenBy(item => item.Keys, StringComparer.CurrentCulture)
            .ToList();
    }

    public ShortcutItem? GetById(int id)
    {
        using var connection = _database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = ShortcutSelect + " WHERE s.Id = $id;";
        command.Parameters.AddWithValue("$id", id);

        using var reader = command.ExecuteReader();
        return reader.Read() ? Map(reader, DateTime.UtcNow) : null;
    }

    private const string ShortcutSelect = """
        SELECT s.Id AS Id, s.Keys AS Keys, s.Category AS Category, s.Description AS Description,
               s.Importance AS Importance, s.Frequency AS Frequency, s.TimeSaving AS TimeSaving,
               s.Difficulty AS Difficulty, s.WindowsVersion AS WindowsVersion, s.Tags AS Tags,
               p.Repetitions AS Repetitions, p.EaseFactor AS EaseFactor, p.IntervalDays AS IntervalDays,
               p.DueUtc AS DueUtc, p.CorrectCount AS CorrectCount, p.WrongCount AS WrongCount,
               p.StreakCorrect AS StreakCorrect, p.LastSeenUtc AS LastSeenUtc,
               p.AvgReactionMs AS AvgReactionMs, p.ReactionSamples AS ReactionSamples, p.Mastered AS Mastered
        FROM Shortcuts s
        LEFT JOIN Progress p ON p.ShortcutId = s.Id
        """;

    private static ShortcutItem Map(SqliteDataReader reader, DateTime nowUtc)
    {
        var id = reader.GetInt32(reader.GetOrdinal("Id"));
        var hasProgress = !reader.IsDBNull(reader.GetOrdinal("Repetitions"));

        var progress = hasProgress
            ? new ShortcutProgress(
                id,
                reader.GetInt32(reader.GetOrdinal("Repetitions")),
                reader.GetDouble(reader.GetOrdinal("EaseFactor")),
                reader.GetInt32(reader.GetOrdinal("IntervalDays")),
                ParseUtc(reader.GetString(reader.GetOrdinal("DueUtc"))),
                reader.GetInt32(reader.GetOrdinal("CorrectCount")),
                reader.GetInt32(reader.GetOrdinal("WrongCount")),
                reader.GetInt32(reader.GetOrdinal("StreakCorrect")),
                reader.IsDBNull(reader.GetOrdinal("LastSeenUtc"))
                    ? null
                    : ParseUtc(reader.GetString(reader.GetOrdinal("LastSeenUtc"))),
                reader.GetInt32(reader.GetOrdinal("AvgReactionMs")),
                reader.GetInt32(reader.GetOrdinal("ReactionSamples")),
                reader.GetInt32(reader.GetOrdinal("Mastered")) == 1)
            : ShortcutProgress.CreateNew(id, nowUtc);

        var keys = reader.GetString(reader.GetOrdinal("Keys"));
        var seed = SeedCatalog.Find(keys);

        return new ShortcutItem
        {
            Id = id,
            Keys = keys,
            Category = reader.GetString(reader.GetOrdinal("Category")),
            Description = reader.GetString(reader.GetOrdinal("Description")),
            DescriptionEn = seed?.DescriptionEn ?? string.Empty,
            CategoryEn = seed?.CategoryEn ?? string.Empty,
            Importance = reader.GetInt32(reader.GetOrdinal("Importance")),
            Frequency = reader.GetInt32(reader.GetOrdinal("Frequency")),
            TimeSaving = reader.GetInt32(reader.GetOrdinal("TimeSaving")),
            Difficulty = reader.GetInt32(reader.GetOrdinal("Difficulty")),
            WindowsVersion = reader.GetString(reader.GetOrdinal("WindowsVersion")),
            Tags = reader.GetString(reader.GetOrdinal("Tags")),
            Progress = progress
        };
    }

    internal static DateTime ParseUtc(string text) =>
        DateTime.Parse(text, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind).ToUniversalTime();
}

/// <summary>Schreibt Antworten, Sessions und Tagesstatistik und liest die Kennzahlen.</summary>
public sealed class ProgressRepository
{
    private readonly Database _database;

    public ProgressRepository(Database database) => _database = database;

    /// <summary>
    /// Verbucht eine Antwort: SM-2-Fortschritt, Review-Log, Tagesstatistik und XP.
    /// Der Drill-Zeitbonus wird hier zentral addiert.
    /// </summary>
    public AnswerResult RecordAnswer(
        int shortcutId,
        bool correct,
        string mode,
        int reactionMs,
        DateTime? nowUtc = null)
    {
        var now = nowUtc ?? DateTime.UtcNow;
        using var connection = _database.Open();
        using var transaction = connection.BeginTransaction();

        int importance, frequency, timeSaving, difficulty;
        using (var factors = connection.CreateCommand())
        {
            factors.Transaction = transaction;
            factors.CommandText = "SELECT Importance, Frequency, TimeSaving, Difficulty FROM Shortcuts WHERE Id = $id;";
            factors.Parameters.AddWithValue("$id", shortcutId);
            using var reader = factors.ExecuteReader();
            if (!reader.Read())
            {
                throw new InvalidOperationException($"Shortcut {shortcutId} existiert nicht.");
            }

            importance = reader.GetInt32(0);
            frequency = reader.GetInt32(1);
            timeSaving = reader.GetInt32(2);
            difficulty = reader.GetInt32(3);
        }

        var tier = Scoring.TierFor(Scoring.WeightedScore(importance, frequency, timeSaving, difficulty));
        var state = LoadProgress(connection, transaction, shortcutId) ?? ShortcutProgress.CreateNew(shortcutId, now);
        var updated = SpacedRepetition.Apply(state, correct, now, reactionMs);

        UpsertProgress(connection, transaction, updated);

        var local = now.ToLocalTime();
        var localDay = local.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        using (var log = connection.CreateCommand())
        {
            log.Transaction = transaction;
            log.CommandText = """
                INSERT INTO ReviewLog (ShortcutId, Mode, IsCorrect, ReactionMs, CreatedUtc, LocalDay, LocalHour)
                VALUES ($shortcut, $mode, $correct, $reaction, $created, $day, $hour);
                """;
            log.Parameters.AddWithValue("$shortcut", shortcutId);
            log.Parameters.AddWithValue("$mode", mode);
            log.Parameters.AddWithValue("$correct", correct ? 1 : 0);
            log.Parameters.AddWithValue("$reaction", Math.Max(0, reactionMs));
            log.Parameters.AddWithValue("$created", now.ToString("O"));
            log.Parameters.AddWithValue("$day", localDay);
            log.Parameters.AddWithValue("$hour", local.Hour);
            log.ExecuteNonQuery();
        }

        // XP gibt es nur für Treffer. Falsche Antworten aktualisieren den Lernstand
        // und die Statistik, aber nicht das Level.
        var xp = correct
            ? XpRules.ForTier(tier) + (mode == SessionModes.Drill ? XpRules.DrillTimeBonus(reactionMs) : 0)
            : 0;

        UpsertDaily(
            connection,
            transaction,
            localDay,
            xp,
            correct ? 1 : 0,
            1,
            mode == SessionModes.Drill ? 1 : 0,
            Math.Max(0, reactionMs),
            reactionMs > 0 ? 1 : 0);

        transaction.Commit();
        return new AnswerResult(xp, updated, !state.Mastered && updated.Mastered);
    }

    public void AddBonusXp(int xp)
    {
        if (xp <= 0) return;

        using var connection = _database.Open();
        using var transaction = connection.BeginTransaction();
        var day = DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        UpsertDaily(connection, transaction, day, xp, 0, 0, 0, 0, 0);
        transaction.Commit();
    }

    public void SaveSession(string mode, DateTime startedUtc, DateTime endedUtc, int total, int correct, int xp)
    {
        using var connection = _database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO Sessions (Mode, StartedUtc, EndedUtc, Total, Correct, Xp)
            VALUES ($mode, $started, $ended, $total, $correct, $xp);
            """;
        command.Parameters.AddWithValue("$mode", mode);
        command.Parameters.AddWithValue("$started", startedUtc.ToUniversalTime().ToString("O"));
        command.Parameters.AddWithValue("$ended", endedUtc.ToUniversalTime().ToString("O"));
        command.Parameters.AddWithValue("$total", total);
        command.Parameters.AddWithValue("$correct", correct);
        command.Parameters.AddWithValue("$xp", xp);
        command.ExecuteNonQuery();
    }

    public ProgressSummary GetSummary()
    {
        var nowUtc = DateTime.UtcNow.ToString("O");
        using var connection = _database.Open();

        var reviews = ScalarInt(connection, "SELECT COUNT(*) FROM ReviewLog;");
        var correct = ScalarInt(connection, "SELECT COALESCE(SUM(IsCorrect), 0) FROM ReviewLog;");
        var drills = ScalarInt(connection, "SELECT COALESCE(SUM(Drills), 0) FROM DailyStats;");
        var totalXp = ScalarInt(connection, "SELECT COALESCE(SUM(Xp), 0) FROM DailyStats;");
        var due = ScalarInt(connection,
            "SELECT COUNT(*) FROM Progress WHERE julianday(DueUtc) <= julianday($now);",
            ("$now", nowUtc));
        var mastered = ScalarInt(connection, "SELECT COALESCE(SUM(Mastered), 0) FROM Progress;");
        var shortcutCount = ScalarInt(connection, "SELECT COUNT(*) FROM Shortcuts;");
        var sShortcuts = ScalarInt(connection, "SELECT COUNT(*) FROM Shortcuts WHERE Tier = 'S';");
        var sMastered = ScalarInt(connection, """
            SELECT COUNT(*) FROM Shortcuts s
            JOIN Progress p ON p.ShortcutId = s.Id
            WHERE s.Tier = 'S' AND p.Mastered = 1;
            """);
        var perfect = ScalarInt(connection,
            "SELECT COUNT(*) FROM Sessions WHERE Total >= 10 AND Correct = Total;");
        var night = ScalarInt(connection,
            "SELECT COUNT(*) FROM ReviewLog WHERE LocalHour >= 22 OR LocalHour < 5;");
        var reactionSum = ScalarInt(connection, "SELECT COALESCE(SUM(ReactionMsSum), 0) FROM DailyStats;");
        var reactionSamples = ScalarInt(connection, "SELECT COALESCE(SUM(ReactionSamples), 0) FROM DailyStats;");

        var activityDays = new HashSet<DateOnly>();
        using (var days = connection.CreateCommand())
        {
            days.CommandText = "SELECT Day FROM DailyStats WHERE Total > 0 ORDER BY Day DESC LIMIT 400;";
            using var reader = days.ExecuteReader();
            while (reader.Read())
            {
                if (DateOnly.TryParseExact(reader.GetString(0), "yyyy-MM-dd",
                        CultureInfo.InvariantCulture, DateTimeStyles.None, out var day))
                {
                    activityDays.Add(day);
                }
            }
        }

        var streak = CalculateStreak(activityDays, DateOnly.FromDateTime(DateTime.Now));

        return new ProgressSummary(
            reviews,
            correct,
            drills,
            streak,
            perfect > 0,
            night > 0,
            sShortcuts,
            sMastered,
            totalXp,
            due,
            mastered,
            shortcutCount,
            reactionSamples == 0 ? 0 : reactionSum / reactionSamples);
    }

    public IReadOnlyList<TierStat> GetTierStats()
    {
        var nowUtc = DateTime.UtcNow.ToString("O");
        var list = new List<TierStat>();

        using var connection = _database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT s.Tier AS Tier,
                   COUNT(*) AS Total,
                   COALESCE(SUM(CASE WHEN p.Mastered = 1 THEN 1 ELSE 0 END), 0) AS Learned,
                   COALESCE(SUM(CASE WHEN julianday(p.DueUtc) <= julianday($now) THEN 1 ELSE 0 END), 0) AS Due
            FROM Shortcuts s
            LEFT JOIN Progress p ON p.ShortcutId = s.Id
            GROUP BY s.Tier;
            """;
        command.Parameters.AddWithValue("$now", nowUtc);

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            var tierText = reader.GetString(0);
            var tier = Enum.TryParse<Tier>(tierText, ignoreCase: true, out var parsed) ? parsed : Tier.C;
            list.Add(new TierStat(tier, reader.GetInt32(1), reader.GetInt32(2), reader.GetInt32(3)));
        }

        return list.OrderBy(stat => stat.Tier).ToList();
    }

    public IReadOnlyList<DailyStatRow> GetDailyStats(DateOnly from, DateOnly to)
    {
        var list = new List<DailyStatRow>();
        using var connection = _database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT Day, Xp, Total, Correct, Drills, ReactionMsSum, ReactionSamples
            FROM DailyStats
            WHERE Day >= $from AND Day <= $to
            ORDER BY Day;
            """;
        command.Parameters.AddWithValue("$from", from.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));
        command.Parameters.AddWithValue("$to", to.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture));

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            if (DateOnly.TryParseExact(reader.GetString(0), "yyyy-MM-dd",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out var day))
            {
                list.Add(new DailyStatRow(
                    day,
                    reader.GetInt32(1),
                    reader.GetInt32(2),
                    reader.GetInt32(3),
                    reader.GetInt32(4),
                    reader.GetInt32(5),
                    reader.GetInt32(6)));
            }
        }

        return list;
    }

    public IReadOnlyList<HeatmapDay> GetHeatmap(DateOnly end, int days)
    {
        var start = end.AddDays(-(days - 1));
        var rows = GetDailyStats(start, end).ToDictionary(row => row.Day);
        var result = new List<HeatmapDay>(days);

        for (var day = start; day <= end; day = day.AddDays(1))
        {
            result.Add(rows.TryGetValue(day, out var row)
                ? new HeatmapDay(day, row.Xp, row.Total)
                : new HeatmapDay(day, 0, 0));
        }

        return result;
    }

    public IReadOnlyList<SessionEntry> GetWeeklySessions()
    {
        var localNow = DateTime.Now;
        var offset = ((int)localNow.DayOfWeek + 6) % 7;
        var mondayLocal = localNow.Date.AddDays(-offset);
        var mondayUtc = mondayLocal.ToUniversalTime().ToString("O");

        var list = new List<SessionEntry>();
        using var connection = _database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = """
            SELECT StartedUtc, Mode, Total, Correct, Xp
            FROM Sessions
            WHERE StartedUtc >= $monday
            ORDER BY Xp DESC, EndedUtc DESC
            LIMIT 10;
            """;
        command.Parameters.AddWithValue("$monday", mondayUtc);

        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            list.Add(new SessionEntry(
                ShortcutRepository.ParseUtc(reader.GetString(0)),
                reader.GetString(1),
                reader.GetInt32(2),
                reader.GetInt32(3),
                reader.GetInt32(4)));
        }

        return list;
    }

    public IReadOnlyDictionary<string, DateTime> GetUnlockedBadges()
    {
        var result = new Dictionary<string, DateTime>(StringComparer.Ordinal);
        using var connection = _database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "SELECT BadgeId, UnlockedUtc FROM UnlockedBadges;";
        using var reader = command.ExecuteReader();
        while (reader.Read())
        {
            result[reader.GetString(0)] = ShortcutRepository.ParseUtc(reader.GetString(1));
        }

        return result;
    }

    /// <summary>Schaltet ein Badge frei. Liefert true, wenn es neu war.</summary>
    public bool UnlockBadge(string badgeId)
    {
        using var connection = _database.Open();
        using var command = connection.CreateCommand();
        command.CommandText = "INSERT OR IGNORE INTO UnlockedBadges (BadgeId, UnlockedUtc) VALUES ($id, $utc);";
        command.Parameters.AddWithValue("$id", badgeId);
        command.Parameters.AddWithValue("$utc", DateTime.UtcNow.ToString("O"));
        return command.ExecuteNonQuery() > 0;
    }

    public int GetTotalXp()
    {
        using var connection = _database.Open();
        return ScalarInt(connection, "SELECT COALESCE(SUM(Xp), 0) FROM DailyStats;");
    }

    /// <summary>Prüft, ob seit einem lokalen Tagesbeginn eine Session des Modus lief.</summary>
    public bool HasSessionSince(string mode, DateTime localDayStart)
    {
        using var connection = _database.Open();
        return ScalarInt(
            connection,
            "SELECT COUNT(*) FROM Sessions WHERE Mode = $mode AND StartedUtc >= $start;",
            ("$mode", mode),
            ("$start", localDayStart.Date.ToUniversalTime().ToString("O"))) > 0;
    }

    /// <summary>Tagesherausforderung gilt ab vier richtigen Antworten als geschafft.</summary>
    public bool HasDailyChallengeSuccess(DateTime localDayStart)
    {
        using var connection = _database.Open();
        return ScalarInt(
            connection,
            "SELECT COUNT(*) FROM Sessions WHERE Mode = $mode AND Correct >= 4 AND StartedUtc >= $start;",
            ("$mode", SessionModes.Daily),
            ("$start", localDayStart.Date.ToUniversalTime().ToString("O"))) > 0;
    }

    public int GetTodayXp()
    {
        using var connection = _database.Open();
        return ScalarInt(connection, "SELECT COALESCE(Xp, 0) FROM DailyStats WHERE Day = $day;",
            ("$day", DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));
    }

    internal static int CalculateStreak(IReadOnlySet<DateOnly> activityDays, DateOnly today)
    {
        var cursor = activityDays.Contains(today) ? today : today.AddDays(-1);
        var streak = 0;

        while (activityDays.Contains(cursor))
        {
            streak++;
            cursor = cursor.AddDays(-1);
        }

        return streak;
    }

    private static ShortcutProgress? LoadProgress(SqliteConnection connection, SqliteTransaction transaction, int shortcutId)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            SELECT Repetitions, EaseFactor, IntervalDays, DueUtc, CorrectCount, WrongCount,
                   StreakCorrect, LastSeenUtc, AvgReactionMs, ReactionSamples, Mastered
            FROM Progress WHERE ShortcutId = $id;
            """;
        command.Parameters.AddWithValue("$id", shortcutId);

        using var reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return new ShortcutProgress(
            shortcutId,
            reader.GetInt32(0),
            reader.GetDouble(1),
            reader.GetInt32(2),
            ShortcutRepository.ParseUtc(reader.GetString(3)),
            reader.GetInt32(4),
            reader.GetInt32(5),
            reader.GetInt32(6),
            reader.IsDBNull(7) ? null : ShortcutRepository.ParseUtc(reader.GetString(7)),
            reader.GetInt32(8),
            reader.GetInt32(9),
            reader.GetInt32(10) == 1);
    }

    private static void UpsertProgress(SqliteConnection connection, SqliteTransaction transaction, ShortcutProgress progress)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO Progress
                (ShortcutId, Repetitions, EaseFactor, IntervalDays, DueUtc, CorrectCount, WrongCount,
                 StreakCorrect, LastSeenUtc, AvgReactionMs, ReactionSamples, Mastered)
            VALUES
                ($id, $reps, $ease, $interval, $due, $correct, $wrong, $streak, $seen, $avg, $samples, $mastered)
            ON CONFLICT(ShortcutId) DO UPDATE SET
                Repetitions = excluded.Repetitions,
                EaseFactor = excluded.EaseFactor,
                IntervalDays = excluded.IntervalDays,
                DueUtc = excluded.DueUtc,
                CorrectCount = excluded.CorrectCount,
                WrongCount = excluded.WrongCount,
                StreakCorrect = excluded.StreakCorrect,
                LastSeenUtc = excluded.LastSeenUtc,
                AvgReactionMs = excluded.AvgReactionMs,
                ReactionSamples = excluded.ReactionSamples,
                Mastered = excluded.Mastered;
            """;
        command.Parameters.AddWithValue("$id", progress.ShortcutId);
        command.Parameters.AddWithValue("$reps", progress.Repetitions);
        command.Parameters.AddWithValue("$ease", progress.EaseFactor);
        command.Parameters.AddWithValue("$interval", progress.IntervalDays);
        command.Parameters.AddWithValue("$due", progress.DueUtc.ToUniversalTime().ToString("O"));
        command.Parameters.AddWithValue("$correct", progress.CorrectCount);
        command.Parameters.AddWithValue("$wrong", progress.WrongCount);
        command.Parameters.AddWithValue("$streak", progress.StreakCorrect);
        command.Parameters.AddWithValue("$seen", (object?)progress.LastSeenUtc?.ToUniversalTime().ToString("O") ?? DBNull.Value);
        command.Parameters.AddWithValue("$avg", progress.AvgReactionMs);
        command.Parameters.AddWithValue("$samples", progress.ReactionSamples);
        command.Parameters.AddWithValue("$mastered", progress.Mastered ? 1 : 0);
        command.ExecuteNonQuery();
    }

    private static void UpsertDaily(
        SqliteConnection connection,
        SqliteTransaction transaction,
        string day,
        int xp,
        int correct,
        int total,
        int drills,
        int reactionMs,
        int reactionSamples)
    {
        using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            INSERT INTO DailyStats (Day, Xp, Correct, Total, Drills, ReactionMsSum, ReactionSamples)
            VALUES ($day, $xp, $correct, $total, $drills, $reaction, $samples)
            ON CONFLICT(Day) DO UPDATE SET
                Xp = Xp + excluded.Xp,
                Correct = Correct + excluded.Correct,
                Total = Total + excluded.Total,
                Drills = Drills + excluded.Drills,
                ReactionMsSum = ReactionMsSum + excluded.ReactionMsSum,
                ReactionSamples = ReactionSamples + excluded.ReactionSamples;
            """;
        command.Parameters.AddWithValue("$day", day);
        command.Parameters.AddWithValue("$xp", xp);
        command.Parameters.AddWithValue("$correct", correct);
        command.Parameters.AddWithValue("$total", total);
        command.Parameters.AddWithValue("$drills", drills);
        command.Parameters.AddWithValue("$reaction", reactionMs);
        command.Parameters.AddWithValue("$samples", reactionSamples);
        command.ExecuteNonQuery();
    }

    private static int ScalarInt(
        SqliteConnection connection,
        string sql,
        params (string Name, object Value)[] parameters)
    {
        using var command = connection.CreateCommand();
        command.CommandText = sql;
        foreach (var (name, value) in parameters)
        {
            command.Parameters.AddWithValue(name, value);
        }

        var result = command.ExecuteScalar();
        return result is null or DBNull ? 0 : Convert.ToInt32(result, CultureInfo.InvariantCulture);
    }
}
