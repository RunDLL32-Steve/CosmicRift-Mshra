using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// Oracle for RT-F190: the MiniBioMis-Child-Left child projectile row (id 1058, ITM/Rogue_mp.itm row 120), resolved with the reusable
/// RT-F076 <see cref="OriginalItemReferenceResolver"/> (not modified). Values are raw: the -1 values at f[13] and f[15], the f[94],
/// f[101] and f[111..115] numbers and f[171]/f[172] are recorded only as raw fields, with no meaning read from them (their operational
/// readings already live in Trading/VolleyLauncherTests and Trading/SplittingMissileTests and are not duplicated here beyond the
/// Resolve surface). The BLO archives are not read. Asset tests are Skipped without the pinned assets.
/// </summary>
public sealed class OriginalMiniBioMisChildLeftTests
{
    private static readonly Lazy<OriginalItemReferenceResolver> Resolver = new(() => OriginalItemReferenceResolver.Load(OriginalAssets.Root!));

    private static OriginalItemReferences Of(int id) => Resolver.Value.Resolve(id);

    [RequiresOriginalAssetsFact]
    public void RecordIdentityAndHeaderValues()
    {
        var c = Of(1058);
        Assert.Equal("ITM/Rogue_mp.itm", c.SourceFile);
        Assert.Equal(120, c.RowNumber);
        Assert.Equal("v57", c.VersionToken);
        Assert.Equal(6, c.RecordType);
        Assert.Equal(227, c.FieldCount);
        Assert.Equal(227, c.Fields.Count);
        Assert.Equal(1058, c.Id);
        Assert.Equal("MiniBioMis-Child-Left", c.Name);
        Assert.Equal("ChildProjectiles", c.Category);
        Assert.Equal("", c.Description);
        Assert.Equal((7, 1000), (c.Mass.FieldIndex, c.Mass.Value));
        Assert.Equal((8, 0), (c.Buy.FieldIndex, c.Buy.Value));
        // sell -1 and f[13] -1 are kept raw and flagged as negative sentinels; no native meaning is established here
        Assert.Equal((15, -1), (c.Sell.FieldIndex, c.Sell.Value));
        Assert.True(c.Sell.IsNegativeSentinel);
        Assert.Equal("-1", c.Fields[15].Value);
        Assert.Equal("-1", c.Fields[13].Value);
        Assert.Equal((20, 0), (c.Fields[20].Index, int.Parse(c.Fields[20].Value)));
    }

    [RequiresOriginalAssetsFact]
    public void EmptyLogicNoSkillOrPercentReferencesAndHeldCategoryZeroHasNoCfgRow()
    {
        var c = Of(1058);
        Assert.Equal("", c.LogicRaw);
        Assert.IsType<SkillLogicEmpty>(c.Logic);
        Assert.Empty(c.SkillReferences);
        Assert.Empty(c.PercentReferences);
        Assert.Null(c.ExchangeLogicCopy);
        Assert.Null(c.ExchangeTargetSkill);
        Assert.Null(c.ExchangeTargetHull);
        var h = c.HeldCategory!;
        Assert.Equal((20, 0), (h.CategoryConstant.FieldIndex, h.CategoryConstant.Value));
        // f[20] is a candidate only: no CFG [HeldCategory] row has id 0; recorded as unresolved, nothing enforced
        Assert.Null(h.Limit);
        var u = Assert.Single(c.Unresolved, x => x.Kind == "HeldCategoryMapping");
        Assert.Equal(20, u.FieldIndex);
        Assert.Equal("0", u.Raw);
        Assert.Contains("no CFG [HeldCategory] row has id 0", u.Reason);
        Assert.Empty(c.VehicleReferences);
    }

    [RequiresOriginalAssetsFact]
    public void NoAmmoNoExplodeNoMultiItemAndEmptyEventString()
    {
        var c = Of(1058);
        Assert.Equal((31, 0), (c.AmmoItemRaw!.Value.FieldIndex, c.AmmoItemRaw.Value.Value));
        Assert.Equal((142, 0), (c.ExplodeItemRaw!.Value.FieldIndex, c.ExplodeItemRaw.Value.Value));
        Assert.NotNull(c.Chain);
        Assert.Null(c.Chain!.Ammo);
        Assert.False(c.Chain.AmmoIsSelf);
        Assert.Empty(c.Chain.Children);
        Assert.Empty(c.Chain.ChildEntries);
        Assert.Empty(c.MultiItemEntries);
        Assert.NotNull(c.EventString);
        Assert.True(c.EventString!.IsEmpty);
        Assert.Equal("", c.Fields[147].Value);
        Assert.Empty(c.OtherTextFields);
    }

