using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// Data/reference pins for RT-F124 Bio Burst Piece (1065), RT-F125 Bio Cannon (1036), RT-F126 Bio Mine (1039),
/// RT-F127 BioShrapnel Bomb (1052), RT-F128 Burst Piece (1027) and RT-F129 ClusterMine-Child (1055):
/// ITM/Rogue_mp.itm rows 49-54, type 6, v57, 227 fields each. Resolved through the existing, unmodified
/// <see cref="OriginalItemReferenceResolver"/> plus <see cref="OriginalProjectile.Of"/> and raw
/// <c>Record.Int</c>/<c>Record.Value</c> reads. Every value is raw: field indices are pinned as numbers only where
/// no established meaning exists (f[97]/f[98], f[103], f[115], f[130], f[141], f[151..157], f[171..173], f[36]),
/// negative values are preserved, and no firing, spawning, damage, shop, inventory or presentation behaviour is
/// asserted. Text is trimmed of surrounding whitespace only (the Bio Mine description keeps its double space).
/// Tests are Skipped without the pinned assets.
/// </summary>
public sealed class OriginalBioItemsTests
{
    private sealed record Pin(
        string Feature, int Row, int Id, string Name, string Category, string Description, string LogicRaw,
        int[] Skills, int[] Percents, int Mass, int Buy, int Sell, int Held, int Ammo, int Energy36,
        int FireDelay, int InheritedSpeed, int MuzzleVelocity, int F103, int BounceCount, int ProximityRadius,
        int AliveTime, int InactiveTime, int DamageMode, int F130, int MaxLive, int PreventPointBlank, int ExplodeItem,
        int F97, int F98, int[] Damage151, int[] Damage171, string SpriteArchive, string SpriteMember);

    private static readonly Pin[] Pins =
    [
        new("RT-F124", 49, 1065, "Bio Burst Piece", "ChildProjectiles", "", "",
            [], [], 1000, 0, -1, 0, 0, 0,
            25, 0, 4000, 1000, 20, 4, 700, 25, 2, 0, 0, 0, 0,
            0, 0, [10, 3000, 1000, 0, 0, 0, 0], [10, 250000, 250000], "SkithzarWeapons", "SkithMiniMine"),
        new("RT-F125", 50, 1036, "Bio Cannon", "Cannon", "Skithzar Energy Cannon", "(1|3|4|11)!%1",
            [1, 3, 4, 11], [1], 0, 2000, 1500, 5, 0, 60000,
            25, 1000, 2200, 1000, 1, 4, 550, 0, 2, 0, 0, 0, 0,
            0, 0, [0, 0, 0, 0, 0, 0, 0], [10, 266000, 266000], "Ebombs", "EbulletA"),
        new("RT-F126", 51, 1039, "Bio Mine", "Space Mines",
            "Standard Space Mine used by the Skithzar race.  It is an organic shell housing a Bio Plasma cell. It produces a particulary damaging explosion when triggered.",
            "(1|3|4|11)!%1",
            [1, 3, 4, 11], [1], 0, 25, 25, 7, 1039, 0,
            200, 0, 0, 1000, 0, 56, 6000, 0, 0, 8, 3, -1, 0,
            0, 0, [0, 0, 0, 0, 100, 20000, 5000], [100, 750000, 0], "SkithzarWeapons", "SkithzarMine"),
        new("RT-F127", 52, 1052, "BioShrapnel Bomb", "Energy Bomb Projectors",
            "Skithzar type energy shrapnel bomb. When detonated it spreads several bio energy pellets that do additional damage.",
            "(1|3|4|11)&!%1",
            [1, 3, 4, 11], [1], 0, 8500, 6000, 6, 0, 450000,
            150, 1000, 2000, 1000, 0, 56, -2000, 0, 0, 0, 0, -1, 3009,
            0, 0, [0, 0, 0, 0, 100, 5000, 3000], [100, 750000, 0], "SkithzarWeapons", "SkithistClusterBomb"),
        new("RT-F128", 53, 1027, "Burst Piece", "BaseChild", "", "",
            [], [], 1000, 0, -1, 0, 0, 0,
            25, 0, 3000, 1000, 1, 4, 700, -1, 2, 0, 0, 0, 0,
            0, 359, [10, 5000, 2000, 0, 0, 0, 0], [10, 343000, 343000], "Ebombs", "EbulletA"),
        new("RT-F129", 54, 1055, "ClusterMine-Child", "ChildProjectiles", "Skithzar Bio Mine Child", "",
            [], [], 1000, 0, -1, 0, 0, 350000,
            125, 0, 100, 1000, 0, 44, 2500, 0, 0, 0, 2, -1, 0,
            0, 359, [48, 5000, 2000, 0, 0, 0, 0], [48, 266000, 0], "SkithzarWeapons", "SkithMiniMine"),
    ];

    private static readonly Lazy<OriginalItemReferenceResolver> Resolver = new(() => OriginalItemReferenceResolver.Load(OriginalAssets.Root!));
    private static readonly Lazy<OriginalItemCatalog> Catalog = new(() => OriginalItemCatalog.Load(OriginalAssets.Root!));

