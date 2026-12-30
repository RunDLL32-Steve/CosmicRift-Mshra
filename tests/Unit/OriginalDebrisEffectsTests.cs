using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// Oracle for RT-F112 DebrisB (id 1009, row 37), RT-F113 DebrisC (1010, row 38), RT-F114 DebrisD (1011, row 39),
/// RT-F115 DebrisE (1012, row 40), RT-F116 DebrisF (1013, row 41) and RT-F117 ExplosionDebrisSparks (3001, row 42),
/// resolved with the reusable RT-F076 <see cref="OriginalItemReferenceResolver"/> (not modified). Data/reference clause
/// only: nothing here spawns, moves, presents or damages anything. The raw values below were observed by running the
/// resolver on the pinned Rogue_mp.itm (see shared/RogueTrader.OriginalData/plan.d/rt-f112-f117.md); no meaning is read
/// from the names or the numbers, empty f[5] is not "usable by any hull" and zero buy/sell is not "free". Field names
/// that come from the InfantryOnline emulator parser are upstream-parser names, not original-executable evidence.
/// The BLO archives and members are not read (queue C1); the LIO is not read (queue G6). Asset tests are Skipped
/// without assets. All six catalog boxes stay open.
/// </summary>
public sealed class OriginalDebrisEffectsTests
{
    private static readonly Lazy<OriginalItemReferenceResolver> Resolver = new(() => OriginalItemReferenceResolver.Load(OriginalAssets.Root!));

    // featureId, itemId, row, name, recordType, fieldCount
    private static readonly (string Feature, int Id, int Row, string Name, int Type, int FieldCount)[] Records =
    [
        ("RT-F112", 1009, 37, "DebrisB", 6, 227),
        ("RT-F113", 1010, 38, "DebrisC", 6, 227),
        ("RT-F114", 1011, 39, "DebrisD", 6, 227),
        ("RT-F115", 1012, 40, "DebrisE", 6, 227),
        ("RT-F116", 1013, 41, "DebrisF", 6, 227),
        ("RT-F117", 3001, 42, "ExplosionDebrisSparks", 8, 145),
    ];

    private static OriginalItemReferences Of(int id) => Resolver.Value.Resolve(id);

    [RequiresOriginalAssetsFact]
    public void EachRecordResolvesByIdWithCatalogVerifiedIdentityAndPricing()
    {
        foreach (var (feature, id, row, name, type, fieldCount) in Records)
        {
            var c = Of(id);
            var why = $"{feature} {name}";
            Assert.True(c.SourceFile == "ITM/Rogue_mp.itm", why);
            Assert.Equal(row, c.RowNumber);
            Assert.Equal("v57", c.VersionToken);
            Assert.Equal(type, c.RecordType);
            Assert.Equal(fieldCount, c.FieldCount);
            Assert.Equal(fieldCount, c.Fields.Count);
            Assert.Equal(id, c.Id);
            Assert.Equal(name, c.Name);
            Assert.Equal("Effects", c.Category);
            Assert.Equal("", c.Description);
            Assert.Equal((7, 0), (c.Mass.FieldIndex, c.Mass.Value));
            Assert.Equal((8, 0), (c.Buy.FieldIndex, c.Buy.Value));
            Assert.Equal((15, 0), (c.Sell.FieldIndex, c.Sell.Value));
            Assert.False(c.Sell.IsNegativeSentinel);
            Assert.Empty(c.VehicleReferences);
        }
    }

    [RequiresOriginalAssetsFact]
    public void LogicIsEmptyParsedAndHeldCategoryZeroHasNoCfgRow()
    {
        foreach (var (_, id, _, _, _, _) in Records)
        {
            var c = Of(id);
            Assert.Equal("", c.LogicRaw);
            Assert.IsType<SkillLogicEmpty>(c.Logic);
            Assert.Empty(c.SkillReferences);
            Assert.Empty(c.PercentReferences);
            Assert.Null(c.ExchangeLogicCopy);
            Assert.Null(c.ExchangeTargetSkill);
            Assert.Null(c.ExchangeTargetHull);
            var h = c.HeldCategory!;
            Assert.Equal((20, 0), (h.CategoryConstant.FieldIndex, h.CategoryConstant.Value));
            // no CFG [HeldCategory] row has id 0; recorded as unresolved, nothing enforced from the candidate link
            Assert.Null(h.Limit);
            var u = Assert.Single(c.Unresolved, x => x.Kind == "HeldCategoryMapping");
            Assert.Equal(20, u.FieldIndex);
            Assert.Equal("0", u.Raw);
            Assert.Contains("no CFG [HeldCategory] row has id 0", u.Reason);
            Assert.DoesNotContain(c.Unresolved, x => x.Kind is "SkillLogic" or "SkillId");
        }
    }

