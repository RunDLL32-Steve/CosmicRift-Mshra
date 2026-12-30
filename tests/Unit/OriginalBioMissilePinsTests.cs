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
/// Reverse references are asserted exactly as returned: AmmoOf is defined for type-6 rows only, so the
/// type-8 3010 f[31]=2012 link is raw-only and yields no AmmoOf entry for 2012.
/// </summary>
public sealed class OriginalBioMissilePinsTests
{
    private static readonly Lazy<OriginalItemReferenceResolver> Resolver =
        new(() => OriginalItemReferenceResolver.Load(OriginalAssets.Root!));

    private static OriginalItemReferences Resolve(int id) => Resolver.Value.Resolve(id);

    private static bool Eval(SkillLogicNode? logic, params int[] skills) =>
        logic!.Evaluate(id => skills.Contains(id), _ => false);

    private static void AssertInt(OriginalInt actual, int index, int value, string why) =>
        Assert.True(actual.FieldIndex == index && actual.Value == value,
            $"{why}: expected f[{index}]={value}, got f[{actual.FieldIndex}]={actual.Value}");

    [RequiresOriginalAssetsFact]
    public void AllSixIdentityRowsVersionAndPricing()
    {
        (int Id, int Row, int Type, string Name, string Category, int FieldCount, int Mass, int Buy, int Sell, string Logic)[] pins =
        [
            (1059, 121, 6, "MiniBioMis-Child-Rt", "ChildProjectiles", 227, 1000, 0, -1, ""),
            (2012, 122, 4, "Bio Missiles", "Ammo-Rocket/Missile", 31, 0, 85, 65, ""),
            (3010, 123, 8, "Bio Missile Launcher", "Rocket/Missile Systems", 109, 0, 2500, 1500, "1|3|4|11"),
            (1061, 124, 6, "BioCloud-Child-LT", "ChildProjectiles", 227, 1000, 0, -1, ""),
            (1062, 125, 6, "BioCloud-Child-RT", "ChildProjectiles", 227, 1000, 0, -1, ""),
            (1063, 126, 6, "BioMissile Storm Launcher", "Rocket/Missile Systems", 227, 0, 15000, 5500, "1|3"),
        ];
        foreach (var p in pins)
        {
            var r = Resolve(p.Id);
            Assert.Equal("ITM/Rogue_mp.itm", r.SourceFile);
            Assert.Equal("v57", r.VersionToken);
            Assert.Equal(p.Row, r.RowNumber);
            Assert.Equal(p.Type, r.RecordType);
            Assert.Equal(p.Id, r.Id);
            Assert.Equal(p.Name, r.Name);
            Assert.Equal(p.Category, r.Category);
            Assert.Equal(p.FieldCount, r.FieldCount);
            Assert.Equal(p.FieldCount, r.Fields.Count);
            Assert.Equal(p.Logic, r.LogicRaw);
            AssertInt(r.Mass, 7, p.Mass, p.Name);
            AssertInt(r.Buy, 8, p.Buy, p.Name);
            AssertInt(r.Sell, 15, p.Sell, p.Name);
        }
    }

    [RequiresOriginalAssetsFact]
    public void SellSentinelOnlyForTheThreeChildren()
    {
        foreach (var id in new[] { 1059, 1061, 1062 })
        {
            var r = Resolve(id);
            Assert.True(r.Sell.IsNegativeSentinel, $"{id} sell sentinel");
            Assert.Equal("-1", r.Fields[15].Value);
            Assert.Equal(-1, r.Sell.Value);
        }
        foreach (var (id, sell) in new[] { (2012, 65), (3010, 1500), (1063, 5500) })
        {
            var r = Resolve(id);
            Assert.False(r.Sell.IsNegativeSentinel, $"{id} sell sentinel");
            Assert.Equal(sell.ToString(System.Globalization.CultureInfo.InvariantCulture), r.Fields[15].Value);
        }
    }

    [RequiresOriginalAssetsFact]
    public void EmptyLogicParsesToNoRestrictionForChildrenAndAmmo()
    {
        foreach (var id in new[] { 1059, 1061, 1062, 2012 })
        {
            var r = Resolve(id);
            Assert.Equal("", r.LogicRaw);
            Assert.IsType<SkillLogicEmpty>(r.Logic);
            Assert.Empty(r.SkillReferences);
            Assert.Empty(r.PercentReferences);
            Assert.True(Eval(r.Logic));
            Assert.True(Eval(r.Logic, 2, 8));
        }
    }

