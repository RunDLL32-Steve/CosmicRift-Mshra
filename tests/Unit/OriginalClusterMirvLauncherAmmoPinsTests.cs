using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// RT-F151–RT-F153 data/reference pin only: Cluster Rocket Launcher (id 3003, row 80),
/// Cluster Rockets (id 2001, row 81) and MIRV Missiles (id 2002, row 82), resolved through the
/// existing unmodified <see cref="OriginalItemReferenceResolver"/>. Raw values are asserted
/// exactly as stored; no field meaning is interpreted, no BLO archive is read and no firing,
/// damage, shop or persistence behaviour is asserted. Asset tests are Skipped without the
/// pinned original assets.
/// </summary>
public sealed class OriginalClusterMirvLauncherAmmoPinsTests
{
    private static readonly Lazy<OriginalItemReferenceResolver> Resolver =
        new(() => OriginalItemReferenceResolver.Load(OriginalAssets.Root!));

    private static OriginalItemReferences Resolve(int id) => Resolver.Value.Resolve(id);

    private static void AssertInt(OriginalInt actual, int index, int value, string why) =>
        Assert.True(actual.FieldIndex == index && actual.Value == value,
            $"{why}: expected f[{index}]={value}, got f[{actual.FieldIndex}]={actual.Value}");

    private static void AssertRawInt(OriginalItemReferences r, int index, int value, string why) =>
        Assert.True(int.Parse(r.Fields[index].Value) == value,
            $"{why}: expected f[{index}]={value}, got '{r.Fields[index].Value}'");

    private static void AssertIdentity(int id, int row, int type, string name, string category,
        int fieldCount, int mass, int buy, int sell, string description)
    {
        var r = Resolve(id);
        Assert.Equal("ITM/Rogue_mp.itm", r.SourceFile);
        Assert.Equal(row, r.RowNumber);
        Assert.Equal("v57", r.VersionToken);
        Assert.Equal(type, r.RecordType);
        Assert.Equal(fieldCount, r.FieldCount);
        Assert.Equal(fieldCount, r.Fields.Count);
        Assert.Equal(id, r.Id);
        Assert.Equal(name, r.Name);
        Assert.Equal(category, r.Category);
        Assert.Equal(description, r.Description);
        Assert.Equal("", r.LogicRaw);
        AssertInt(r.Mass, 7, mass, name);
        AssertInt(r.Buy, 8, buy, name);
        AssertInt(r.Sell, 15, sell, name);
    }

    [RequiresOriginalAssetsFact]
    public void Row80ClusterRocketLauncherIdentity()
    {
        AssertIdentity(3003, 80, 8, "Cluster Rocket Launcher", "Rocket/Missile Systems",
            121, 0, 4000, 1500,
            "Launch system designed to fire Cluster Rockets. These rockets are fired in small volleys.");
    }

    [RequiresOriginalAssetsFact]
    public void Row81ClusterRocketsIdentity()
    {
        AssertIdentity(2001, 81, 4, "Cluster Rockets", "Ammo-Rocket/Missile",
            31, 0, 60, 40, "Rockets for the Cluster Rocket Launcher");
    }

    [RequiresOriginalAssetsFact]
    public void Row82MirvMissilesIdentity()
    {
        AssertIdentity(2002, 82, 4, "MIRV Missiles", "Ammo-Rocket/Missile",
            31, 0, 85, 85, "Missiles for the MIRV Missile Launcher.");
    }

    [RequiresOriginalAssetsFact]
    public void AllThreeShareCommonReferenceShape()
    {
        foreach (var (id, row, f13) in new[] { (3003, 80, "-1"), (2001, 81, "-15"), (2002, 82, "-4") })
        {
            var r = Resolve(id);
            Assert.Equal(row, r.RowNumber);
            Assert.Equal("ITM/Rogue_mp.itm", r.SourceFile);
            Assert.Equal("v57", r.VersionToken);
            Assert.Equal("44800", r.Fields[17].Value);
            Assert.Equal("1", r.Fields[18].Value);
            Assert.Equal(f13, r.Fields[13].Value);
            Assert.Equal("", r.LogicRaw);
            Assert.IsType<SkillLogicEmpty>(r.Logic);
            Assert.Empty(r.SkillReferences);
            Assert.Empty(r.PercentReferences);
            Assert.Null(r.ExchangeLogicCopy);
            Assert.Null(r.ExchangeTargetSkill);
            Assert.Null(r.ExchangeTargetHull);
            Assert.Null(r.Chain);
            Assert.Null(r.AmmoItemRaw);
            Assert.Null(r.ExplodeItemRaw);
            Assert.Null(r.EventString);
            Assert.Empty(r.VehicleReferences);
        }
    }

