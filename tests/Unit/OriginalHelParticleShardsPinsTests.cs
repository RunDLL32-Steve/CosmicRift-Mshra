using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// Data/reference pins for RT-F169-RT-F171 (ITM/Rogue_mp.itm rows 99-101: 1040 HEL Cannon,
/// 1043 Particle Beam, 3011 Shards) through the unmodified
/// <see cref="OriginalItemReferenceResolver"/>. Raw values only, asserted exactly as stored;
/// no field is scaled or interpreted and no BLO archive or member is read. Field names from
/// the InfantryOnline emulator parser are upstream-parser names, not original-executable
/// evidence. The f[20] HeldCategory link is only the unproven candidate. Asset tests are
/// Skipped without original assets.
/// </summary>
public sealed class OriginalHelParticleShardsPinsTests
{
    private static readonly Lazy<OriginalItemReferenceResolver> Resolver =
        new(() => OriginalItemReferenceResolver.Load(OriginalAssets.Root!));

    private static OriginalItemReferences Resolve(int id) => Resolver.Value.Resolve(id);

    private static void AssertRawInts(OriginalItemReferences p, params (int Index, int Value)[] fields)
    {
        foreach (var (index, value) in fields)
            Assert.Equal(value, int.Parse(p.Fields[index].Value));
    }

    private static void AssertRaw(OriginalItemReferences p, params (int Index, string Raw)[] fields)
    {
        foreach (var (index, raw) in fields)
            Assert.Equal(raw, p.Fields[index].Value);
    }

    private static void AssertCommon(OriginalItemReferences p, int row, int type, int fieldCount, int id,
        string name, string category, string description, int mass, int buy, int sell)
    {
        Assert.Equal("ITM/Rogue_mp.itm", p.SourceFile);
        Assert.Equal(row, p.RowNumber);
        Assert.Equal("v57", p.VersionToken);
        Assert.Equal(type, p.RecordType);
        Assert.Equal(fieldCount, p.FieldCount);
        Assert.Equal(fieldCount, p.Fields.Count);
        Assert.Equal(id, p.Id);
        Assert.Equal(name, p.Name);
        Assert.Equal(category, p.Category);
        Assert.Equal(description, p.Description);
        Assert.Equal(description, p.Fields[6].Value);
        Assert.Equal((7, mass), (p.Mass.FieldIndex, p.Mass.Value));
        Assert.Equal((8, buy), (p.Buy.FieldIndex, p.Buy.Value));
        Assert.Equal((15, sell), (p.Sell.FieldIndex, p.Sell.Value));
        Assert.False(p.Sell.IsNegativeSentinel);
        Assert.Equal("", p.LogicRaw);
        Assert.IsType<SkillLogicEmpty>(p.Logic);
        Assert.Empty(p.SkillReferences);
        Assert.Empty(p.PercentReferences);
        Assert.Null(p.ExchangeLogicCopy);
        Assert.Null(p.ExchangeTargetSkill);
        Assert.Null(p.ExchangeTargetHull);
        Assert.DoesNotContain(p.Unresolved, u => u.Kind is "SkillLogic" or "SkillId");
        Assert.Equal(fieldCount, p.NamedFields.Count + p.UnnamedFieldIndices.Count);
        AssertRawInts(p, (10, 0), (17, 44800), (18, 1), (19, 0), (21, 0), (22, 0));
    }

    private static void AssertHeldCategory(OriginalItemReferences p, int constant,
        (int CategoryId, int Limit, int ExtendedLimit, int LimitLine)? expected)
    {
        Assert.NotNull(p.HeldCategory);
        var held = p.HeldCategory!;
        Assert.Equal((20, constant), (held.CategoryConstant.FieldIndex, held.CategoryConstant.Value));
        var mapping = Assert.Single(p.Unresolved, u => u.Kind == "HeldCategoryMapping");
        Assert.Equal(20, mapping.FieldIndex);
        Assert.Contains("not established", mapping.Reason);
        if (expected is null)
        {
            Assert.Null(held.Limit);
            Assert.Contains("no CFG [HeldCategory] row", mapping.Reason);
        }
        else
        {
            Assert.NotNull(held.Limit);
            var limit = held.Limit!;
            Assert.Equal((expected.Value.CategoryId, expected.Value.Limit, expected.Value.ExtendedLimit, expected.Value.LimitLine),
                (limit.CategoryId, limit.Limit, limit.ExtendedLimit, limit.LimitLine));
        }
    }

