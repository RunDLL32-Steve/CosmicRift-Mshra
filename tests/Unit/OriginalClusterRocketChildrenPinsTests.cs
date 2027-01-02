using System.Reflection;
using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// RT-F148-RT-F150 data/reference pins for ClusterRocketLeftB (id 1021, ITM/Rogue_mp.itm row 77),
/// ClusterRocketRightA (id 1022, row 78) and ClusterRocketRightB (id 1023, row 79), resolved through the
/// existing unmodified <see cref="OriginalItemReferenceResolver"/>. Raw values only: no firing, spawning,
/// damage, collision, lifetime, movement, presentation, shop, trade, cargo or persistence behaviour is
/// asserted, and no field meaning or unit is interpreted (empty f[5], held-category mapping, buy/sell
/// 0/-1, f[13], f[94]/f[101]/f[110]/f[142]/f[156]/f[157]/f[172] and the asset-pair tuple meaning stay
/// observed/unresolved). No BLO archive or member is read. Tests are Skipped without the pinned assets.
/// </summary>
public sealed class OriginalClusterRocketChildrenPinsTests
{
    private static readonly Lazy<OriginalItemReferenceResolver> Resolver =
        new(() => OriginalItemReferenceResolver.Load(OriginalAssets.Root!));

    private static OriginalItemReferences Resolve(int id) => Resolver.Value.Resolve(id);

    private static int Raw(OriginalItemReferences r, int index) => int.Parse(r.Fields[index].Value);

    private static void AssertInt(OriginalInt actual, int index, int value, string why) =>
        Assert.True(actual.FieldIndex == index && actual.Value == value,
            $"{why}: expected f[{index}]={value}, got f[{actual.FieldIndex}]={actual.Value}");

    private static void AssertIdentity(OriginalItemReferences r, int row, int id, string name)
    {
        Assert.Equal("ITM/Rogue_mp.itm", r.SourceFile);
        Assert.Equal(row, r.RowNumber);
        Assert.Equal("v57", r.VersionToken);
        Assert.Equal(6, r.RecordType);
        Assert.Equal(227, r.FieldCount);
        Assert.Equal(227, r.Fields.Count);
        Assert.Equal(id, r.Id);
        Assert.Equal(name, r.Name);
        Assert.Equal("ChildProjectiles", r.Category);
        Assert.Equal("", r.Description);
        Assert.Equal("", r.Fields[6].Value);
        Assert.Equal("", r.LogicRaw);
        Assert.Equal("", r.Fields[5].Value);
        Assert.Equal(-1, Raw(r, 13));
        Assert.Equal(0, Raw(r, 20));
        Assert.Equal(227, r.NamedFields.Count + r.UnnamedFieldIndices.Count);
        AssertInt(r.Mass, 7, 1000, name);
        AssertInt(r.Buy, 8, 0, name);
        AssertInt(r.Sell, 15, -1, name);
        Assert.Null(r.ExchangeLogicCopy);
        Assert.Null(r.ExchangeTargetSkill);
        Assert.Null(r.ExchangeTargetHull);
    }

    [RequiresOriginalAssetsFact]
    public void Row77ClusterRocketLeftBIdentity()
    {
        AssertIdentity(Resolve(1021), 77, 1021, "ClusterRocketLeftB");
    }

    [RequiresOriginalAssetsFact]
    public void Row78ClusterRocketRightAIdentity()
    {
        AssertIdentity(Resolve(1022), 78, 1022, "ClusterRocketRightA");
    }

    [RequiresOriginalAssetsFact]
    public void Row79ClusterRocketRightBIdentity()
    {
        AssertIdentity(Resolve(1023), 79, 1023, "ClusterRocketRightB");
    }