    [RequiresOriginalAssetsFact]
    public void DebrisRowsHaveNoAmmoNoExplodeChildAndAnEmptyEventString()
    {
        foreach (var (_, id, _, _, type, _) in Records.Where(r => r.Type == 6))
        {
            var c = Of(id);
            Assert.Equal((31, 0), (c.AmmoItemRaw!.Value.FieldIndex, c.AmmoItemRaw.Value.Value));
            Assert.Equal((142, 0), (c.ExplodeItemRaw!.Value.FieldIndex, c.ExplodeItemRaw.Value.Value));
            Assert.NotNull(c.Chain);
            Assert.Null(c.Chain!.Ammo);
            Assert.False(c.Chain.AmmoIsSelf);
            Assert.Empty(c.Chain.Children);
            Assert.Empty(c.Chain.ChildEntries);
            Assert.Empty(c.MultiItemEntries);
            Assert.True(c.EventString!.IsEmpty);
            Assert.Equal("", c.Fields[147].Value);
            _ = type;
        }
    }

    [RequiresOriginalAssetsFact]
    public void SparksRowIsTypeEightWithNoProjectileLayoutAndEightRawEntries()
    {
        var s = Of(3001);
        // not the type-6/227 projectile layout: the resolver names no ammo/explode/event/chain for it
        Assert.Null(s.AmmoItemRaw);
        Assert.Null(s.ExplodeItemRaw);
        Assert.Null(s.Chain);
        Assert.Null(s.EventString);
        Assert.True(s.FieldCount < 147); // no f[147] in a 145-field row
        // stride-6 entries from f[97]; every other raw field of every entry is 0. Entry ids resolve to the
        // Debris/DebrisB-F rows and to two ids outside this card's scope (1008 Debris, 2008 Wreckage), pinned raw only.
        Assert.Equal(
            [1008, 1009, 1010, 1011, 1012, 1013, 1008, 2008],
            s.MultiItemEntries.Select(e => e.ItemId));
        Assert.Equal(
            ["Debris", "DebrisB", "DebrisC", "DebrisD", "DebrisE", "DebrisF", "Debris", "Wreckage"],
            s.MultiItemEntries.Select(e => e.Item!.Name));
        Assert.All(s.MultiItemEntries, e =>
        {
            Assert.Equal(6, e.RawFields.Count);
            Assert.Equal([0, 0, 0, 0, 0], e.RawFields.Skip(1).ToArray());
            Assert.Equal(0, e.DeltaX);
            Assert.Equal(0, e.DeltaY);
            Assert.Equal(0, e.DeltaZ);
            Assert.Equal(0, e.DeltaAngle);
            Assert.Equal(0, e.MultiLinkMode);
        });
        // the entries sit at f[97 + 6k]
        Assert.Equal(Enumerable.Range(0, 8).Select(k => 97 + 6 * k).Select(f => s.Fields[f].Value),
            s.MultiItemEntries.Select(e => e.ItemId.ToString()));
    }

    [RequiresOriginalAssetsFact]
    public void DebrisAssetPairsAreIdenticalAcrossTheFiveRows()
    {
        (int first, string archive, string member, string ints)[] expected =
        [
            (23, "None", "None", "0, 0, 0, 0, 0, 0"),
            (71, "None", "None", "0, 0, 0, 0, 0, 0"),
            (79, "None", "None", "0, 0, 0, 0, 0, 1"),
            (175, "None", "None", "0, 0, 0, 0, 0, 0"),
            (183, "Ebombs", "EBulletHitA", "0, 0, 0, 0, 0, 85"),
            (191, "None", "None", "0, 0, 0, 0, 0, 0"),
            (199, "None", "None", "0, 0, 0, 0, 0, 0"),
            (207, "None", "None", "0, 0, 0, 0, 0, 0"),
            (215, "None", "None", "0, 0"),
            (219, "None", "None", "0, 0"),
            (223, "None", "None", "0, 0"),
        ];
        foreach (var (_, id, _, _, type, _) in Records.Where(r => r.Type == 6))
        {
            var c = Of(id);
            Assert.Equal(expected, c.AssetPairs.Select(a => (a.FirstFieldIndex, a.Archive, a.Member, string.Join(", ", a.TrailingInts.Select(i => i.Value)))));
            Assert.Equal(11, c.AssetPairs.Count);
            Assert.Equal(1, c.AssetPairs.Count(a => !a.IsNone));
            Assert.Equal(226, c.AssetPairs[^1].LastFieldIndex);
            Assert.Empty(c.OtherTextFields);
            Assert.Equal(["Ebombs,EBulletHitA"], c.Unresolved.Where(x => x.Kind == "BloMember").Select(x => x.Raw));
        }
    }