    private static void AssertType6Shared(OriginalItemReferences p)
    {
        AssertRawInts(p,
            (11, 1), (12, 1), (13, -1), (14, 0), (16, 0), (31, 0), (86, 1), (87, 1), (93, 10000),
            (102, 0), (103, 1000), (104, 2), (105, 1000), (106, 1000), (107, 0),
            (109, 0), (110, 550), (116, 2), (117, 0), (118, 0), (119, 1), (125, 50),
            (159, 10), (171, 10), (174, 2));
        foreach (var index in Enumerable.Range(111, 5))
            Assert.Equal(0, int.Parse(p.Fields[index].Value));
        foreach (var index in Enumerable.Range(120, 5))
            Assert.Equal(0, int.Parse(p.Fields[index].Value));
        foreach (var index in Enumerable.Range(126, 21))
            Assert.Equal(0, int.Parse(p.Fields[index].Value));
        AssertRaw(p, (147, ""));
        foreach (var index in Enumerable.Range(148, 11))
            Assert.Equal(0, int.Parse(p.Fields[index].Value));
        // f[160..170] are 0 except the distinguished f[160]/f[161]; f[172]/f[173] are
        // distinguished per row and pinned in the row tests.
        foreach (var index in Enumerable.Range(162, 9))
            Assert.Equal(0, int.Parse(p.Fields[index].Value));
    }

    private static void AssertAssetPairs(OriginalItemReferences p,
        params (int Index, string Archive, string Member, int[] Trailing)[] expected)
    {
        Assert.Equal(expected.Length, p.AssetPairs.Count);
        foreach (var (pair, e) in p.AssetPairs.Zip(expected))
        {
            Assert.Equal(e.Index, pair.FirstFieldIndex);
            Assert.Equal(e.Archive, pair.Archive);
            Assert.Equal(e.Member, pair.Member);
            Assert.Equal(string.Join(", ", e.Trailing), string.Join(", ", pair.TrailingInts.Select(t => t.Value)));
            Assert.Equal(e.Trailing, pair.TrailingInts.Select(t => t.Value));
            Assert.Equal(e.Index + 1 + e.Trailing.Length, pair.LastFieldIndex);
            Assert.Equal(e.Archive == "None" && e.Member == "None", pair.IsNone);
        }
        foreach (var pair in p.AssetPairs.Where(a => !a.IsNone))
            Assert.Contains(p.Unresolved, u => u.Kind == "BloMember" && u.FieldIndex == pair.FirstFieldIndex + 1
                && u.Raw == $"{pair.Archive},{pair.Member}");
        Assert.Equal(p.AssetPairs.Count(a => !a.IsNone),
            p.Unresolved.Count(u => u.Kind == "BloMember"));
    }

    [RequiresOriginalAssetsFact]
    public void AllThreeIdentityRowsVersionPricingAndCommonFields()
    {
        (int Id, int Row, int Type, string Name, string Category, int FieldCount, int Mass, int Buy, int Sell, string Description)[] pins =
        [
            (1040, 99, 6, "HEL Cannon", "Beam Weapons", 227, 0, 3000, 2000, "High Energy Laser beam weapon."),
            (1043, 100, 6, "Particle Beam", "Beam Weapons", 227, 0, 5000, 3500, "High output particle beam."),
            (3011, 101, 8, "Shards", "ChildProjectiles", 157, 0, 0, 0, ""),
        ];
        foreach (var pin in pins)
            AssertCommon(Resolve(pin.Id), pin.Row, pin.Type, pin.FieldCount, pin.Id, pin.Name,
                pin.Category, pin.Description, pin.Mass, pin.Buy, pin.Sell);
    }