    [RequiresOriginalAssetsFact]
    public void CommonSourceVersionAndCommonRawFields()
    {
        foreach (var id in new[] { 1021, 1022, 1023 })
        {
            var r = Resolve(id);
            Assert.Equal("ITM/Rogue_mp.itm", r.SourceFile);
            Assert.Equal("v57", r.VersionToken);
            Assert.Null(r.ExchangeLogicCopy);
            Assert.Null(r.ExchangeTargetSkill);
            Assert.Null(r.ExchangeTargetHull);
            Assert.DoesNotContain(r.Unresolved, u => u.Kind is "SkillLogic" or "SkillId");
            Assert.Equal("44800", r.Fields[17].Value);
            Assert.Equal("1", r.Fields[18].Value);
            Assert.Equal(44800, Raw(r, 17));
            Assert.Equal(1, Raw(r, 18));
            Assert.Equal(0, Raw(r, 32));
            Assert.Equal(0, Raw(r, 33));
            Assert.Equal(150, Raw(r, 54));
            Assert.Equal(150, Raw(r, 55));
            Assert.Equal(1, Raw(r, 86));
            Assert.Equal(1, Raw(r, 87));
            Assert.Equal(10000, Raw(r, 93));
            Assert.Equal(1000, Raw(r, 103));
            Assert.Equal(0, Raw(r, 104));
            Assert.Equal(1000, Raw(r, 105));
            Assert.Equal(2000, Raw(r, 110));
            Assert.Equal(2, Raw(r, 174));
        }
    }

    [RequiresOriginalAssetsFact]
    public void SellIsNegativeSentinelForAllThree()
    {
        foreach (var id in new[] { 1021, 1022, 1023 })
        {
            var r = Resolve(id);
            Assert.True(r.Sell.IsNegativeSentinel, $"{id} sell sentinel");
            Assert.Equal("-1", r.Fields[15].Value);
            Assert.Equal(-1, r.Sell.Value);
        }
    }

    [RequiresOriginalAssetsFact]
    public void EventStringIsEmptyAndField147Empty()
    {
        foreach (var id in new[] { 1021, 1022, 1023 })
        {
            var r = Resolve(id);
            Assert.NotNull(r.EventString);
            Assert.True(r.EventString!.IsEmpty, $"{id} event string empty");
            Assert.Equal("", r.EventString.Raw);
            Assert.Equal("", r.Fields[147].Value);
        }
    }

    [RequiresOriginalAssetsFact]
    public void AmmoItemAndExplodeItemRawAreZero()
    {
        foreach (var id in new[] { 1021, 1022, 1023 })
        {
            var r = Resolve(id);
            AssertInt(r.AmmoItemRaw!.Value, 31, 0, $"{id} ammo");
            AssertInt(r.ExplodeItemRaw!.Value, 142, 0, $"{id} explode");
            Assert.Equal("0", r.Fields[31].Value);
            Assert.Equal("0", r.Fields[142].Value);
        }
    }

    [RequiresOriginalAssetsFact]
    public void EmptyLogicHasNoSkillsAndNoPercentReferences()
    {
        foreach (var id in new[] { 1021, 1022, 1023 })
        {
            var r = Resolve(id);
            Assert.Equal("", r.Fields[5].Value);
            Assert.Equal("", r.LogicRaw);
            Assert.IsType<SkillLogicEmpty>(r.Logic);
            Assert.Empty(r.SkillReferences);
            Assert.Empty(r.PercentReferences);
        }
    }

    [RequiresOriginalAssetsFact]
    public void NamedUnnamedCountsAndEmptyMultiItemAndVehicleReferences()
    {
        foreach (var id in new[] { 1021, 1022, 1023 })
        {
            var r = Resolve(id);
            Assert.Equal(106, r.NamedFields.Count);
            Assert.Equal(121, r.UnnamedFieldIndices.Count);
            Assert.Equal(227, r.NamedFields.Count + r.UnnamedFieldIndices.Count);
            Assert.Empty(r.MultiItemEntries);
            Assert.Empty(r.VehicleReferences);
        }
    }