    [RequiresOriginalAssetsFact]
    public void SparksAssetPairsAreAllNoneAndTheLastAbsorbsTheFirstEntryId()
    {
        var s = Of(3001);
        // The structural pair heuristic takes up to six trailing ints, so the f[93] None/None pair absorbs the
        // first entry id at f[97] as a trailing int (resolver comment, OriginalItemReferences.cs). Recorded as
        // observed raw output, not as a claim that f[97] belongs to the pair: the entry list above pins it separately.
        (int first, string archive, string member, string ints)[] expected =
        [
            (23, "None", "None", "0, 0, 0, 0, 0, 0"),
            (71, "None", "None", "0, 0, 0, 0, 0, 0"),
            (79, "None", "None", "0, 0, 0, 0, 0, 1"),
            (93, "None", "None", "4, 0, 1008, 0, 0, 0"),
        ];
        Assert.Equal(expected, s.AssetPairs.Select(a => (a.FirstFieldIndex, a.Archive, a.Member, string.Join(", ", a.TrailingInts.Select(i => i.Value)))));
        Assert.Equal(4, s.AssetPairs.Count);
        Assert.DoesNotContain(s.AssetPairs, a => !a.IsNone);
        Assert.Equal(100, s.AssetPairs[^1].LastFieldIndex);
        Assert.Empty(s.OtherTextFields);
        Assert.DoesNotContain(s.Unresolved, x => x.Kind == "BloMember");
    }

    [RequiresOriginalAssetsFact]
    public void EbombsArchiveIsPresentByNameButItsMemberIsNotVerified()
    {
        var names = Directory.GetFiles(Path.Combine(OriginalAssets.Root!, "BLO")).Select(Path.GetFileName).ToList();
        // filename only: the archive content (and member EBulletHitA) is never read here
        Assert.Contains("Ebombs.blo", names);
        Assert.Single(Of(1009).Unresolved, x => x.Kind == "BloMember" && x.Raw == "Ebombs,EBulletHitA");
    }

    [RequiresOriginalAssetsFact]
    public void UnresolvedListsAreExactlyHeldCategoryMappingPlusAnyBloMember()
    {
        foreach (var (_, id, _, _, type, _) in Records)
        {
            var c = Of(id);
            Assert.Equal(type == 6 ? 2 : 1, c.Unresolved.Count);
            Assert.Single(c.Unresolved, x => x.Kind == "HeldCategoryMapping");
            Assert.Equal(type == 6 ? 1 : 0, c.Unresolved.Count(x => x.Kind == "BloMember"));
        }
    }

    [RequiresOriginalAssetsFact]
    public void FieldCoverageIsHonestAndIdenticalWithinEachRecordType()
    {
        foreach (var (_, id, _, _, _, fieldCount) in Records)
        {
            var c = Of(id);
            Assert.Equal(fieldCount, c.NamedFields.Count + c.UnnamedFieldIndices.Count);
            Assert.Empty(c.NamedFields.Keys.Intersect(c.UnnamedFieldIndices));
        }
        // every type-6 debris row names exactly the same fields; the type-8 row names a different, smaller set
        Assert.Equal(Of(1009).NamedFields.Keys.Order(), Of(1010).NamedFields.Keys.Order());
        Assert.Equal(Of(1009).NamedFields.Keys.Order(), Of(1011).NamedFields.Keys.Order());
        Assert.Equal(Of(1009).NamedFields.Keys.Order(), Of(1012).NamedFields.Keys.Order());
        Assert.Equal(Of(1009).NamedFields.Keys.Order(), Of(1013).NamedFields.Keys.Order());
        Assert.Equal(106, Of(1009).NamedFields.Count);
        Assert.Equal(121, Of(1009).UnnamedFieldIndices.Count);
        Assert.Equal(87, Of(3001).NamedFields.Count);
        Assert.Equal(58, Of(3001).UnnamedFieldIndices.Count);
        // f[112], f[113], f[114] and f[133] stay unnamed in the five type-6 rows (raw differences only, pinned below);
        // on the type-8 row f[112] is named as a multi-item entry field and f[113]/f[114] as its raw entry fields
        foreach (var (_, id, _, _, type, _) in Records.Where(r => r.Type == 6))
            foreach (var idx in new[] { 112, 113, 114, 133 })
                Assert.Contains(idx, Of(id).UnnamedFieldIndices);
        Assert.Contains(112, Of(3001).NamedFields.Keys);
        Assert.Contains(113, Of(3001).NamedFields.Keys);
        Assert.Contains(114, Of(3001).NamedFields.Keys);
        // f[31]/f[142]/f[147] are named only for the type-6 projectile layout, not for the type-8 row
        Assert.Contains(31, Of(1009).NamedFields.Keys);
        Assert.Contains(142, Of(1009).NamedFields.Keys);
        Assert.Contains(147, Of(1009).NamedFields.Keys);
        Assert.DoesNotContain(31, Of(3001).NamedFields.Keys);
        Assert.Contains(97, Of(3001).NamedFields.Keys); // first entry id
    }

