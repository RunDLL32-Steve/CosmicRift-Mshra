using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// RT-F191-RT-F196 pin only: the bio-missile family, resolved through the existing unmodified
/// <see cref="OriginalItemReferenceResolver"/>: 1059 MiniBioMis-Child-Rt (row 121), 2012 Bio Missiles (row 122),
/// 3010 Bio Missile Launcher (row 123), 1061 BioCloud-Child-LT (row 124), 1062 BioCloud-Child-RT (row 125),
/// 1063 BioMissile Storm Launcher (row 126), all ITM/Rogue_mp.itm v57. Raw identity and references only:
/// no firing, damage, curve, blast, ammo-consumption, shop or AI behaviour is asserted, and the sell -1
/// sentinel, f[31]/f[142] semantics and the skill-logic evaluator semantics are not interpreted beyond
/// the parse/evaluate behaviour already established for RT-F034. Asset tests are Skipped without assets.
/// </summary>
public sealed class OriginalBioMissilePinsTests
{
    private static readonly Lazy<OriginalItemReferenceResolver> Resolver = new(() => OriginalItemReferenceResolver.Load(OriginalAssets.Root!));

    private static OriginalItemReferences Of(int id) => Resolver.Value.Resolve(id);

    private static void Eq<T>(T expected, T actual, string why) =>
        Assert.True(EqualityComparer<T>.Default.Equals(expected, actual), $"{why}: expected {expected}, got {actual}");

    // featureId, itemId, row, type, fieldCount, name, category, f[5] logic verbatim, mass f[7], buy f[8], sell f[15]
    private static readonly (string Feature, int Id, int Row, int Type, int Fields, string Name, string Category, string Logic, int Mass, int Buy, int Sell)[] Pins =
    [
        ("RT-F191", 1059, 121, 6, 227, "MiniBioMis-Child-Rt", "ChildProjectiles", "", 1000, 0, -1),
        ("RT-F192", 2012, 122, 4, 31, "Bio Missiles", "Ammo-Rocket/Missile", "", 0, 85, 65),
        ("RT-F193", 3010, 123, 8, 109, "Bio Missile Launcher", "Rocket/Missile Systems", "1|3|4|11", 0, 2500, 1500),
        ("RT-F194", 1061, 124, 6, 227, "BioCloud-Child-LT", "ChildProjectiles", "", 1000, 0, -1),
        ("RT-F195", 1062, 125, 6, 227, "BioCloud-Child-RT", "ChildProjectiles", "", 1000, 0, -1),
        ("RT-F196", 1063, 126, 6, 227, "BioMissile Storm Launcher", "Rocket/Missile Systems", "1|3", 0, 15000, 5500),
    ];

    [RequiresOriginalAssetsFact]
    public void EachRecordPinsIdentityAndCosts()
    {
        foreach (var (feature, id, row, type, fields, name, category, logic, mass, buy, sell) in Pins)
        {
            var r = Of(id);
            var why = $"{feature} {name}";
            Assert.Equal("ITM/Rogue_mp.itm", r.SourceFile);
            Eq(row, r.RowNumber, why);
            Eq("v57", r.VersionToken, why);
            Eq(type, r.RecordType, why);
            Eq(fields, r.FieldCount, why);
            Eq(fields, r.Fields.Count, why);
            Eq(id, r.Id, why);
            Eq(name, r.Name, why);
            Eq(category, r.Category, why);
            Eq(logic, r.LogicRaw, why);
            Eq((7, mass), (r.Mass.FieldIndex, r.Mass.Value), why);
            Eq((8, buy), (r.Buy.FieldIndex, r.Buy.Value), why);
            Eq((15, sell), (r.Sell.FieldIndex, r.Sell.Value), why);
            // sell -1 stays raw and flagged; its native meaning is NOT established here
            Eq(sell < 0, r.Sell.IsNegativeSentinel, why);
        }
    }