    [RequiresOriginalAssetsFact]
    public void SharedRawFieldsAreIdenticalForAllThree()
    {
        (int Index, int Value)[] shared =
        [
            (94, -550), (97, 0), (108, 10), (115, 20), (116, 0),
            (155, 56), (156, 4000), (157, 3000), (159, 0), (160, 0), (161, 0),
            (171, 56), (172, 300000), (173, 0),
        ];
        foreach (var id in new[] { 1021, 1022, 1023 })
        {
            var r = Resolve(id);
            for (var i = 36; i <= 51; i++)
                Assert.True(Raw(r, i) == 350000, $"id {id} f[{i}] expected 350000, got {Raw(r, i)}");
            foreach (var (index, value) in shared)
                Assert.True(Raw(r, index) == value, $"id {id} f[{index}] expected {value}, got {Raw(r, index)}");
        }
    }

    [RequiresOriginalAssetsFact]
    public void DistinguishingF98AndF101For1021()
    {
        var r = Resolve(1021);
        Assert.Equal(-2, Raw(r, 98));
        Assert.Equal(3350, Raw(r, 101));
    }

    [RequiresOriginalAssetsFact]
    public void DistinguishingF98AndF101For1022()
    {
        var r = Resolve(1022);
        Assert.Equal(3, Raw(r, 98));
        Assert.Equal(3200, Raw(r, 101));
    }

    [RequiresOriginalAssetsFact]
    public void DistinguishingF98AndF101For1023()
    {
        var r = Resolve(1023);
        Assert.Equal(2, Raw(r, 98));
        Assert.Equal(3350, Raw(r, 101));
    }

    [RequiresOriginalAssetsFact]
    public void ChainIsEmptyForAllThree()
    {
        foreach (var id in new[] { 1021, 1022, 1023 })
        {
            var chain = Assert.IsType<OriginalWeaponChain>(Resolve(id).Chain);
            Assert.Equal(id, chain.Launcher.Id);
            Assert.Null(chain.Ammo);
            Assert.False(chain.AmmoIsSelf);
            Assert.Empty(chain.Children);
            Assert.Empty(chain.ChildEntries);
        }
    }

    [RequiresOriginalAssetsFact]
    public void HeldCategoryIsZeroWithNoLimit()
    {
        foreach (var id in new[] { 1021, 1022, 1023 })
        {
            var held = Assert.IsType<OriginalItemHeldCategoryCandidate>(Resolve(id).HeldCategory);
            AssertInt(held.CategoryConstant, 20, 0, $"{id} held category");
            Assert.Null(held.Limit);
        }
    }

    [RequiresOriginalAssetsFact]
    public void UnresolvedIsExactlyHeldCategoryPlusFiveBloMembers()
    {
        (string Kind, int? FieldIndex, string Raw)[] expected =
        [
            ("HeldCategoryMapping", 20, "0"),
            ("BloMember", 184, "TerranWeapons,MissileB"),
            ("BloMember", 200, "ExplosionEffects,contrail3"),
            ("BloMember", 208, "ExplosionEffects,canonXplosionSm"),
            ("BloMember", 216, "WeaponSounds,missile1"),
            ("BloMember", 220, "WeaponSounds,Explode1"),
        ];
        foreach (var id in new[] { 1021, 1022, 1023 })
        {
            var r = Resolve(id);
            Assert.Equal(6, r.Unresolved.Count);
            Assert.Equal(expected, r.Unresolved.Select(u => (u.Kind, u.FieldIndex, u.Raw)));
            Assert.Equal(1, r.Unresolved.Count(u => u.Kind == "HeldCategoryMapping"));
            Assert.Equal(5, r.Unresolved.Count(u => u.Kind == "BloMember"));
        }
    }