    [RequiresOriginalAssetsFact]
    public void OnlyFourRawFieldsDifferBetweenTheFiveDebrisRows()
    {
        var rows = Records.Where(r => r.Type == 6).Select(r => Of(r.Id).Fields.Select(f => f.Value).ToArray()).ToList();
        var differing = Enumerable.Range(0, 227).Where(i => rows.Select(r => r[i]).Distinct().Count() > 1).ToList();
        // besides id (f[2]) and name (f[3]), only f[112], f[113], f[114] and f[133] differ; no meaning attached
        Assert.Equal([2, 3, 112, 113, 114, 133], differing);
        Assert.Equal(["50", "25", "25", "25", "25"], rows.Select(r => r[112]));
        Assert.Equal(["-250", "200", "300", "-300", "-200"], rows.Select(r => r[113]));
        Assert.Equal(["5", "5", "5", "0", "5"], rows.Select(r => r[114]));
        Assert.Equal(["0", "0", "0", "5", "0"], rows.Select(r => r[133]));
        foreach (var i in Enumerable.Range(0, 227).Except(differing))
            Assert.Single(rows.Select(r => r[i]).Distinct());
    }

    [RequiresOriginalAssetsFact]
    public void ReverseReferencesAreMultiItemEntriesOnly()
    {
        // (id, [(owner row, entry field, owner record id, owner name)]) in resolver iteration order
        (int Id, (int Row, int Field, int OwnerId, string Owner)[] Expected)[] expected =
        [
            (1009, [(42, 103, 3001, "ExplosionDebrisSparks"), (43, 151, 3007, "SkithzarExplosionDebris"), (44, 151, 3000, "TerranExplosionDebris"), (89, 151, 3004, "SpaceStationExplode")]),
            (1010, [(42, 109, 3001, "ExplosionDebrisSparks"), (43, 157, 3007, "SkithzarExplosionDebris"), (44, 157, 3000, "TerranExplosionDebris"), (89, 157, 3004, "SpaceStationExplode")]),
            (1011, [(42, 115, 3001, "ExplosionDebrisSparks")]),
            (1012, [(42, 121, 3001, "ExplosionDebrisSparks"), (43, 163, 3007, "SkithzarExplosionDebris"), (44, 163, 3000, "TerranExplosionDebris"), (89, 163, 3004, "SpaceStationExplode")]),
            (1013, [(42, 127, 3001, "ExplosionDebrisSparks")]),
            (3001, [(43, 103, 3007, "SkithzarExplosionDebris"), (43, 115, 3007, "SkithzarExplosionDebris"), (44, 103, 3000, "TerranExplosionDebris"), (44, 115, 3000, "TerranExplosionDebris"), (89, 103, 3004, "SpaceStationExplode"), (89, 115, 3004, "SpaceStationExplode")]),
        ];
        foreach (var (id, entries) in expected)
        {
            var rev = Of(id).ReverseReferences;
            Assert.Equal(entries.Length, rev.Count);
            Assert.All(rev, r => Assert.Equal(OriginalItemReverseKinds.MultiItemEntryOf, r.Kind));
            Assert.Equal(entries.Select(e => (e.Row, e.Field, e.OwnerId, e.Owner)),
                rev.Select(r => (r.Row, r.FieldIndex!.Value, r.RecordId!.Value, r.RecordName)));
            Assert.All(rev, r => Assert.Equal("ITM/Rogue_mp.itm", r.SourceFile));
            Assert.All(rev, r => Assert.Equal($"f[{r.FieldIndex!.Value}]={id}", r.Detail));
            // no ammo, explode-child, hull-drop or event-string reference to any of the six
            Assert.DoesNotContain(rev, r => r.Kind is OriginalItemReverseKinds.AmmoOf or OriginalItemReverseKinds.ExplodeChildOf
                or OriginalItemReverseKinds.HullDropItem or OriginalItemReverseKinds.EventItemName);
        }
    }
}