    [RequiresOriginalAssetsFact]
    public void Launcher3010LogicIsOrOfFourSkithzarSkills()
    {
        var r = Resolve(3010);
        Assert.Equal("1|3|4|11", r.LogicRaw);
        var chain = Assert.IsType<SkillLogicChain>(r.Logic);
        Assert.Equal(4, chain.Terms.Count);
        Assert.All(chain.Ops, op => Assert.Equal(SkillLogicOp.Or, op));
        Assert.Equal([1, 3, 4, 11], r.SkillReferences.Select(s => s.SkillId));
        Assert.Equal(["Skithist", "Kragath", "Mastakith", "Tarthist"], r.SkillReferences.Select(s => s.Hull!.Name));
        Assert.Empty(r.PercentReferences);
        Assert.Equal("1|3|4|11", r.Logic!.ToString());
    }

    [RequiresOriginalAssetsFact]
    public void Launcher3010LogicEvaluatesAsOr()
    {
        var logic = Resolve(3010).Logic;
        foreach (var set in new[] { new[] { 1 }, new[] { 3 }, new[] { 4 }, new[] { 11 }, new[] { 2, 3 } })
            Assert.True(Eval(logic, set), $"{{ {string.Join(", ", set)} }}");
        Assert.False(Eval(logic));
        Assert.False(Eval(logic, 2, 8, 15, 16));
    }

    [RequiresOriginalAssetsFact]
    public void StormLauncher1063LogicIsOrOfTwoSkills()
    {
        var r = Resolve(1063);
        Assert.Equal("1|3", r.LogicRaw);
        var chain = Assert.IsType<SkillLogicChain>(r.Logic);
        Assert.Equal(2, chain.Terms.Count);
        Assert.All(chain.Ops, op => Assert.Equal(SkillLogicOp.Or, op));
        Assert.Equal([1, 3], r.SkillReferences.Select(s => s.SkillId));
        Assert.Equal(["Skithist", "Kragath"], r.SkillReferences.Select(s => s.Hull!.Name));
        Assert.Empty(r.PercentReferences);
        Assert.Equal("1|3", r.Logic!.ToString());
        Assert.True(Eval(r.Logic, 1));
        Assert.True(Eval(r.Logic, 3));
        Assert.False(Eval(r.Logic));
        Assert.False(Eval(r.Logic, 4, 11));
    }

    [RequiresOriginalAssetsFact]
    public void Launcher3010HasExactlyTwoSubProjectileEntries()
    {
        var r = Resolve(3010);
        // type 8 is not a projectile-layout row: the resolver exposes no ammo/explode/chain view for it;
        // the ammo link is the raw f[31] value only.
        Assert.Null(r.Chain);
        Assert.Null(r.AmmoItemRaw);
        Assert.Null(r.ExplodeItemRaw);
        Assert.Null(r.EventString);
        Assert.Equal("2012", r.Fields[31].Value);
        Assert.Equal(2012, r.Item.Record.Int(31).Value);
        Assert.Equal(2, r.MultiItemEntries.Count);
        Assert.Equal(1058, r.MultiItemEntries[0].ItemId);
        Assert.Equal([1058, -20, 0, 0, 0, 0], r.MultiItemEntries[0].RawFields);
        Assert.Equal("MiniBioMis-Child-Left", r.MultiItemEntries[0].Item!.Name);
        Assert.Equal(1059, r.MultiItemEntries[1].ItemId);
        Assert.Equal([1059, 20, 0, 0, 0, 0], r.MultiItemEntries[1].RawFields);
        Assert.Equal("MiniBioMis-Child-Rt", r.MultiItemEntries[1].Item!.Name);
    }

    [RequiresOriginalAssetsFact]
    public void BioMissilesHaveNoReverseReferenceBecauseThe3010LinkIsRawOnly()
    {
        // As returned: AmmoOf is defined for type-6 rows only (OriginalItemReverseKinds), so the
        // type-8 3010 f[31]=2012 link is raw-only and no AmmoOf entry is returned for 2012.
        // The raw link itself is pinned in Launcher3010HasExactlyTwoSubProjectileEntries.
        var r = Resolve(2012);
        Assert.Null(r.AmmoItemRaw);
        Assert.Null(r.ExplodeItemRaw);
        Assert.Null(r.Chain);
        Assert.Empty(r.MultiItemEntries);
        Assert.Empty(r.ReverseReferences);
    }

    [RequiresOriginalAssetsFact]
    public void StormLauncherChainGoesThroughExplodeItem3012()
    {
        var r = Resolve(1063);
        AssertInt(r.AmmoItemRaw!.Value, 31, 2013, "1063 ammo");
        AssertInt(r.ExplodeItemRaw!.Value, 142, 3012, "1063 explode");
        Assert.NotNull(r.Chain);
        var chain = r.Chain!;
        Assert.NotNull(chain.Ammo);
        Assert.Equal(2013, chain.Ammo!.Id);
        Assert.Equal(128, chain.Ammo.RowNumber);
        Assert.False(chain.AmmoIsSelf);
        var child = Assert.Single(chain.Children);
        Assert.Equal(127, child.RowNumber);
        Assert.Equal(8, child.RecordType);
        Assert.Equal(3012, child.Id);
        Assert.Equal("BioStorm-Blast", child.Name);
        Assert.Equal([1059, 1062, 1066, 1058, 1061, 1064], chain.ChildEntries.Select(e => e.ItemId));
        Assert.Equal([-5, -10, -15, 5, 10, 15], chain.ChildEntries.Select(e => e.RawOffset));
    }