    [RequiresOriginalAssetsFact]
    public void SellIsNotNegativeSentinelForAnyRow()
    {
        foreach (var (id, sell) in new[] { (3003, 1500), (2001, 40), (2002, 85) })
        {
            var r = Resolve(id);
            Assert.False(r.Sell.IsNegativeSentinel, $"{id} sell sentinel");
            Assert.Equal(sell, r.Sell.Value);
            Assert.Equal(sell.ToString(System.Globalization.CultureInfo.InvariantCulture), r.Fields[15].Value);
        }
    }

    [RequiresOriginalAssetsFact]
    public void Row80RawFieldsAndMultiItemEntriesAreExact()
    {
        var r = Resolve(3003);
        AssertRawInt(r, 31, 2001, "3003");
        AssertRawInt(r, 32, 1, "3003");
        AssertRawInt(r, 33, 0, "3003");
        AssertRawInt(r, 36, 0, "3003");
        AssertRawInt(r, 54, 150, "3003");
        Assert.Equal(4, r.MultiItemEntries.Count);
        Assert.Equal(
            new[]
            {
                new[] { 1016, 20, 0, 0, 0, 0 },
                new[] { 1021, 10, 0, 0, 0, 0 },
                new[] { 1022, -20, 0, 0, 0, 0 },
                new[] { 1023, -10, 0, 0, 0, 0 },
            },
            r.MultiItemEntries.Select(e => e.RawFields.ToArray()));
        Assert.Equal([1016, 1021, 1022, 1023], r.MultiItemEntries.Select(e => e.ItemId));
        Assert.Equal([20, 10, -20, -10], r.MultiItemEntries.Select(e => e.DeltaX));
        Assert.All(r.MultiItemEntries, e => Assert.NotNull(e.Item));
    }

    [RequiresOriginalAssetsFact]
    public void AmmoRowsHaveNoMultiItemEntries()
    {
        Assert.Empty(Resolve(2001).MultiItemEntries);
        Assert.Empty(Resolve(2002).MultiItemEntries);
    }

    [RequiresOriginalAssetsFact]
    public void HeldCategoryCandidatesAreRawOnly()
    {
        var launcher = Resolve(3003).HeldCategory!;
        AssertInt(launcher.CategoryConstant, 20, 9, "3003 held category");
        Assert.Equal((9, 2983, 1, 2984, -1),
            (launcher.Limit!.CategoryId, launcher.Limit.LimitLine, launcher.Limit.Limit,
                launcher.Limit.ExtendedLimitLine, launcher.Limit.ExtendedLimit));
        foreach (var id in new[] { 2001, 2002 })
        {
            var held = Resolve(id).HeldCategory!;
            AssertInt(held.CategoryConstant, 20, 0, $"{id} held category");
            Assert.Null(held.Limit);
        }
    }

    [RequiresOriginalAssetsFact]
    public void UnresolvedEntriesAreExactlyHeldCategoryAndOneBloMember()
    {
        Assert.Equal(
            new[] { ("HeldCategoryMapping", (int?)20, "9"), ("BloMember", (int?)94, "WeaponSounds,missile2") },
            Resolve(3003).Unresolved.Select(u => (u.Kind, u.FieldIndex, u.Raw)));
        foreach (var id in new[] { 2001, 2002 })
            Assert.Equal(
                new[] { ("HeldCategoryMapping", (int?)20, "0") },
                Resolve(id).Unresolved.Select(u => (u.Kind, u.FieldIndex, u.Raw)));
    }

    [RequiresOriginalAssetsFact]
    public void NoSkillLogicOrSkillIdUnresolvedEntries()
    {
        foreach (var id in new[] { 3003, 2001, 2002 })
            Assert.DoesNotContain(Resolve(id).Unresolved,
                u => u.Kind is "SkillLogic" or "SkillId");
    }

