using KeyQuest.Core.Models;

namespace KeyQuest.Core.Data;

/// <summary>
/// Übersetzungen gehören zum mitgelieferten Katalog, nicht zum Lernstand: Sie werden
/// deshalb nicht in SQLite gespeichert, sondern beim Laden über das Kürzel ergänzt.
/// </summary>
public static class SeedCatalog
{
    private static readonly Dictionary<string, ShortcutSeed> ByKeys =
        SeedData.Shortcuts.ToDictionary(seed => seed.Keys, StringComparer.OrdinalIgnoreCase);

    public static ShortcutSeed? Find(string keys) =>
        ByKeys.TryGetValue(keys, out var seed) ? seed : null;
}
