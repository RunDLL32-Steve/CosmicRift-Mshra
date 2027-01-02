using System.Globalization;
using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// Blind TEST for PR 264 (card 319): independent pins for RT-F145..RT-F147
/// (ids 1014, 1015, 1016) through OriginalItemReferenceResolver.
/// Expected values come from the H try expected-behavior list only.
/// </summary>
public sealed class Blind319Bybe5fc3c5
{
    private static readonly Lazy<OriginalItemReferenceResolver> Resolver =
        new(() => OriginalItemReferenceResolver.Load(OriginalAssets.Root!));

    private static OriginalItemReferences Of(int id) => Resolver.Value.Resolve(id);

    private static int F(OriginalItemReferences p, int index) =>
        int.Parse(p.Fields[index].Value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);

    private static void Common(
        OriginalItemReferences p, int row, int id, string name, string category, string description,
        int mass, int buy, int sell, bool sellSentinel, int field20)
    {
        Assert.Equal("ITM/Rogue_mp.itm", p.SourceFile);
        Assert.Equal(row, p.RowNumber);
        Assert.Equal("v57", p.VersionToken);
        Assert.Equal(6, p.RecordType);
        Assert.Equal(227, p.FieldCount);
        Assert.Equal(227, p.Fields.Count);
        Assert.Equal(227, p.NamedFields.Count + p.UnnamedFieldIndices.Count);
        Assert.Equal(id, p.Id);
        Assert.Equal(name, p.Name);
        Assert.Equal(category, p.Category);
        Assert.Equal(description, p.Description);
        Assert.Equal(7, p.Mass.FieldIndex);
        Assert.Equal(mass, p.Mass.Value);
        Assert.Equal(8, p.Buy.FieldIndex);
        Assert.Equal(buy, p.Buy.Value);
        Assert.Equal(15, p.Sell.FieldIndex);
        Assert.Equal(sell, p.Sell.Value);
        Assert.Equal(sellSentinel, p.Sell.IsNegativeSentinel);
        Assert.Equal("-1", p.Fields[13].Value);
        Assert.Equal(field20, F(p, 20));
        Assert.Null(p.ExchangeLogicCopy);
        Assert.Null(p.ExchangeTargetSkill);
        Assert.Null(p.ExchangeTargetHull);
        Assert.DoesNotContain(p.Unresolved, u => u.Kind is "SkillLogic" or "SkillId");
        Assert.Equal("44800", p.Fields[17].Value);
        Assert.Equal("1", p.Fields[18].Value);
        Assert.Equal(150, F(p, 54));
        Assert.Equal(150, F(p, 55));
        Assert.Equal(1, F(p, 86));
        Assert.Equal(1, F(p, 87));
        Assert.Equal(10000, F(p, 93));
        Assert.Equal(1000, F(p, 103));
        Assert.Equal(0, F(p, 104));
        Assert.Equal(1000, F(p, 105));
        Assert.Equal(2000, F(p, 110));
        Assert.Equal(2, F(p, 174));
    }

    private static void Distinguishing(OriginalItemReferences p, int uniform36To51, (int Index, int Value)[] rest)
    {
        for (var i = 36; i <= 51; i++)
            Assert.True(F(p, i) == uniform36To51, $"f[{i}]: expected {uniform36To51}, got {F(p, i)}");
        foreach (var (index, value) in rest)
            Assert.True(F(p, index) == value, $"f[{index}]: expected {value}, got {F(p, index)}");
    }

    private static void ChainAndEmptyCollections(OriginalItemReferences p, int id)
    {
        Assert.NotNull(p.AmmoItemRaw);
        Assert.Equal(31, p.AmmoItemRaw!.Value.FieldIndex);
        Assert.Equal(0, p.AmmoItemRaw.Value.Value);
        Assert.NotNull(p.ExplodeItemRaw);
        Assert.Equal(142, p.ExplodeItemRaw!.Value.FieldIndex);
        Assert.Equal(0, p.ExplodeItemRaw.Value.Value);
        Assert.NotNull(p.Chain);
        Assert.Equal(id, p.Chain!.Launcher.Id);
        Assert.Null(p.Chain.Ammo);
        Assert.False(p.Chain.AmmoIsSelf);
        Assert.Empty(p.Chain.Children);
        Assert.Empty(p.Chain.ChildEntries);
        Assert.NotNull(p.EventString);
        Assert.Equal("", p.EventString!.Raw);
        Assert.True(p.EventString.IsEmpty);
        Assert.Empty(p.EventString.Tokens);
        Assert.Equal("", p.Fields[147].Value);
        Assert.Empty(p.MultiItemEntries);
        Assert.Empty(p.OtherTextFields);
        Assert.Empty(p.VehicleReferences);
    }

