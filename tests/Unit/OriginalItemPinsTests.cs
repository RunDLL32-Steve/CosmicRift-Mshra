using System.Collections;
using System.Reflection;
using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// The shared pin checks find every wrong and every left-out value, with one row of each layout: a weapon with skills, a launcher with a child, a type-8 row
/// with entries, a hull exchange, a row with a negative sell value and one with a percent reference. Tests are Skipped without the pinned assets.
/// </summary>
public sealed class OriginalItemPinsTests
{
    private static readonly ItemPin[] Pins =
    [
        new()
        {
            Row = 175, Id = 1085, Name = "Fusion Torch", Category = "Cannon", RecordType = 6, FieldCount = 227, Mass = 0, Buy = 5500, Sell = 4000, Logic = "5|10|1|4|8|15",
            Skills = [(5, "Rak'Kir"), (10, "Zag'Gir"), (1, "Skithist"), (4, "Mastakith"), (8, "Hornet"), (15, "Excelsior")], AmmoItem = 0, ExplodeItem = 0,
            Assets =
            [
                (23, "None", "None"), (71, "None", "None"), (79, "None", "None"), (175, "None", "None"), (183, "WeaponEffects", "rt_proj_flame_proj"), (191, "None", "None"),
                (199, "WeaponEffects", "rt_proj_flame_proj"), (207, "ExplosionEffects", "bombHit0a"), (215, "WeaponSounds", "gun5"), (219, "WeaponSounds", "explode0"), (223, "None", "None"),
            ],
            Fields = new() { [93] = "10000" },
        },
        new()
        {
            Row = 6, Id = 1047, Name = "MIRV Missile Launcher", Category = "Rocket/Missile Systems", RecordType = 6, FieldCount = 227, Mass = 0, Buy = 14000, Sell = 5000, Logic = "16|15",
            Skills = [(16, "Ravager"), (15, "Excelsior")], AmmoItem = 2002, ExplodeItem = 3008, Children = [3008],
            Assets =
            [
                (23, "None", "None"), (71, "None", "None"), (79, "None", "None"), (175, "None", "None"), (183, "TerranWeapons", "MirvMissile"), (191, "None", "None"),
                (199, "ExplosionEffects", "contrail2"), (207, "ExplosionEffects", "canonXplosionSm"), (215, "WeaponSounds", "missile2"), (219, "WeaponSounds", "Explode1"), (223, "None", "None"),
            ],
        },
        new()
        {
            Row = 16, Id = 3008, Name = "MIRV Missile-Blast", Category = "Child Effects", RecordType = 8, FieldCount = 133, Mass = 1000, Buy = 0, Sell = 0, Logic = "",
            Entries =
            [
                (97, 1045, "MicroMissile-Child-Left1"), (103, 1048, "MicroMissile-Child-Left2"), (109, 1045, "MicroMissile-Child-Left1"),
                (115, 1046, "MicroMissile-Child-Right1"), (121, 1049, "MicroMissile-Child-Right2"), (127, 1046, "MicroMissile-Child-Right1"),
            ],
            Assets = [(23, "None", "None"), (71, "None", "None"), (79, "None", "None"), (93, "WeaponSounds", "missile1")],
            NamedBy = [(OriginalItemReverseKinds.ExplodeChildOf, 6, 1047)],
        },
        new()
        {
            Row = 181, Id = 32, Name = "Hornet", Category = "Ship Hulls-Terran", RecordType = 16, FieldCount = 63, Mass = 0, Buy = 15000, Sell = 0, Logic = "2|15|16",
            Skills = [(2, "Asp"), (15, "Excelsior"), (16, "Ravager")], Exchange = ("2|15|16", 8, "Hornet", 2000), Assets = [(23, "None", "None")],
        },
        new()
        {
            Row = 2, Id = 1045, Name = "MicroMissile-Child-Left1", Category = "ChildProjectiles", RecordType = 6, FieldCount = 227, Mass = 1000, Buy = 0, Sell = -1, Logic = "",
            AmmoItem = 0, ExplodeItem = 0,
            Assets =
            [
                (23, "None", "None"), (71, "None", "None"), (79, "None", "None"), (175, "None", "None"), (183, "TerranWeapons", "MissileF"), (191, "None", "None"),
                (199, "ExplosionEffects", "contrail3"), (207, "ExplosionEffects", "canonXplosionSm"), (215, "WeaponSounds", "missile1"), (219, "WeaponSounds", "Explode1"), (223, "None", "None"),
            ],
            NamedBy = [(OriginalItemReverseKinds.MultiItemEntryOf, 16, 3008), (OriginalItemReverseKinds.MultiItemEntryOf, 16, 3008)],
        },
        new()
        {
            Row = 176, Id = 1086, Name = "Bio Orbitor-child-LT", Category = "ChildProjectiles", RecordType = 6, FieldCount = 227, Mass = 0, Buy = 0, Sell = 0, Logic = "(1|3|4|11)!%1",
            Skills = [(1, "Skithist"), (3, "Kragath"), (4, "Mastakith"), (11, "Tarthist")], Percents = [1], AmmoItem = 0, ExplodeItem = 0,
            Assets =
            [
                (23, "None", "None"), (71, "None", "None"), (79, "None", "None"), (175, "None", "None"), (183, "Ebombs", "EbulletA"), (191, "None", "None"),
                (199, "ExplosionEffects", "bullettrail2"), (207, "Ebombs", "EBulletHitA"), (215, "WeaponSounds", "gun3"), (219, "WeaponSounds", "PBombC"), (223, "None", "None"),
            ],
            NamedBy = [(OriginalItemReverseKinds.MultiItemEntryOf, 177, 3019)],
        },
    ];