    [RequiresOriginalAssetsFact]
    public void FragmentsLiveOn3012NotOn1063Fields()
    {
        var entries = Resolve(3012).MultiItemEntries;
        Assert.Equal([1059, 1062, 1066, 1058, 1061, 1064], entries.Select(e => e.ItemId));
        Assert.Equal([-5, -10, -15, 5, 10, 15], entries.Select(e => e.RawOffset));
        Assert.Equal([1059, 0, 0, 0, -5, 0], entries[0].RawFields);
        Assert.Equal([1064, 0, 0, 0, 15, 0], entries[^1].RawFields);
        Assert.Empty(Resolve(1063).MultiItemEntries);
    }

    [RequiresOriginalAssetsFact]
    public void Type6ChildrenHaveNoAmmoExplodeOrEntries()
    {
        foreach (var id in new[] { 1059, 1061, 1062 })
        {
            var r = Resolve(id);
            AssertInt(r.AmmoItemRaw!.Value, 31, 0, $"{id} ammo");
            AssertInt(r.ExplodeItemRaw!.Value, 142, 0, $"{id} explode");
            Assert.NotNull(r.Chain);
            var chain = r.Chain!;
            Assert.Null(chain.Ammo);
            Assert.False(chain.AmmoIsSelf);
            Assert.Empty(chain.Children);
            Assert.Empty(chain.ChildEntries);
            Assert.True(r.EventString!.IsEmpty);
            Assert.Equal("", r.Fields[147].Value);
            Assert.Empty(r.MultiItemEntries);
        }
    }

    [RequiresOriginalAssetsFact]
    public void ChildrenAreReferencedOnlyThroughType8EntryLists()
    {
        var r1059 = Resolve(1059);
        Assert.Equal(2, r1059.ReverseReferences.Count);
        Assert.Contains(r1059.ReverseReferences, x => x.Kind == OriginalItemReverseKinds.MultiItemEntryOf &&
            x.Row == 123 && x.RecordId == 3010 && x.FieldIndex == 103 && x.Detail == "f[103]=1059");
        Assert.Contains(r1059.ReverseReferences, x => x.Kind == OriginalItemReverseKinds.MultiItemEntryOf &&
            x.Row == 127 && x.RecordId == 3012 && x.FieldIndex == 97 && x.Detail == "f[97]=1059");

        var r1061 = Assert.Single(Resolve(1061).ReverseReferences);
        Assert.Equal((OriginalItemReverseKinds.MultiItemEntryOf, 127, 3012, 121, "f[121]=1061"),
            (r1061.Kind, r1061.Row, r1061.RecordId, r1061.FieldIndex, r1061.Detail));

        var r1062 = Assert.Single(Resolve(1062).ReverseReferences);
        Assert.Equal((OriginalItemReverseKinds.MultiItemEntryOf, 127, 3012, 103, "f[103]=1062"),
            (r1062.Kind, r1062.Row, r1062.RecordId, r1062.FieldIndex, r1062.Detail));

        foreach (var id in new[] { 1059, 1061, 1062 })
            Assert.All(Resolve(id).ReverseReferences, x =>
            {
                Assert.Equal(OriginalItemReverseKinds.MultiItemEntryOf, x.Kind);
                Assert.NotEqual(1063, x.RecordId);
            });
    }

    [RequiresOriginalAssetsFact]
    public void BioStormMissilesReverseReferenceIsOnlyStormLauncher()
    {
        var r = Resolve(2013);
        Assert.Equal(128, r.RowNumber);
        Assert.Equal(4, r.RecordType);
        Assert.Equal("BioStorm Missiles", r.Name);
        Assert.Equal("Ammo-Rocket/Missile", r.Category);
        AssertInt(r.Mass, 7, 0, "2013 mass");
        AssertInt(r.Buy, 8, 90, "2013 buy");
        AssertInt(r.Sell, 15, 65, "2013 sell");
        var reverse = Assert.Single(r.ReverseReferences);
        Assert.Equal((OriginalItemReverseKinds.AmmoOf, "ITM/Rogue_mp.itm", 126, 31, 1063, "BioMissile Storm Launcher", "f[31]=2013"),
            (reverse.Kind, reverse.SourceFile, reverse.Row, reverse.FieldIndex, reverse.RecordId, reverse.RecordName, reverse.Detail));
        // The two launchers themselves are named by no other record.
        Assert.Empty(Resolve(3010).ReverseReferences);
        Assert.Empty(Resolve(1063).ReverseReferences);
    }