    private static void HeldCategoryWithLimit(OriginalItemReferences p)
    {
        Assert.NotNull(p.HeldCategory);
        Assert.Equal(20, p.HeldCategory!.CategoryConstant.FieldIndex);
        Assert.Equal(6, p.HeldCategory.CategoryConstant.Value);
        Assert.NotNull(p.HeldCategory.Limit);
        Assert.Equal(6, p.HeldCategory.Limit!.CategoryId);
        Assert.Equal(2977, p.HeldCategory.Limit.LimitLine);
        Assert.Equal(1, p.HeldCategory.Limit.Limit);
        Assert.Equal(2978, p.HeldCategory.Limit.ExtendedLimitLine);
        Assert.Equal(-1, p.HeldCategory.Limit.ExtendedLimit);
    }

    private static void UnresolvedHeldPlusFiveBlo(OriginalItemReferences p)
    {
        Assert.Equal(6, p.Unresolved.Count);
        var held = p.Unresolved.Where(u => u.Kind == "HeldCategoryMapping").ToList();
        Assert.Single(held);
        Assert.Equal(20, held[0].FieldIndex);
        var blo = p.Unresolved.Where(u => u.Kind == "BloMember").ToList();
        Assert.Equal(5, blo.Count);
        Assert.Equal(new int?[] { 184, 200, 208, 216, 220 }, blo.Select(u => u.FieldIndex).Order());
    }

    private static void AssetPairs(
        OriginalItemReferences p,
        (int First, string Archive, string Member, int[] Trailing)[] expected)
    {
        Assert.Equal(11, p.AssetPairs.Count);
        Assert.Equal(expected.Length, p.AssetPairs.Count);
        for (var i = 0; i < expected.Length; i++)
        {
            var (first, archive, member, trailing) = expected[i];
            var actual = p.AssetPairs[i];
            Assert.True(actual.FirstFieldIndex == first, $"pair {i} first index: expected {first}, got {actual.FirstFieldIndex}");
            Assert.True(actual.Archive == archive, $"pair {i} archive: expected {archive}, got {actual.Archive}");
            Assert.True(actual.Member == member, $"pair {i} member: expected {member}, got {actual.Member}");
            Assert.True(actual.TrailingInts.Select(t => t.Value).SequenceEqual(trailing),
                $"pair {i} trailing: expected [{string.Join(", ", trailing)}], got [{string.Join(", ", actual.TrailingInts.Select(t => t.Value))}]");
        }
        Assert.Equal(5, p.AssetPairs.Count(a => !a.IsNone));
    }

