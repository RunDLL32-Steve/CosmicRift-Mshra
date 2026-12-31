namespace RogueTrader.OriginalData;

/// <summary>
/// One raw <c>LimitN</c>/<c>ExtendedLimitN</c> pair of the CFG <c>[HeldCategory]</c> section (RT-F033).
/// Values are as written: -1 appears in the file for "no limit" and is kept as -1 (flagged by <see cref="IsUnlimited"/>,
/// not translated; that -1 means unlimited is an inference, not decoded behaviour). Which ITM category each
/// <see cref="CategoryId"/> denotes is established only RECONSTRUCTED (emulator ItmInfo.Item.cs:86: ITM f[20] is the category); only 15, 16, 17, 20 enforced via ExtendedLimit.
/// </summary>
public sealed record OriginalHeldCategoryLimit(int CategoryId, int LimitLine, int Limit, int ExtendedLimitLine, int ExtendedLimit)
{
    public const int CategoryCount = 30;

    public bool IsUnlimited => Limit == -1;
    public bool ExtendedIsUnlimited => ExtendedLimit == -1;

    public static IReadOnlyList<OriginalHeldCategoryLimit> All(OriginalCfg cfg)
    {
        var s = cfg.Section("HeldCategory");
        if (s.Entries.Count != CategoryCount * 2)
            throw new OriginalDataException($"CFG [HeldCategory] has {s.Entries.Count} entries, expected {CategoryCount * 2}.");
        var list = new List<OriginalHeldCategoryLimit>();
        for (var i = 1; i <= CategoryCount; i++)
        {
            var l = s.Find($"Limit{i}") ?? throw new OriginalDataException($"CFG [HeldCategory] has no Limit{i}.");
            var e = s.Find($"ExtendedLimit{i}") ?? throw new OriginalDataException($"CFG [HeldCategory] has no ExtendedLimit{i}.");
            list.Add(new OriginalHeldCategoryLimit(i, l.LineNumber, s.Int($"Limit{i}"), e.LineNumber, s.Int($"ExtendedLimit{i}")));
        }
        return list;
    }

    /// <summary>
    /// Pure cap comparison for one held category: true while <paramref name="currentCount"/> is below the
    /// applicable cap (<see cref="ExtendedLimit"/> when <paramref name="extended"/> is true, otherwise
    /// <see cref="Limit"/>). A cap of -1 means unlimited in both modes; that -1-means-unlimited reading is
    /// an existing inference, not decoded original behaviour. <paramref name="extended"/> is caller-supplied;
    /// which categories are extended in gameplay is still undecoded. Not wired into gameplay.
    /// </summary>
    /// <param name="currentCount">
    /// How many different items of the category are held, not how many units: the game reads Limit7=1 as one kind of mine at a
    /// time, of which a pilot may carry several (RECONSTRUCTED from the emulator's <c>Player.heldCategoryCheck</c>).
    /// </param>
    public static bool Allows(int category, int currentCount, IReadOnlyList<OriginalHeldCategoryLimit> limits, bool extended)
    {
        var entry = limits.FirstOrDefault(l => l.CategoryId == category)
            ?? throw new OriginalDataException($"CFG [HeldCategory] has no entry for category {category}.");
        return extended
            ? entry.ExtendedIsUnlimited || currentCount < entry.ExtendedLimit
            : entry.IsUnlimited || currentCount < entry.Limit;
    }
}

/// <summary>Raw <c>[Soul]</c> UtilitySlots keys of the Rogue arena: the plain key and the five 100-id range keys, as written.</summary>
public sealed record OriginalUtilitySlots(int Default, IReadOnlyList<(string Key, int Line, int Slots)> Ranges)
{
    public static OriginalUtilitySlots From(OriginalCfg cfg)
    {
        var s = cfg.Section("Soul");
        var ranges = s.Entries
            .Where(e => e.Key.StartsWith("UtilitySlots", StringComparison.OrdinalIgnoreCase) && e.Key.Length > "UtilitySlots".Length)
            .Select(e => (e.Key, e.LineNumber, s.Int(e.Key)))
            .ToList();
        return new OriginalUtilitySlots(s.Int("UtilitySlots"), ranges);
    }
}