    [RequiresOriginalAssetsFact]
    public void TextFieldsAreVerbatimIncludingEmptyDescriptions()
    {
        Assert.Equal("High Energy Laser beam weapon.", Resolve(1040).Fields[6].Value);
        Assert.Equal("High output particle beam.", Resolve(1043).Fields[6].Value);
        Assert.Equal("", Resolve(3011).Fields[6].Value);
        foreach (var id in new[] { 1040, 1043, 3011 })
        {
            var p = Resolve(id);
            Assert.Equal("", p.Fields[5].Value);
            Assert.Equal("", p.LogicRaw);
        }
        Assert.Equal("", Resolve(1040).Fields[147].Value);
        Assert.Equal("", Resolve(1043).Fields[147].Value);
        // The None archive/member spellings are verbatim, not normalized away.
        Assert.Equal("None", Resolve(1040).Fields[23].Value);
        Assert.Equal("None", Resolve(3011).Fields[93].Value);
    }

    [RequiresOriginalAssetsFact]
    public void SellIsNotNegativeSentinelForAllThree()
    {
        Assert.False(Resolve(1040).Sell.IsNegativeSentinel);
        Assert.Equal(2000, Resolve(1040).Sell.Value);
        Assert.False(Resolve(1043).Sell.IsNegativeSentinel);
        Assert.Equal(3500, Resolve(1043).Sell.Value);
        Assert.False(Resolve(3011).Sell.IsNegativeSentinel);
        Assert.Equal(0, Resolve(3011).Sell.Value);
    }

    [RequiresOriginalAssetsFact]
    public void HelCannonHeldCategoryIsUnprovenCandidateFive()
    {
        AssertHeldCategory(Resolve(1040), 5, (5, 1, -1, 2975));
    }

    [RequiresOriginalAssetsFact]
    public void ParticleBeamHeldCategoryIsUnprovenCandidateFive()
    {
        AssertHeldCategory(Resolve(1043), 5, (5, 1, -1, 2975));
    }

    [RequiresOriginalAssetsFact]
    public void ShardsHeldCategoryZeroHasNoCfgRow()
    {
        AssertHeldCategory(Resolve(3011), 0, null);
    }

    [RequiresOriginalAssetsFact]
    public void HeldCategoryLimitsCoverBothMappedAndUnmappedRows()
    {
        foreach (var id in new[] { 1040, 1043 })
        {
            Assert.NotNull(Resolve(id).HeldCategory!.Limit);
            var limit = Resolve(id).HeldCategory!.Limit!;
            Assert.Equal((5, 1, -1, 2975), (limit.CategoryId, limit.Limit, limit.ExtendedLimit, limit.LimitLine));
        }
        Assert.Null(Resolve(3011).HeldCategory!.Limit);
        Assert.Equal(0, Resolve(3011).HeldCategory!.CategoryConstant.Value);
    }

    [RequiresOriginalAssetsFact]
    public void HelCannonSharedAndDistinguishingRawFields()
    {
        var p = Resolve(1040);
        AssertCommon(p, 99, 6, 227, 1040, "HEL Cannon", "Beam Weapons",
            "High Energy Laser beam weapon.", 0, 3000, 2000);
        AssertType6Shared(p);
        AssertRawInts(p, (32, 0), (33, 0), (54, 35), (55, 25), (58, 0), (59, 0),
            (94, -550), (101, 4000), (108, 4), (160, 4000), (161, 4000), (172, 266000), (173, 266000));
        foreach (var index in Enumerable.Range(36, 16))
            Assert.Equal(75000, int.Parse(p.Fields[index].Value));
    }

    [RequiresOriginalAssetsFact]
    public void ParticleBeamSharedAndDistinguishingRawFields()
    {
        var p = Resolve(1043);
        AssertCommon(p, 100, 6, 227, 1043, "Particle Beam", "Beam Weapons",
            "High output particle beam.", 0, 5000, 3500);
        AssertType6Shared(p);
        AssertRawInts(p, (32, 0), (33, 0), (54, 40), (55, 25), (58, 0), (59, 0),
            (94, -550), (101, 4000), (108, 8), (160, 6000), (161, 6000), (172, 300000), (173, 300000));
        foreach (var index in Enumerable.Range(36, 16))
            Assert.Equal(95000, int.Parse(p.Fields[index].Value));
    }