    private static void Eq<T>(T expected, T actual, string why) =>
        Assert.True(EqualityComparer<T>.Default.Equals(expected, actual), $"{why}: expected {expected}, got {actual}");

    private static void SeqEq(int[] expected, IEnumerable<int> actual, string why) =>
        Assert.True(expected.SequenceEqual(actual), $"{why}: expected [{string.Join(", ", expected)}], got [{string.Join(", ", actual)}]");

    private static void Raw(RawRecord record, int index, int expected, string why) =>
        Eq((index, expected), (record.Int(index).FieldIndex, record.Int(index).Value), why);

    [RequiresOriginalAssetsFact]
    public void AllSixRowsPinIdentityCostsLogicAndRawProjectileFields()
    {
        foreach (var p in Pins)
        {
            var why = $"{p.Feature} {p.Name}";
            var r = Resolver.Value.Resolve(p.Id);
            var item = Catalog.Value.ById(p.Id);
            var record = item.Record;
            var proj = OriginalProjectile.Of(item);

            Eq("ITM/Rogue_mp.itm", r.SourceFile, why);
            Eq(p.Row, r.RowNumber, why);
            Eq("v57", r.VersionToken, why);
            Eq(6, r.RecordType, why);
            Eq(227, r.FieldCount, why);
            Eq(227, r.Fields.Count, why);
            Eq(p.Id, r.Id, why);
            Eq(p.Name, r.Name, why);
            Eq(p.Category, r.Category, why);
            Eq(p.Description, r.Description.Trim(), why);
            Eq(p.LogicRaw, r.LogicRaw, why);
            SeqEq(p.Skills, r.SkillReferences.Select(s => s.SkillId), why);
            SeqEq(p.Percents, r.PercentReferences, why);
            if (p.Skills.Length == 0) Assert.IsType<SkillLogicEmpty>(r.Logic);
            Eq((7, p.Mass), (r.Mass.FieldIndex, r.Mass.Value), why);
            Eq((8, p.Buy), (r.Buy.FieldIndex, r.Buy.Value), why);
            Eq((15, p.Sell), (r.Sell.FieldIndex, r.Sell.Value), why);
            if (p.Sell < 0) Assert.True(r.Sell.IsNegativeSentinel, why);
            Eq((20, p.Held), (r.HeldCategory!.CategoryConstant.FieldIndex, r.HeldCategory.CategoryConstant.Value), why);
            Eq((31, p.Ammo), (r.AmmoItemRaw!.Value.FieldIndex, r.AmmoItemRaw.Value.Value), why);
            Eq((142, p.ExplodeItem), (r.ExplodeItemRaw!.Value.FieldIndex, r.ExplodeItemRaw.Value.Value), why);

            Raw(record, 36, p.Energy36, why);
            Eq(p.FireDelay, proj.FireDelay.Value, why);
            Eq(p.InheritedSpeed, proj.InheritedSpeed.Value, why);
            Eq(p.MuzzleVelocity, proj.MuzzleVelocity.Value, why);
            Raw(record, 103, p.F103, why);
            Eq(p.BounceCount, proj.BounceCount.Value, why);
            Eq(p.ProximityRadius, proj.ProximityRadius.Value, why);
            Eq(p.AliveTime, proj.AliveTime.Value, why);
            Eq(p.InactiveTime, proj.InactiveTime.Value, why);
            Eq(p.DamageMode, proj.DamageMode.Value, why);
            Raw(record, 130, p.F130, why);
            Eq(p.MaxLive, proj.MaxLivePerPlayer.Value, why);
            Eq(p.PreventPointBlank, proj.PreventPointBlank.Value, why);
            Eq(p.ExplodeItem, proj.ExplodeItem.Value, why);
            Raw(record, 97, p.F97, why);
            Raw(record, 98, p.F98, why);
            SeqEq(p.Damage151, Enumerable.Range(151, 7).Select(i => record.Int(i).Value), why);
            SeqEq(p.Damage171, Enumerable.Range(171, 3).Select(i => record.Int(i).Value), why);
            if (p.AliveTime < 0) Assert.True(proj.AliveTime.IsNegativeSentinel, why);
            if (p.InactiveTime < 0) Assert.True(proj.InactiveTime.IsNegativeSentinel, why);

            var sprite = Assert.Single(r.AssetPairs, a => a.FirstFieldIndex == 183);
            Eq((p.SpriteArchive, p.SpriteMember), (sprite.Archive, sprite.Member), why);
            Eq(p.SpriteArchive, record.Value(183).Trim(), why);
            Eq(p.SpriteMember, record.Value(184).Trim(), why);
        }
    }

    [RequiresOriginalAssetsFact]
    public void OrphanChildIdsHaveNoReverseReferences()
    {
        // No ITM field of any row names 1065, 1027 or 1055 except their own f[2]; no parent is invented.
        foreach (var id in new[] { 1065, 1027, 1055 })
            Assert.Empty(Resolver.Value.Resolve(id).ReverseReferences);
    }
}