    [RequiresOriginalAssetsFact]
    public void EveryRawFieldMatchesThePinnedRowAndAllOthersAreZero()
    {
        var c = Of(1058);
        // Every non-zero field and every text field of row 120; any index not listed here must be the raw text "0".
        var expected = new Dictionary<int, string>
        {
            [0] = "6",
            [1] = "v57",
            [2] = "1058",
            [3] = "MiniBioMis-Child-Left",
            [4] = "ChildProjectiles",
            [5] = "",
            [6] = "",
            [7] = "1000",
            [8] = "0",
            [11] = "2",
            [12] = "1",
            [13] = "-1",
            [15] = "-1",
            [17] = "44800",
            [18] = "1",
            [20] = "0",
            [23] = "None",
            [24] = "None",
            [31] = "0",
            [54] = "150",
            [55] = "150",
            [56] = "-1",
            [66] = "400",
            [71] = "None",
            [72] = "None",
            [79] = "None",
            [80] = "None",
            [86] = "1",
            [87] = "1",
            [93] = "10000",
            [94] = "1200",
            [101] = "2500",
            [103] = "1000",
            [105] = "1000",
            [106] = "1000",
            [108] = "40",
            [110] = "2000",
            [111] = "50",
            [112] = "135",
            [113] = "-350",
            [114] = "75",
            [115] = "10",
            [119] = "8",
            [120] = "72",
            [121] = "300",
            [123] = "20",
            [125] = "50",
            [129] = "50",
            [141] = "-1",
            [142] = "0",
            [146] = "56",
            [147] = "",
            [148] = "1",
            [155] = "56",
            [156] = "10000",
            [157] = "3000",
            [171] = "56",
            [172] = "450000",
            [174] = "2",
            [175] = "None",
            [176] = "None",
            [177] = "24",
            [178] = "1",
            [183] = "WeaponEffects",
            [184] = "BioMissileSmall",
            [187] = "50",
            [189] = "-5",
            [191] = "None",
            [192] = "None",
            [199] = "ExplosionEffects",
            [200] = "contrail3",
            [203] = "90",
            [204] = "-5",
            [205] = "-5",
            [206] = "50",
            [207] = "ExplosionEffects",
            [208] = "bombhit2b",
            [209] = "100",
            [210] = "-1",
            [211] = "50",
            [214] = "80",
            [215] = "WeaponSounds",
            [216] = "missile1",
            [217] = "4",
            [219] = "WeaponSounds",
            [220] = "Explode1",
            [221] = "3",
            [223] = "None",
            [224] = "None",
        };
        Assert.Equal(227, c.Fields.Count);
        foreach (var i in Enumerable.Range(0, 227))
        {
            Assert.Equal(i, c.Fields[i].Index);
            Assert.Equal(expected.TryGetValue(i, out var want) ? want : "0", c.Fields[i].Value);
        }
    }

    [RequiresOriginalAssetsFact]
    public void AssetPairsAreTheElevenStructuralPairs()
    {
        var c = Of(1058);
        (int first, string archive, string member, string ints)[] expected =
        [
            (23, "None", "None", "0, 0, 0, 0, 0, 0"),
            (71, "None", "None", "0, 0, 0, 0, 0, 0"),
            (79, "None", "None", "0, 0, 0, 0, 0, 1"),
            (175, "None", "None", "24, 1, 0, 0, 0, 0"),
            (183, "WeaponEffects", "BioMissileSmall", "0, 0, 50, 0, -5, 0"),
            (191, "None", "None", "0, 0, 0, 0, 0, 0"),
            (199, "ExplosionEffects", "contrail3", "0, 0, 90, -5, -5, 50"),
            (207, "ExplosionEffects", "bombhit2b", "100, -1, 50, 0, 0, 80"),
            (215, "WeaponSounds", "missile1", "4, 0"),
            (219, "WeaponSounds", "Explode1", "3, 0"),
            (223, "None", "None", "0, 0"),
        ];
        Assert.Equal(expected, c.AssetPairs.Select(a => (a.FirstFieldIndex, a.Archive, a.Member, string.Join(", ", a.TrailingInts.Select(i => i.Value)))));
        Assert.Equal(11, c.AssetPairs.Count);
        Assert.Equal(5, c.AssetPairs.Count(a => !a.IsNone));
        Assert.Equal(226, c.AssetPairs[^1].LastFieldIndex);
        Assert.Equal(6, c.AssetPairs[4].TrailingInts.Count);
        Assert.Equal((183, "WeaponEffects", "BioMissileSmall"), (c.AssetPairs[4].FirstFieldIndex, c.AssetPairs[4].Archive, c.AssetPairs[4].Member));
    }