    [RequiresOriginalAssetsFact]
    public void Type6RowsHaveEmptyAmmoExplodeChainAndEventString()
    {
        foreach (var (id, row, name) in new[] { (1040, 99, "HEL Cannon"), (1043, 100, "Particle Beam") })
        {
            var p = Resolve(id);
            Assert.Equal((31, 0), (p.AmmoItemRaw!.Value.FieldIndex, p.AmmoItemRaw.Value.Value));
            Assert.Equal((142, 0), (p.ExplodeItemRaw!.Value.FieldIndex, p.ExplodeItemRaw.Value.Value));
            var chain = Assert.IsType<OriginalWeaponChain>(p.Chain);
            Assert.Equal((row, id, name), (chain.Launcher.RowNumber, chain.Launcher.Id, chain.Launcher.Name));
            Assert.Null(chain.Ammo);
            Assert.False(chain.AmmoIsSelf);
            Assert.Empty(chain.Children);
            Assert.Empty(chain.ChildEntries);
            Assert.True(p.EventString!.IsEmpty);
            Assert.Equal("", p.Fields[147].Value);
            Assert.Empty(p.MultiItemEntries);
        }
    }

    [RequiresOriginalAssetsFact]
    public void ShardsType8NullLayoutAndTenMultiItemEntries()
    {
        var p = Resolve(3011);
        AssertCommon(p, 101, 8, 157, 3011, "Shards", "ChildProjectiles", "", 0, 0, 0);
        Assert.Null(p.AmmoItemRaw);
        Assert.Null(p.ExplodeItemRaw);
        Assert.Null(p.EventString);
        Assert.Null(p.Chain);
        Assert.Equal(10, p.MultiItemEntries.Count);
        foreach (var entry in p.MultiItemEntries)
        {
            Assert.Equal(1057, entry.ItemId);
            Assert.Equal([1057, 0, 0, 0, 0, 0], entry.RawFields);
        }
    }

    [RequiresOriginalAssetsFact]
    public void ShardsRawFields()
    {
        var p = Resolve(3011);
        AssertRawInts(p, (11, 0), (12, 0), (13, 0), (14, 3), (16, 0), (54, 50), (55, 30), (56, -1),
            (58, 0), (59, 0), (60, 0), (61, 0), (66, 0), (86, 1), (87, 1));
        foreach (var index in Enumerable.Range(31, 21))
            Assert.Equal(0, int.Parse(p.Fields[index].Value));
        AssertRaw(p, (93, "None"), (94, "None"));
    }

    [RequiresOriginalAssetsFact]
    public void ReverseReferencesExactlyForAllThree()
    {
        Assert.Empty(Resolve(1040).ReverseReferences);
        Assert.Empty(Resolve(1043).ReverseReferences);
        var shards = Resolve(3011).ReverseReferences;
        Assert.Equal(2, shards.Count);
        Assert.Equal(
            [
                (OriginalItemReverseKinds.ExplodeChildOf, "ITM/Rogue_mp.itm", 56, (int?)142, (int?)1056, "Shard Mine", "f[142]=3011"),
                (OriginalItemReverseKinds.ExplodeChildOf, "ITM/Rogue_mp.itm", 102, (int?)142, (int?)1050, "Shrapnel Missile Launcher", "f[142]=3011"),
            ],
            shards.Select(r => (r.Kind, r.SourceFile, r.Row, r.FieldIndex, r.RecordId, r.RecordName, r.Detail)));
        // The exact set above leaves no room for a type-8 MultiItemEntryOf, a VEH
        // drop-item (f[64]) reference, or an event-name reference to 3011.
        Assert.All(shards, r => Assert.Equal(OriginalItemReverseKinds.ExplodeChildOf, r.Kind));
    }