    [RequiresOriginalAssetsFact]
    public void RowsMatchTheirPins() => OriginalItemPins.AssertRows(Pins);

    [RequiresOriginalAssetsFact]
    public void LookupsRepeatAndFailWithoutATrace() => OriginalItemPins.AssertStable(Pins);

    [Fact]
    public void MissingAssetsSkipInsteadOfPassing() => OriginalItemPins.AssertGated(GetType(), nameof(AnUngatedOrForgottenTestIsNamed));

    /// <summary>Changes or leaves out one value at a time, so a property added to the pin without a check fails here.</summary>
    [RequiresOriginalAssetsFact]
    public void EveryWrongOrMissingValueIsFound()
    {
        var resolver = OriginalItemReferenceResolver.Load(OriginalAssets.Root!);
        var copy = typeof(ItemPin).GetMethod("<Clone>$")!;
        foreach (var property in typeof(ItemPin).GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            var pin = Pins.First(p => property.GetValue(p) is { } value && (value is string or int || value is ICollection { Count: > 0 } || !value.GetType().IsArray && value is not ICollection));
            var row = resolver.Resolve(pin.Id);
            Assert.Empty(OriginalItemPins.Differences(pin, row));
            object? wrong = property.GetValue(pin) switch
            {
                int n => n + 1,
                string s => s + "x",
                Array a => Array.CreateInstance(a.GetType().GetElementType()!, 0),
                Dictionary<int, string> => new Dictionary<int, string> { [93] = "1", [9999] = "0" },
                _ => null,
            };
            var changed = (ItemPin)copy.Invoke(pin, null)!;
            property.SetValue(changed, wrong);
            Assert.NotEmpty(OriginalItemPins.Differences(changed, row));
        }
    }

    [RequiresOriginalAssetsFact]
    public void OnePositionOrNameInAListIsEnoughToFail()
    {
        var resolver = OriginalItemReferenceResolver.Load(OriginalAssets.Root!);
        var (torch, blast) = (Pins[0], Pins[2]);
        ItemPin[] wrong =
        [
            torch with { Skills = [.. torch.Skills.Reverse()] },
            torch with { Skills = [(5, null), .. torch.Skills.Skip(1)] },
            torch with { Assets = [(24, "None", "None"), .. torch.Assets.Skip(1)] },
            blast with { Entries = [(98, 1045, "MicroMissile-Child-Left1"), .. blast.Entries.Skip(1)] },
            blast with { Entries = [(97, 1045, "MicroMissile-Child-Left2"), .. blast.Entries.Skip(1)] },
            blast with { NamedBy = [(OriginalItemReverseKinds.AmmoOf, 6, 1047)] },
        ];
        foreach (var pin in wrong) Assert.Single(OriginalItemPins.Differences(pin, resolver.Resolve(pin.Id)));
    }

    [RequiresOriginalAssetsFact]
    public void ASnapshotHoldsWhatAPinDoesNotSay()
    {
        var resolver = OriginalItemReferenceResolver.Load(OriginalAssets.Root!);
        var text = OriginalItemPins.Snapshot(resolver.Resolve(1085));
        foreach (var part in new[] { ".AssetPairs[4].LastFieldIndex", ".AssetPairs[4].TrailingInts[0].Value", ".SkillReferences[0].Hull.VehicleId", ".Fields[226].Value", ".Unresolved[0].Reason", ".UnnamedFieldIndices.Count" })
            Assert.Contains($"\n{part} = ", text);
        Assert.NotEqual(text, OriginalItemPins.Snapshot(resolver.Resolve(1047)));
    }

    [Fact]
    public void AnUngatedOrForgottenTestIsNamed()
    {
        var error = Assert.ThrowsAny<Xunit.Sdk.XunitException>(() => OriginalItemPins.AssertGated(GetType()));
        Assert.Contains(nameof(AnUngatedOrForgottenTestIsNamed), error.Message);
    }
}