    [RequiresOriginalAssetsFact]
    public void UnresolvedIsExactlyHeldCategoryPlusFiveBloMembers()
    {
        var c = Of(1058);
        Assert.Equal(6, c.Unresolved.Count);
        Assert.Equal(1, c.Unresolved.Count(x => x.Kind == "HeldCategoryMapping"));
        Assert.Equal(5, c.Unresolved.Count(x => x.Kind == "BloMember"));
        Assert.Equal(
            [
                ("HeldCategoryMapping", (int?)20, "0"),
                // BloMember FieldIndex is the member field (pair first field + 1), per OriginalItemReferenceResolver.
                ("BloMember", (int?)184, "WeaponEffects,BioMissileSmall"),
                ("BloMember", (int?)200, "ExplosionEffects,contrail3"),
                ("BloMember", (int?)208, "ExplosionEffects,bombhit2b"),
                ("BloMember", (int?)216, "WeaponSounds,missile1"),
                ("BloMember", (int?)220, "WeaponSounds,Explode1"),
            ],
            c.Unresolved.Select(u => (u.Kind, u.FieldIndex, u.Raw)));
        Assert.Equal(227, c.NamedFields.Count + c.UnnamedFieldIndices.Count);
    }

    [RequiresOriginalAssetsFact]
    public void ReverseReferencesAreExactlyTheTwoType8Entries()
    {
        var c = Of(1058);
        // File order: the Bio Missile Launcher (row 123) first, then BioStorm-Blast (row 127, fourth entry at f[97 + 3*6] = f[115]).
        OriginalItemReverseReference[] expected =
        [
            new(OriginalItemReverseKinds.MultiItemEntryOf, "ITM/Rogue_mp.itm", 123, 97, 3010, "Bio Missile Launcher", "f[97]=1058"),
            new(OriginalItemReverseKinds.MultiItemEntryOf, "ITM/Rogue_mp.itm", 127, 115, 3012, "BioStorm-Blast", "f[115]=1058"),
        ];
        Assert.Equal(expected, c.ReverseReferences);
        Assert.DoesNotContain(c.ReverseReferences, r => r.Kind is OriginalItemReverseKinds.AmmoOf or OriginalItemReverseKinds.ExplodeChildOf or OriginalItemReverseKinds.HullDropItem or OriginalItemReverseKinds.EventItemName);
    }

    [RequiresOriginalAssetsFact]
    public void BothParentType8RowsList1058AtThePinnedEntryFields()
    {
        var launcher = Of(3010);
        Assert.Equal((123, 8, "Bio Missile Launcher"), (launcher.RowNumber, launcher.RecordType, launcher.Name));
        Assert.Equal(1058, launcher.MultiItemEntries[0].ItemId);
        Assert.Equal(1058, launcher.MultiItemEntries[0].RawFields[0]);

        var blast = Of(3012);
        Assert.Equal((127, 8, "BioStorm-Blast"), (blast.RowNumber, blast.RecordType, blast.Name));
        // The fourth entry (index 3) sits at f[97 + 3*6] = f[115], matching the reverse reference above.
        Assert.Equal(1058, blast.MultiItemEntries[3].ItemId);
        Assert.Equal(1058, blast.MultiItemEntries[3].RawFields[0]);
        Assert.Equal(97 + 3 * OriginalWeaponChain.MultiItemEntryStride, 115);
    }
}