    [RequiresOriginalAssetsFact]
    public void HelCannonAssetPairs()
    {
        var p = Resolve(1040);
        AssertAssetPairs(p,
            (23, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }),
            (71, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }),
            (79, "None", "None", new[] { 0, 0, 0, 0, 0, 1 }),
            (175, "None", "None", new[] { 24, 1, 0, 0, 0, 0 }),
            (183, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }),
            (191, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }),
            (199, "WeaponEffects", "BeamTrailSML", new[] { 0, 0, 15, 20, 0, 15 }),
            (207, "ExplosionEffects", "bombhit2c", new[] { 0, 0, 15, 20, 0, 0 }),
            (215, "WeaponSounds2", "EnergyWeaponB", new[] { 4, 0 }),
            (219, "WeaponSounds", "PBombC", new[] { 3, 0 }),
            (223, "None", "None", new[] { 0, 0 }));
        Assert.Equal(226, p.AssetPairs[^1].LastFieldIndex);
    }

    [RequiresOriginalAssetsFact]
    public void ParticleBeamAssetPairs()
    {
        var p = Resolve(1043);
        AssertAssetPairs(p,
            (23, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }),
            (71, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }),
            (79, "None", "None", new[] { 0, 0, 0, 0, 0, 1 }),
            (175, "None", "None", new[] { 24, 1, 0, 0, 0, 0 }),
            (183, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }),
            (191, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }),
            (199, "WeaponEffects", "BeamTrailMDM", new[] { 0, 0, 70, 20, 0, 15 }),
            (207, "ExplosionEffects", "laserHit3_", new[] { 0, 0, 20, 20, 0, 0 }),
            (215, "WeaponSounds2", "EnergyWeaponA", new[] { 4, 0 }),
            (219, "WeaponSounds", "ebomb2", new[] { 3, 0 }),
            (223, "None", "None", new[] { 0, 0 }));
        Assert.Equal(226, p.AssetPairs[^1].LastFieldIndex);
    }

    [RequiresOriginalAssetsFact]
    public void ShardsAssetPairs()
    {
        var p = Resolve(3011);
        AssertAssetPairs(p,
            (23, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }),
            (71, "None", "None", new[] { 0, 0, 0, 0, 0, 0 }),
            (79, "None", "None", new[] { 0, 0, 0, 0, 0, 1 }),
            (93, "None", "None", new[] { 0, 0, 1057, 0, 0, 0 }));
        Assert.Equal(100, p.AssetPairs[^1].LastFieldIndex);
    }

    [RequiresOriginalAssetsFact]
    public void NoEstablishedHeldCategoryOrSkillUnresolvedForAllThree()
    {
        foreach (var id in new[] { 1040, 1043, 3011 })
        {
            var p = Resolve(id);
            Assert.DoesNotContain(p.Unresolved, u => u.Kind is "SkillLogic" or "SkillId");
            Assert.Single(p.Unresolved, u => u.Kind == "HeldCategoryMapping");
            Assert.All(p.Unresolved.Where(u => u.Kind == "HeldCategoryMapping"),
                u => Assert.Contains("not established", u.Reason));
            Assert.Equal(p.AssetPairs.Count(a => !a.IsNone),
                p.Unresolved.Count(u => u.Kind == "BloMember"));
        }
    }

    [RequiresOriginalAssetsFact]
    public void IdsResolveToDistinctRowsAndRepeatedLookupIsSameRow()
    {
        var rows = new[] { Resolve(1040), Resolve(1043), Resolve(3011) };
        Assert.Equal(3, rows.Select(r => r.Id).Distinct().Count());
        Assert.Equal(3, rows.Select(r => r.RowNumber).Distinct().Count());
        Assert.Equal(3, rows.Select(r => r.Name).Distinct().Count());
        Assert.Equal([99, 100, 101], rows.Select(r => r.RowNumber));
        Assert.Equal(99, Resolve(1040).RowNumber);
        Assert.Equal(100, Resolve(1043).RowNumber);
        Assert.Equal(101, Resolve(3011).RowNumber);
    }

    [RequiresOriginalAssetsFact]
    public void ResolvingOtherRowsDoesNotChangeEarlierResolution()
    {
        var before = Resolve(1040);
        var snapshot = before.Fields.Select(f => f.Value).ToArray();
        var snapshotPairs = before.AssetPairs
            .Select(a => (a.FirstFieldIndex, a.Archive, a.Member)).ToArray();
        _ = Resolve(1043);
        _ = Resolve(3011);
        _ = Resolve(1040); // duplicate lookup of the same id
        var after = Resolve(1040);
        Assert.Equal(snapshot, after.Fields.Select(f => f.Value));
        Assert.Equal(snapshotPairs, after.AssetPairs
            .Select(a => (a.FirstFieldIndex, a.Archive, a.Member)));
        Assert.Equal(snapshot, before.Fields.Select(f => f.Value));
    }

    [RequiresOriginalAssetsFact]
    public void MixedValidAndInvalidIdsResolveIndependently()
    {
        Assert.Equal(1040, Resolve(1040).Id);
        Assert.Throws<KeyNotFoundException>(() => Resolver.Value.Resolve(999999));
        Assert.Equal(1043, Resolve(1043).Id);
        Assert.Throws<KeyNotFoundException>(() => Resolver.Value.Resolve(-1));
        Assert.Equal(3011, Resolve(3011).Id);
        Assert.Equal(1040, Resolve(1040).Id);
    }

    [RequiresOriginalAssetsFact]
    public void UnknownIdThrowsAndPriorResolutionsUnchanged()
    {
        var before = Resolve(1043);
        Assert.Throws<KeyNotFoundException>(() => Resolver.Value.Resolve(999999));
        var after = Resolve(1043);
        Assert.Equal(before.Fields.Select(f => f.Value), after.Fields.Select(f => f.Value));
        Assert.Equal(before.AssetPairs.Select(a => a.FirstFieldIndex),
            after.AssetPairs.Select(a => a.FirstFieldIndex));
        Assert.Equal(before.ReverseReferences.Count, after.ReverseReferences.Count);
    }

    [RequiresOriginalAssetsFact]
    public void RepeatedAndFreshLoadResolutionsAreIdentical()
    {
        var fresh = OriginalItemReferenceResolver.Load(OriginalAssets.Root!);
        foreach (var id in new[] { 1040, 1043, 3011 })
        {
            var a = Resolve(id);
            foreach (var other in new[] { Resolve(id), fresh.Resolve(id) })
            {
                Assert.Equal((a.Id, a.FieldCount), (other.Id, other.FieldCount));
                Assert.Equal(a.Fields.Select(f => f.Value), other.Fields.Select(f => f.Value));
                Assert.Equal(
                    a.AssetPairs.Select(x => (x.FirstFieldIndex, x.Archive, x.Member, string.Join(",", x.TrailingInts.Select(i => i.Value)))),
                    other.AssetPairs.Select(x => (x.FirstFieldIndex, x.Archive, x.Member, string.Join(",", x.TrailingInts.Select(i => i.Value)))));
                Assert.Equal(a.ReverseReferences.Select(r => (r.Kind, r.Row, r.RecordId, r.Detail)),
                    other.ReverseReferences.Select(r => (r.Kind, r.Row, r.RecordId, r.Detail)));
                Assert.Equal(a.Unresolved.Select(u => (u.Kind, u.FieldIndex, u.Raw, u.Reason)),
                    other.Unresolved.Select(u => (u.Kind, u.FieldIndex, u.Raw, u.Reason)));
                Assert.Equal(
                    (a.HeldCategory!.CategoryConstant.Value, a.HeldCategory.Limit?.CategoryId,
                        a.HeldCategory.Limit?.Limit, a.HeldCategory.Limit?.ExtendedLimit, a.HeldCategory.Limit?.LimitLine),
                    (other.HeldCategory!.CategoryConstant.Value, other.HeldCategory.Limit?.CategoryId,
                        other.HeldCategory.Limit?.Limit, other.HeldCategory.Limit?.ExtendedLimit, other.HeldCategory.Limit?.LimitLine));
            }
        }
    }

    [Fact]
    public void PlanDRecordsPinsAndStaysOpen()
    {
        var root = OriginalAssets.RepoRoot() ?? throw new InvalidOperationException("Repository root not found.");
        var path = Path.Combine(root, "shared", "RogueTrader.OriginalData", "plan.d", "rt-f169-f171.md");
        Assert.True(File.Exists(path), path);
        var text = File.ReadAllText(path);
        foreach (var fragment in new[] { "RT-F169", "RT-F170", "RT-F171", "99", "100", "101",
                     "1040", "1043", "3011", "f[142]", "Shard Mine", "Shrapnel Missile Launcher" })
            Assert.Contains(fragment, text);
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
        foreach (var feature in new[] { "RT-F169", "RT-F170", "RT-F171" })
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