    [RequiresOriginalAssetsFact]
    public void Type8Launcher3010Lists1058And1059AndCarriesRawAmmo2012()
    {
        var r = Of(3010);
        // type 8 is not a projectile-layout row: the resolver exposes no ammo/explode/chain view for it
        Assert.Null(r.AmmoItemRaw);
        Assert.Null(r.ExplodeItemRaw);
        Assert.Null(r.Chain);
        Assert.Null(r.EventString);
        // the ammo link is the raw f[31] value only
        Assert.Equal("2012", r.Fields[31].Value);
        Assert.Equal(2012, r.Item.Record.Int(31).Value);
        // f[97] sixes: 1058 at f[97], 1059 at f[103] (id, deltaX, deltaY, deltaZ, deltaAngle, multiLinkMode raw)
        Assert.Equal(2, r.MultiItemEntries.Count);
        (int[] Raw, string Name)[] expectedEntries =
        [
            ([1058, -20, 0, 0, 0, 0], "MiniBioMis-Child-Left"),
            ([1059, 20, 0, 0, 0, 0], "MiniBioMis-Child-Rt"),
        ];
        Assert.Equal(expectedEntries, r.MultiItemEntries.Select(e => (e.RawFields.ToArray(), e.Item!.Name)));
        Assert.Equal([1058, 1059], r.MultiItemEntries.Select(e => e.ItemId));
    }

    [RequiresOriginalAssetsFact]
    public void Type6ChildrenKeepAmmoAndExplodeRawZeroWithEmptyChain()
    {
        foreach (var id in new[] { 1059, 1061, 1062 })
        {
            var r = Of(id);
            Assert.Equal((31, 0), (r.AmmoItemRaw!.Value.FieldIndex, r.AmmoItemRaw.Value.Value));
            Assert.Equal((142, 0), (r.ExplodeItemRaw!.Value.FieldIndex, r.ExplodeItemRaw.Value.Value));
            Assert.NotNull(r.Chain);
            Assert.Null(r.Chain!.Ammo);
            Assert.False(r.Chain.AmmoIsSelf);
            Assert.Empty(r.Chain.Children);
            Assert.Empty(r.Chain.ChildEntries);
            Assert.Empty(r.MultiItemEntries);
            Assert.True(r.EventString!.IsEmpty);
            Assert.Equal("", r.Fields[147].Value);
        }
    }

    [RequiresOriginalAssetsFact]
    public void StormLauncher1063Ammo2013Explode3012AndExplodeEntriesMatchDerivedFragments()
    {
        var r = Of(1063);
        Assert.Equal((31, 2013), (r.AmmoItemRaw!.Value.FieldIndex, r.AmmoItemRaw.Value.Value));
        Assert.Equal((142, 3012), (r.ExplodeItemRaw!.Value.FieldIndex, r.ExplodeItemRaw.Value.Value));
        Assert.NotNull(r.Chain);
        Assert.Equal(2013, r.Chain!.Ammo!.Id);
        Assert.Equal("BioStorm Missiles", r.Chain.Ammo.Name); // exact casing, ITM/Rogue_mp.itm id 2013
        Assert.False(r.Chain.AmmoIsSelf);
        Assert.Equal([3012], r.Chain.Children.Select(c => c.Id));
        // f[142] is the single explode item 3012; the fragments live on 3012's f[97] entry list, exposed
        // as Chain.ChildEntries and as Resolve(3012).MultiItemEntries, in the derived JSON order
        int[][] expectedRaw =
        [
            [1059, 0, 0, 0, -5, 0],
            [1062, 0, 0, 0, -10, 0],
            [1066, 0, 0, 0, -15, 0],
            [1058, 0, 0, 0, 5, 0],
            [1061, 0, 0, 0, 10, 0],
            [1064, 0, 0, 0, 15, 0],
        ];
        Assert.Equal(expectedRaw, r.Chain.ChildEntries.Select(e => e.RawFields.ToArray()));
        Assert.Equal([1059, 1062, 1066, 1058, 1061, 1064], r.Chain.ChildEntries.Select(e => e.ItemId));
        var blast = Of(3012);
        Assert.Equal((127, 8), (blast.RowNumber, blast.RecordType));
        Assert.Equal(expectedRaw, blast.MultiItemEntries.Select(e => e.RawFields.ToArray()));
        Assert.Equal([1059, 1062, 1066, 1058, 1061, 1064], blast.MultiItemEntries.Select(e => e.ItemId));
        Assert.True(r.EventString!.IsEmpty);
    }

    [RequiresOriginalAssetsFact]
    public void Ammo2012HasNoProjectileViewAndItsReverseReferencesAreAsReturned()
    {
        var r = Of(2012);
        Assert.Null(r.AmmoItemRaw);
        Assert.Null(r.ExplodeItemRaw);
        Assert.Null(r.Chain);
        Assert.Empty(r.MultiItemEntries);
        // The resolver's reverse scan counts only type-6 f[31]/f[142] references and type-8 entry
        // references (plus hull drops and event names); the type-8 3010 f[31] ammo link is raw-only,
        // so no AmmoOf entry is returned for 2012. Asserted exactly as returned.
        Assert.Empty(r.ReverseReferences);
    }