    [RequiresOriginalAssetsFact]
    public void HeldCategoryConstantsStayUnprovenCandidates()
    {
        foreach (var (id, constant) in new[] { (1059, 0), (2012, 0), (1061, 0), (1062, 0), (3010, 9), (1063, 9) })
        {
            var r = Resolve(id);
            Assert.NotNull(r.HeldCategory);
            var held = r.HeldCategory!;
            AssertInt(held.CategoryConstant, 20, constant, $"{id} held category");
            if (constant == 0)
                Assert.Null(held.Limit);
            else
                Assert.Equal((9, 1, -1), (held.Limit!.CategoryId, held.Limit.Limit, held.Limit.ExtendedLimit));
            Assert.Single(r.Unresolved, u => u.Kind == "HeldCategoryMapping");
        }
    }

    [RequiresOriginalAssetsFact]
    public void UnknownIdThrowsAndLeavesResolverUnchanged()
    {
        Assert.Throws<KeyNotFoundException>(() => Resolver.Value.Resolve(99999));
        var r = Resolve(1059);
        Assert.Equal(121, r.RowNumber);
        Assert.Equal(6, r.RecordType);
        Assert.Equal("MiniBioMis-Child-Rt", r.Name);
        Assert.Equal(1000, r.Mass.Value);
    }

    [RequiresOriginalAssetsFact]
    public void RepeatedResolutionIsIdentical()
    {
        var first3010 = Resolve(3010).MultiItemEntries;
        var second3010 = Resolve(3010).MultiItemEntries;
        Assert.Equal(2, first3010.Count);
        Assert.Equal(first3010.Select(e => (e.ItemId, e.RawOffset)), second3010.Select(e => (e.ItemId, e.RawOffset)));

        var first1063 = Resolve(1063);
        var second1063 = Resolve(1063);
        Assert.Equal(6, first1063.Chain!.ChildEntries.Count);
        Assert.Equal(first1063.Chain.ChildEntries.Select(e => (e.ItemId, e.RawOffset)),
            second1063.Chain!.ChildEntries.Select(e => (e.ItemId, e.RawOffset)));
        Assert.Equal(first1063.Chain.Children.Select(c => c.Id), second1063.Chain.Children.Select(c => c.Id));
        Assert.Empty(first1063.MultiItemEntries);
        Assert.Empty(second1063.MultiItemEntries);
    }

    [Fact]
    public void PlanDRecordsVerifiedAndUnresolved()
    {
        var root = OriginalAssets.RepoRoot() ?? throw new InvalidOperationException("Repository root not found.");
        var path = Path.Combine(root, "shared", "RogueTrader.OriginalData", "plan.d", "rt-f191-f196.md");
        Assert.True(File.Exists(path), path);
        var text = File.ReadAllText(path);
        Assert.Contains("RT-F191", text);
        Assert.Contains("RT-F196", text);
        foreach (var record in new[] { "121/1059", "122/2012", "123/3010", "124/1061", "125/1062", "126/1063" })
            Assert.Contains(record, text);
        Assert.Contains("sell -1", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("unresolved", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("f[142]", text);
        Assert.Contains("3012", text);
        Assert.True(text.Contains("stay OPEN", StringComparison.OrdinalIgnoreCase) ||
                    text.Contains("stay unticked", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain("gameplay parity", text, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("firing parity", text, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void TrackerBoxesStayUnchecked()
    {
        var root = OriginalAssets.RepoRoot() ?? throw new InvalidOperationException("Repository root not found.");
        var catalog = File.ReadAllLines(Path.Combine(root, "docs", "original-research", "FEATURE_CATALOG.md"));
        var checklist = File.ReadAllLines(Path.Combine(root, "docs", "original-research", "FEATURE_MASTER_CHECKLIST.md"));
        var plan = File.ReadAllLines(Path.Combine(root, "ROGUE_TRADER_2_PLAN.md"));
        foreach (var feature in new[] { "RT-F191", "RT-F192", "RT-F193", "RT-F194", "RT-F195", "RT-F196" })
        {
            var catalogLine = Assert.Single(catalog, l => l.Contains(feature, StringComparison.Ordinal));
            Assert.Contains("[ ]", catalogLine);
            Assert.DoesNotContain("[x]", catalogLine, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("V, operational interpretation pending", catalogLine);
            foreach (var lines in new[] { checklist, plan })
            {
                var line = Assert.Single(lines, l => l.Contains(feature, StringComparison.Ordinal));
                Assert.Contains("[ ]", line);
                Assert.DoesNotContain("[x]", line, StringComparison.OrdinalIgnoreCase);
            }
        }
    }
}