    private static (int First, string Archive, string Member, int[] Trailing)[] SharedPairs(
        (string Archive, string Member, int[] Trailing) p183,
        (string Archive, string Member, int[] Trailing) p199,
        (string Archive, string Member, int[] Trailing) p207,
        (string Archive, string Member, int[] Trailing) p215,
        (string Archive, string Member, int[] Trailing) p219) =>
    [
        (23, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }),
        (71, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }),
        (79, "None", "None", new[] { 0, 0, 0, 0, 0, 1 }),
        (175, "None", "None", new[] { 24, 1, 0, 0, 0, 0 }),
        (183, p183.Archive, p183.Member, p183.Trailing),
        (191, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }),
        (199, p199.Archive, p199.Member, p199.Trailing),
        (207, p207.Archive, p207.Member, p207.Trailing),
        (215, p215.Archive, p215.Member, p215.Trailing),
        (219, p219.Archive, p219.Member, p219.Trailing),
        (223, "None", "None", new[] { 0, 0 }),
    ];

    // ---- 1014 DeathOrbCannon ----

    [RequiresOriginalAssetsFact]
    public void DeathOrbCannonIdentityAndCommonRawFields()
    {
        var p = Resolver.Value.Resolve(1014);
        Common(p, 74, 1014, "DeathOrbCannon", "SpecialEffects", "", 1000, 0, -1, true, 6);
    }

    [RequiresOriginalAssetsFact]
    public void DeathOrbCannonSkillLogicPercentOnly()
    {
        var p = Of(1014);
        Assert.Equal("!%1", p.LogicRaw);
        Assert.Empty(p.SkillReferences);
        Assert.Equal([1], p.PercentReferences);
        Assert.DoesNotContain(p.Unresolved, u => u.Kind is "SkillLogic" or "SkillId");
    }

    [RequiresOriginalAssetsFact]
    public void DeathOrbCannonDistinguishingRawFields()
    {
        Distinguishing(Of(1014), 0, [
            (94, 0), (97, 0), (98, 0), (101, 3500), (108, 56), (115, 0), (116, 0),
            (155, 0), (156, 0), (157, 0), (159, 150), (160, 20000), (161, 0),
            (171, 150), (172, 750000), (173, 0),
        ]);
    }

    [RequiresOriginalAssetsFact]
    public void DeathOrbCannonChainAndEmptyCollections() => ChainAndEmptyCollections(Of(1014), 1014);

    [RequiresOriginalAssetsFact]
    public void DeathOrbCannonHeldCategoryAndUnresolved()
    {
        var p = Of(1014);
        HeldCategoryWithLimit(p);
        UnresolvedHeldPlusFiveBlo(p);
    }

    [RequiresOriginalAssetsFact]
    public void DeathOrbCannonAssetPairs()
    {
        AssetPairs(Of(1014), SharedPairs(
            ("Ebombs", "EnergyBombI", new[] { 0, 0, 10, 5, 0, 0 }),
            ("Ebombs", "EBombTrail", new[] { 0, 0, 10, 5, 0, 50 }),
            ("ExplosionEffects", "bombHit1_", new[] { 0, 0, 10, 5, 0, 0 }),
            ("WeaponSounds", "ebomb1", new[] { 4, 0 }),
            ("WeaponSounds", "ebomb4", new[] { 3, 0 })));
    }

    // ---- 1015 Mega Moltor Bomb ----

    [RequiresOriginalAssetsFact]
    public void MegaMoltorBombIdentityAndCommonRawFields()
    {
        var p = Of(1015);
        Common(p, 75, 1015, "Mega Moltor Bomb", "Energy Bomb Projectors",
            "Heavy Grazi Energy Bomb. Since it requires a Moltor Energy Core to charge from this is only available to Grazi Vessels.",
            0, 7500, 5500, false, 6);
    }

    [RequiresOriginalAssetsFact]
    public void MegaMoltorBombSkillLogicSingleZapPir()
    {
        var p = Of(1015);
        Assert.Equal("9", p.LogicRaw);
        var skill = Assert.Single(p.SkillReferences);
        Assert.Equal(9, skill.SkillId);
        Assert.NotNull(skill.Hull);
        Assert.Equal("Zap'Pir", skill.Hull!.Name);
        Assert.Empty(p.PercentReferences);
        Assert.DoesNotContain(p.Unresolved, u => u.Kind is "SkillLogic" or "SkillId");
    }

    [RequiresOriginalAssetsFact]
    public void MegaMoltorBombDistinguishingRawFields()
    {
        Distinguishing(Of(1015), 450000, [
            (94, 1000), (97, 0), (98, 0), (101, 2100), (108, 56), (115, 0), (116, 0),
            (155, 150), (156, 20000), (157, 5000), (159, 0), (160, 0), (161, 0),
            (171, 150), (172, 850000), (173, 0),
        ]);
    }

    [RequiresOriginalAssetsFact]
    public void MegaMoltorBombChainAndEmptyCollections() => ChainAndEmptyCollections(Of(1015), 1015);

    [RequiresOriginalAssetsFact]
    public void MegaMoltorBombHeldCategoryAndUnresolved()
    {
        var p = Of(1015);
        HeldCategoryWithLimit(p);
        UnresolvedHeldPlusFiveBlo(p);
    }

    [RequiresOriginalAssetsFact]
    public void MegaMoltorBombAssetPairs()
    {
        AssetPairs(Of(1015), SharedPairs(
            ("GraziWeapons", "GraziMoltenBomb", new[] { 0, 0, 52, 0, -5, 25 }),
            ("Ebombs", "EBombTrail", new[] { 0, 0, 52, 0, -5, 40 }),
            ("ExplosionEffects", "DeathExplosion01_", new[] { 100, -1, 52, 0, -5, 0 }),
            ("WeaponSounds", "bomb2", new[] { 4, 0 }),
            ("WeaponSounds", "Explode1", new[] { 3, 0 })));
    }

    // ---- 1016 ClusterRocketLeftA ----

    [RequiresOriginalAssetsFact]
    public void ClusterRocketLeftAIdentityAndCommonRawFields()
    {
        var p = Of(1016);
        Common(p, 76, 1016, "ClusterRocketLeftA", "ChildProjectiles", "", 1000, 0, -1, true, 0);
    }

    [RequiresOriginalAssetsFact]
    public void ClusterRocketLeftAEmptySkillLogic()
    {
        var p = Of(1016);
        Assert.Equal("", p.LogicRaw);
        Assert.Empty(p.SkillReferences);
        Assert.Empty(p.PercentReferences);
        Assert.DoesNotContain(p.Unresolved, u => u.Kind is "SkillLogic" or "SkillId");
    }

    [RequiresOriginalAssetsFact]
    public void ClusterRocketLeftADistinguishingRawFields()
    {
        Distinguishing(Of(1016), 350000, [
            (94, -550), (97, 0), (98, -3), (101, 3200), (108, 10), (115, 20), (116, 0),
            (155, 56), (156, 4000), (157, 3000), (159, 0), (160, 0), (161, 0),
            (171, 56), (172, 300000), (173, 0),
        ]);
    }

    [RequiresOriginalAssetsFact]
    public void ClusterRocketLeftAChainAndEmptyCollections() => ChainAndEmptyCollections(Of(1016), 1016);

    [RequiresOriginalAssetsFact]
    public void ClusterRocketLeftAHeldCategoryNoLimitAndUnresolved()
    {
        var p = Of(1016);
        Assert.NotNull(p.HeldCategory);
        Assert.Equal(20, p.HeldCategory!.CategoryConstant.FieldIndex);
        Assert.Equal(0, p.HeldCategory.CategoryConstant.Value);
        Assert.Null(p.HeldCategory.Limit);
        var held = Assert.Single(p.Unresolved, u => u.Kind == "HeldCategoryMapping");
        Assert.Equal(20, held.FieldIndex);
        Assert.Contains("no CFG [HeldCategory] row has id 0", held.Reason);
        UnresolvedHeldPlusFiveBlo(p);
    }

    [RequiresOriginalAssetsFact]
    public void ClusterRocketLeftAAssetPairs()
    {
        AssetPairs(Of(1016), SharedPairs(
            ("TerranWeapons", "MissileB", new[] { 0, 0, 20, 5, 0, 0 }),
            ("ExplosionEffects", "contrail3", new[] { 0, 0, 20, -5, -5, 50 }),
            ("ExplosionEffects", "canonXplosionSm", new[] { 0, 0, 20, 0, 0, 80 }),
            ("WeaponSounds", "missile1", new[] { 4, 0 }),
            ("WeaponSounds", "Explode1", new[] { 3, 0 })));
    }

    // ---- Reverse references ----

    [RequiresOriginalAssetsFact]
    public void DeathOrbAndMegaMoltorHaveNoReverseReferences()
    {
        Assert.Empty(Of(1014).ReverseReferences);
        Assert.Empty(Of(1015).ReverseReferences);
    }

    [RequiresOriginalAssetsFact]
    public void ClusterRocketLeftASoleReverseReferenceFromRow80()
    {
        var rev = Assert.Single(Of(1016).ReverseReferences);
        Assert.Equal("ItmMultiItemEntry", rev.Kind);
        Assert.Equal("ITM/Rogue_mp.itm", rev.SourceFile);
        Assert.Equal(80, rev.Row);
        Assert.Equal(97, rev.FieldIndex);
        Assert.Equal(3003, rev.RecordId);
        Assert.Equal("Cluster Rocket Launcher", rev.RecordName);
        Assert.Equal("f[97]=1016", rev.Detail);
    }

    // ---- Edges ----

    [RequiresOriginalAssetsFact]
    public void UnknownIdThrowsAndResolverStillResolvesKnownId()
    {
        var resolver = OriginalItemReferenceResolver.Load(OriginalAssets.Root!);
        var first = resolver.Resolve(1014);
        Assert.Equal(1014, first.Id);
        Assert.Equal("!%1", first.LogicRaw);
        Assert.Throws<KeyNotFoundException>(() => resolver.Resolve(999999));
        Assert.Equal(1014, first.Id);
        Assert.Equal("!%1", first.LogicRaw);
        var again = resolver.Resolve(1014);
        Assert.Equal(1014, again.Id);
        Assert.Equal("!%1", again.LogicRaw);
        Assert.Equal(227, again.FieldCount);
        Assert.Equal(11, again.AssetPairs.Count);
    }

    [RequiresOriginalAssetsFact]
    public void RepeatedResolvesAreIndependent()
    {
        var resolver = OriginalItemReferenceResolver.Load(OriginalAssets.Root!);
        var firstMega = resolver.Resolve(1015);
        var middle = resolver.Resolve(1014);
        var secondMega = resolver.Resolve(1015);
        foreach (var mega in new[] { firstMega, secondMega })
        {
            Assert.Equal(1015, mega.Id);
            Assert.Equal("9", mega.LogicRaw);
            Assert.Single(mega.SkillReferences, s => s.SkillId == 9);
            Assert.Equal(11, mega.AssetPairs.Count);
            Assert.Equal(6, mega.HeldCategory!.CategoryConstant.Value);
        }
        Assert.Equal(1014, middle.Id);
        Assert.Equal("!%1", middle.LogicRaw);
        Assert.Equal(1015, firstMega.Id);
        Assert.Equal("9", firstMega.LogicRaw);
    }
}