    [RequiresOriginalAssetsFact]
    public void ReverseReferencesForChildrenAndAmmoAndExplodeItems()
    {
        // 1059 is listed by both type-8 rows: 3010 at f[103] and 3012 at f[97]
        Assert.Equal(
            [(OriginalItemReverseKinds.MultiItemEntryOf, 123, 97 + 6, 3010, "Bio Missile Launcher"),
             (OriginalItemReverseKinds.MultiItemEntryOf, 127, 97, 3012, "BioStorm-Blast")],
            Of(1059).ReverseReferences.Select(r => (r.Kind, r.Row, r.FieldIndex!.Value, r.RecordId!.Value, r.RecordName)));
        // 1061 and 1062 are listed only by the explode item 3012 (f[121] and f[103]); not by 1063 directly
        Assert.Equal(
            [(OriginalItemReverseKinds.MultiItemEntryOf, 127, 121, 3012, "BioStorm-Blast")],
            Of(1061).ReverseReferences.Select(r => (r.Kind, r.Row, r.FieldIndex!.Value, r.RecordId!.Value, r.RecordName)));
        Assert.Equal(
            [(OriginalItemReverseKinds.MultiItemEntryOf, 127, 103, 3012, "BioStorm-Blast")],
            Of(1062).ReverseReferences.Select(r => (r.Kind, r.Row, r.FieldIndex!.Value, r.RecordId!.Value, r.RecordName)));
        // supporting links as returned: 1063 is the type-6 row whose f[31] is 2013 and whose f[142] is 3012
        Assert.Contains(Of(2013).ReverseReferences,
            r => r.Kind == OriginalItemReverseKinds.AmmoOf && r.Row == 126 && r.RecordId == 1063 && r.FieldIndex == 31);
        Assert.Contains(Of(3012).ReverseReferences,
            r => r.Kind == OriginalItemReverseKinds.ExplodeChildOf && r.Row == 126 && r.RecordId == 1063 && r.FieldIndex == 142);
        // no other row names the launchers themselves
        Assert.Empty(Of(3010).ReverseReferences);
        Assert.Empty(Of(1063).ReverseReferences);
    }

    [RequiresOriginalAssetsFact]
    public void SkillLogicParsesAsOrOfListedSkillsAndEmptyAsNoRestriction()
    {
        var launcher = Of(3010);
        Assert.Equal([1, 3, 4, 11], launcher.SkillReferences.Select(s => s.SkillId));
        Assert.Equal(["Skithist", "Kragath", "Mastakith", "Tarthist"], launcher.SkillReferences.Select(s => s.Hull!.Name));
        Assert.Empty(launcher.PercentReferences);
        Assert.IsType<SkillLogicChain>(launcher.Logic);
        foreach (var skill in new[] { 1, 3, 4, 11 })
            Assert.True(launcher.Logic!.Evaluate(skills => skills == skill, _ => false));
        foreach (var skill in new[] { 2, 5, 15 })
            Assert.False(launcher.Logic!.Evaluate(skills => skills == skill, _ => false));
        Assert.False(launcher.Logic!.Evaluate(_ => false, _ => false));

        var storm = Of(1063);
        Assert.Equal([1, 3], storm.SkillReferences.Select(s => s.SkillId));
        Assert.Equal(["Skithist", "Kragath"], storm.SkillReferences.Select(s => s.Hull!.Name));
        Assert.Empty(storm.PercentReferences);
        Assert.IsType<SkillLogicChain>(storm.Logic);
        foreach (var skill in new[] { 1, 3 })
            Assert.True(storm.Logic!.Evaluate(skills => skills == skill, _ => false));
        foreach (var skill in new[] { 4, 11 })
            Assert.False(storm.Logic!.Evaluate(skills => skills == skill, _ => false));
        Assert.False(storm.Logic!.Evaluate(_ => false, _ => false));

        foreach (var id in new[] { 1059, 2012, 1061, 1062 })
        {
            var r = Of(id);
            Assert.IsType<SkillLogicEmpty>(r.Logic);
            Assert.Empty(r.SkillReferences);
            Assert.Empty(r.PercentReferences);
            Assert.True(r.Logic!.Evaluate(_ => false, _ => false));
        }
    }
}