    [RequiresOriginalAssetsFact]
    public void NamedAndUnnamedFieldCountsCoverEveryField()
    {
        foreach (var (id, named, unnamed) in new[] { (3003, 63, 58), (2001, 19, 12), (2002, 19, 12) })
        {
            var r = Resolve(id);
            Assert.Equal(named, r.NamedFields.Count);
            Assert.Equal(unnamed, r.UnnamedFieldIndices.Count);
            Assert.Equal(r.FieldCount, r.NamedFields.Count + r.UnnamedFieldIndices.Count);
            Assert.Equal(r.FieldCount, r.Fields.Count);
        }
    }

    [RequiresOriginalAssetsFact]
    public void AssetPairsAreExactlyAsStored()
    {
        Assert.Equal(
            new[]
            {
                (23, "None", "None", "0, 0, 0, 0, 0, 0"),
                (71, "None", "None", "0, 0, 0, 0, 0, 0"),
                (79, "None", "None", "0, 0, 0, 0, 0, 1"),
                (93, "WeaponSounds", "missile2", "0, 0, 1016, 20, 0, 0"),
            },
            Resolve(3003).AssetPairs.Select(a => (a.FirstFieldIndex, a.Archive, a.Member,
                string.Join(", ", a.TrailingInts.Select(t => t.Value)))));
        foreach (var id in new[] { 2001, 2002 })
            Assert.Equal(
                new[] { (23, "None", "None", "0, 0, 0, 0, 0, 0") },
                Resolve(id).AssetPairs.Select(a => (a.FirstFieldIndex, a.Archive, a.Member,
                    string.Join(", ", a.TrailingInts.Select(t => t.Value)))));
    }

    [RequiresOriginalAssetsFact]
    public void EveryNonNoneAssetPairHasExactlyOneBloMemberUnresolvedEntry()
    {
        foreach (var id in new[] { 3003, 2001, 2002 })
        {
            var r = Resolve(id);
            foreach (var pair in r.AssetPairs)
            {
                if (pair.IsNone)
                    continue;
                Assert.Single(r.Unresolved, u => u.Kind == "BloMember" &&
                    u.FieldIndex == pair.FirstFieldIndex + 1 && u.Raw == $"{pair.Archive},{pair.Member}");
            }
            Assert.Equal(r.AssetPairs.Count(a => !a.IsNone),
                r.Unresolved.Count(u => u.Kind == "BloMember"));
        }
        Assert.Single(Resolve(3003).AssetPairs, a => !a.IsNone);
        Assert.All(Resolve(2001).AssetPairs, a => Assert.True(a.IsNone));
        Assert.All(Resolve(2002).AssetPairs, a => Assert.True(a.IsNone));
    }

    [RequiresOriginalAssetsFact]
    public void ReverseReferencesAreExactlyAsReturned()
    {
        Assert.Empty(Resolve(3003).ReverseReferences);
        Assert.Empty(Resolve(2001).ReverseReferences);
        var reverse = Assert.Single(Resolve(2002).ReverseReferences);
        Assert.Equal((OriginalItemReverseKinds.AmmoOf, "ITM/Rogue_mp.itm", 6, (int?)31, (int?)1047,
                "MIRV Missile Launcher", "f[31]=2002"),
            (reverse.Kind, reverse.SourceFile, reverse.Row, reverse.FieldIndex, reverse.RecordId,
                reverse.RecordName, reverse.Detail));
    }

    [RequiresOriginalAssetsFact]
    public void AllThreeRowsResolveThroughTheAssetGatedResolver()
    {
        Assert.Equal([3003, 2001, 2002], new[] { 3003, 2001, 2002 }.Select(Resolve).Select(r => r.Id));
    }

    [RequiresOriginalAssetsFact]
    public void UnknownAndOutOfRangeIdsThrowAndResolverStillResolves()
    {
        Assert.Throws<KeyNotFoundException>(() => Resolver.Value.Resolve(99999));
        Assert.Throws<KeyNotFoundException>(() => Resolver.Value.Resolve(0));
        Assert.Throws<KeyNotFoundException>(() => Resolver.Value.Resolve(-1));
        Assert.Equal(80, Resolve(3003).RowNumber);
        Assert.Equal(81, Resolve(2001).RowNumber);
        Assert.Equal(82, Resolve(2002).RowNumber);
    }