    [RequiresOriginalAssetsFact]
    public void AssetPairsAreIdenticalForAllThree()
    {
        (int First, string Archive, string Member, string Ints)[] expected =
        [
            (23, "None", "None", "0, 0, 0, 0, 0, 0"),
            (71, "None", "None", "0, 0, 0, 0, 0, 0"),
            (79, "None", "None", "0, 0, 0, 0, 0, 1"),
            (175, "None", "None", "24, 1, 0, 0, 0, 0"),
            (183, "TerranWeapons", "MissileB", "0, 0, 20, 5, 0, 0"),
            (191, "None", "None", "0, 0, 0, 0, 0, 0"),
            (199, "ExplosionEffects", "contrail3", "0, 0, 20, -5, -5, 50"),
            (207, "ExplosionEffects", "canonXplosionSm", "0, 0, 20, 0, 0, 80"),
            (215, "WeaponSounds", "missile1", "4, 0"),
            (219, "WeaponSounds", "Explode1", "3, 0"),
            (223, "None", "None", "0, 0"),
        ];
        foreach (var id in new[] { 1021, 1022, 1023 })
        {
            var r = Resolve(id);
            Assert.Equal(11, r.AssetPairs.Count);
            Assert.Equal(expected, r.AssetPairs.Select(a => (a.FirstFieldIndex, a.Archive, a.Member,
                string.Join(", ", a.TrailingInts.Select(t => t.Value)))));
            Assert.Equal(5, r.AssetPairs.Count(a => !a.IsNone));
            Assert.Equal(6, r.AssetPairs.Count(a => a.IsNone));
        }
    }

    [RequiresOriginalAssetsFact]
    public void EveryNonNoneAssetPairAppearsAsBloMemberUnresolved()
    {
        foreach (var id in new[] { 1021, 1022, 1023 })
        {
            var r = Resolve(id);
            var pairRaws = r.AssetPairs.Where(a => !a.IsNone)
                .Select(a => $"{a.Archive},{a.Member}").ToArray();
            Assert.Equal(["TerranWeapons,MissileB", "ExplosionEffects,contrail3",
                "ExplosionEffects,canonXplosionSm", "WeaponSounds,missile1", "WeaponSounds,Explode1"], pairRaws);
            Assert.Equal(pairRaws, r.Unresolved.Where(u => u.Kind == "BloMember").Select(u => u.Raw));
            // FieldIndex of each BloMember entry is the member field (pair start + 1).
            Assert.Equal([184, 200, 208, 216, 220],
                r.Unresolved.Where(u => u.Kind == "BloMember").Select(u => u.FieldIndex!.Value));
        }
    }

    [RequiresOriginalAssetsFact]
    public void ReverseReferenceIsExactlyTheClusterRocketLauncherEntry()
    {
        (int Id, int FieldIndex)[] expected = [(1021, 103), (1022, 109), (1023, 115)];
        foreach (var (id, fieldIndex) in expected)
        {
            var r = Assert.Single(Resolve(id).ReverseReferences);
            Assert.Equal(OriginalItemReverseKinds.MultiItemEntryOf, r.Kind);
            Assert.Equal("ItmMultiItemEntry", r.Kind);
            Assert.Equal("ITM/Rogue_mp.itm", r.SourceFile);
            Assert.Equal(80, r.Row);
            Assert.Equal(fieldIndex, r.FieldIndex);
            Assert.Equal(3003, r.RecordId);
            Assert.Equal("Cluster Rocket Launcher", r.RecordName);
            Assert.Equal($"f[{fieldIndex}]={id}", r.Detail);
        }
    }

    [RequiresOriginalAssetsFact]
    public void NoOtherReverseReferenceNamesAnyOfTheThreeIds()
    {
        // The resolver's reverse scan is global over ITM/VEH/event records: Assert.Single above
        // already proves exactly one entry per id. Cross-check the launcher side: row 80 (3003)
        // lists exactly [1016, 1021, 1022, 1023] from f[97], stride 6, so no other launcher entry
        // names any of the three and the three reverse field indices are distinct.
        var launcher = Resolve(3003);
        Assert.Equal([1016, 1021, 1022, 1023], launcher.MultiItemEntries.Select(e => e.ItemId));
        Assert.Equal([20, 10, -20, -10], launcher.MultiItemEntries.Select(e => e.DeltaX));
        var fieldIndexes = new[] { 1021, 1022, 1023 }
            .Select(id => Assert.Single(Resolve(id).ReverseReferences).FieldIndex!.Value).ToArray();
        Assert.Equal(3, fieldIndexes.Distinct().Count());
        Assert.All(new[] { 1021, 1022, 1023 },
            id => Assert.All(Resolve(id).ReverseReferences,
                r => Assert.Equal(OriginalItemReverseKinds.MultiItemEntryOf, r.Kind)));
    }

    [RequiresOriginalAssetsFact]
    public void ResolveOutOfOrderGivesSamePins()
    {
        // Mixed order: resolving in reverse id order must not change any per-id pin.
        var reversed = new[] { 1023, 1022, 1021 }.Select(Resolve).ToArray();
        Assert.Equal(1023, reversed[0].Id);
        Assert.Equal(1022, reversed[1].Id);
        Assert.Equal(1021, reversed[2].Id);
        Assert.Equal(2, Raw(reversed[0], 98));
        Assert.Equal(3, Raw(reversed[1], 98));
        Assert.Equal(-2, Raw(reversed[2], 98));
        Assert.Equal(3350, Raw(reversed[0], 101));
        Assert.Equal(3200, Raw(reversed[1], 101));
        Assert.Equal(3350, Raw(reversed[2], 101));
        foreach (var r in reversed)
        {
            Assert.Equal(350000, Raw(r, 36));
            Assert.Equal(350000, Raw(r, 51));
            Assert.Equal(300000, Raw(r, 172));
        }
    }

    [RequiresOriginalAssetsFact]
    public void IdsRowsNamesAndReverseFieldsAreDistinctNoDuplicates()
    {
        var rows = new[] { 1021, 1022, 1023 }.Select(Resolve).ToArray();
        Assert.Equal(3, rows.Select(r => r.Id).Distinct().Count());
        Assert.Equal(3, rows.Select(r => r.RowNumber).Distinct().Count());
        Assert.Equal(3, rows.Select(r => r.Name).Distinct().Count());
        Assert.Equal(3, rows.Select(r => Assert.Single(r.ReverseReferences).FieldIndex!.Value).Distinct().Count());
        Assert.Equal(3, rows.Select(r => r.Fields[98].Value).Distinct().Count());
        // Asset-pair start indices are unique within a row (no duplicated pair slot).
        foreach (var r in rows)
            Assert.Equal(r.AssetPairs.Count, r.AssetPairs.Select(a => a.FirstFieldIndex).Distinct().Count());
    }

    [RequiresOriginalAssetsFact]
    public void ResolveUnknownIdThrows()
    {
        Assert.Throws<KeyNotFoundException>(() => Resolve(999999));
        Assert.Throws<KeyNotFoundException>(() => Resolve(0));
        Assert.Throws<KeyNotFoundException>(() => Resolve(-1021));
    }

    [RequiresOriginalAssetsFact]
    public void ReResolveAndFreshLoadAreIdempotent()
    {
        foreach (var id in new[] { 1021, 1022, 1023 })
        {
            var first = Resolve(id);
            var second = Resolve(id);
            var reloaded = OriginalItemReferenceResolver.Load(OriginalAssets.Root!).Resolve(id);
            foreach (var other in new[] { second, reloaded })
            {
                Assert.NotSame(first, other);
                Assert.Equal((first.SourceFile, first.RowNumber, first.VersionToken, first.RecordType,
                    first.FieldCount, first.Id, first.Name, first.Category, first.Description, first.LogicRaw),
                    (other.SourceFile, other.RowNumber, other.VersionToken, other.RecordType,
                        other.FieldCount, other.Id, other.Name, other.Category, other.Description, other.LogicRaw));
                Assert.Equal(first.Fields.Select(f => f.Value), other.Fields.Select(f => f.Value));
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

    [RequiresOriginalAssetsFact]
    public void AllTestMethodsAreAssetGated()
    {
        var methods = GetType().GetMethods(System.Reflection.BindingFlags.Public |
            System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.DeclaredOnly);
        Assert.NotEmpty(methods);
        Assert.All(methods, m => Assert.NotNull(m.GetCustomAttribute<RequiresOriginalAssetsFactAttribute>()));
    }
}