    [RequiresOriginalAssetsFact]
    public void NoDuplicateIdsEntriesPairsOrUnresolvedKeys()
    {
        var ids = new[] { 3003, 2001, 2002 }.Select(Resolve).Select(r => r.Id).ToArray();
        Assert.Equal(ids.Length, ids.Distinct().Count());
        var entries = Resolve(3003).MultiItemEntries;
        Assert.Equal(entries.Count, entries.Select(e => e.ItemId).Distinct().Count());
        foreach (var id in new[] { 3003, 2001, 2002 })
        {
            var r = Resolve(id);
            Assert.Equal(r.AssetPairs.Count, r.AssetPairs.Select(a => a.FirstFieldIndex).Distinct().Count());
            Assert.Equal(r.Unresolved.Count,
                r.Unresolved.Select(u => (u.Kind, u.FieldIndex, u.Raw)).Distinct().Count());
        }
    }

    [RequiresOriginalAssetsFact]
    public void RepeatedResolutionIsIdentical()
    {
        foreach (var id in new[] { 3003, 2001, 2002 })
        {
            var first = Resolve(id);
            var second = Resolver.Value.Resolve(id);
            var reloaded = OriginalItemReferenceResolver.Load(OriginalAssets.Root!).Resolve(id);
            foreach (var other in new[] { second, reloaded })
            {
                Assert.Equal((first.SourceFile, first.RowNumber, first.VersionToken, first.RecordType,
                    first.FieldCount, first.Id, first.Name, first.Category, first.Description, first.LogicRaw),
                    (other.SourceFile, other.RowNumber, other.VersionToken, other.RecordType,
                        other.FieldCount, other.Id, other.Name, other.Category, other.Description, other.LogicRaw));
                Assert.Equal(first.Fields.Select(f => f.Value), other.Fields.Select(f => f.Value));
                Assert.Equal(first.MultiItemEntries.Select(e => (e.ItemId, e.RawFields.ToArray())),
                    other.MultiItemEntries.Select(e => (e.ItemId, e.RawFields.ToArray())));
                Assert.Equal(first.AssetPairs.Select(a => (a.FirstFieldIndex, a.Archive, a.Member,
                        string.Join(", ", a.TrailingInts.Select(t => t.Value)))),
                    other.AssetPairs.Select(a => (a.FirstFieldIndex, a.Archive, a.Member,
                        string.Join(", ", a.TrailingInts.Select(t => t.Value)))));
                Assert.Equal(first.Unresolved.Select(u => (u.Kind, u.FieldIndex, u.Raw)),
                    other.Unresolved.Select(u => (u.Kind, u.FieldIndex, u.Raw)));
                Assert.Equal(first.ReverseReferences.Select(x => (x.Kind, x.SourceFile, x.Row, x.FieldIndex,
                        x.RecordId, x.RecordName, x.Detail)),
                    other.ReverseReferences.Select(x => (x.Kind, x.SourceFile, x.Row, x.FieldIndex,
                        x.RecordId, x.RecordName, x.Detail)));
            }
        }
    }

    [Fact]
    public void PlanDRecordsVerifiedAndUnresolved()
    {
        var root = OriginalAssets.RepoRoot() ?? throw new InvalidOperationException("Repository root not found.");
        var path = Path.Combine(root, "shared", "RogueTrader.OriginalData", "plan.d", "rt-f151-f153.md");
        Assert.True(File.Exists(path), path);
        var text = File.ReadAllText(path);
        Assert.Contains("RT-F151", text);
        Assert.Contains("RT-F152", text);
        Assert.Contains("RT-F153", text);
        foreach (var record in new[] { "80/3003", "81/2001", "82/2002" })
            Assert.Contains(record, text);
        Assert.Contains("unresolved", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("HeldCategoryMapping", text);
        Assert.Contains("BloMember", text);
        Assert.Contains("WeaponSounds,missile2", text);
        Assert.True(text.Contains("stay OPEN", StringComparison.OrdinalIgnoreCase) ||
                    text.Contains("stay unticked", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public void TrackerBoxesStayUnchecked()
    {
        var root = OriginalAssets.RepoRoot() ?? throw new InvalidOperationException("Repository root not found.");
        var catalog = File.ReadAllLines(Path.Combine(root, "docs", "original-research", "FEATURE_CATALOG.md"));
        var checklist = File.ReadAllLines(Path.Combine(root, "docs", "original-research", "FEATURE_MASTER_CHECKLIST.md"));
        var plan = File.ReadAllLines(Path.Combine(root, "ROGUE_TRADER_2_PLAN.md"));
        foreach (var feature in new[] { "RT-F151", "RT-F152", "RT-F153" })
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
