using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// RT-F221..RT-F226 catalog identity pins for ITM/Rogue_mp.itm rows 151-156, copied from
/// docs/original-research/FEATURE_CATALOG.md. Raw identity fields only; no operational semantics
/// are asserted. Asset-dependent tests are reported Skipped (never silently passed) without
/// the canonical assets.
/// </summary>
public sealed class OriginalItemPinsRtF221F226Tests
{
    public sealed record Pin(string Rt, int Row, int Type, int Id, string Name, string Category, string Logic, int Mass, int Buy, int Sell);

    private static readonly Pin[] Rows =
    [
        new("RT-F221", 151, 15, 41, "Remove Armor", "Resources", "", 0, 0, 0),
        new("RT-F222", 152, 1, 42, "ArmorRemoveHack", "Child Effects", "", 0, 0, 0),
        new("RT-F223", 153, 6, 1073, "Laser Cannon", "Beam Weapons", "", 0, 2000, 1500),
        new("RT-F224", 154, 8, 3016, "Dual Laser Cannon", "Beam Weapons", "10|1|15", 0, 4000, 3000),
        new("RT-F225", 155, 6, 1074, "Blackout Bomb", "Special Weapons", "(6|11|2)&!%1", 0, 8500, 6000),
        new("RT-F226", 156, 6, 1076, "Disabler", "Special Weapons", "(6|11|2)&!%1", 0, 9000, 7000),
    ];

    public static IEnumerable<object[]> Pins => Rows.Select(r => new object[] { r });

    private static readonly Lazy<OriginalItemCatalog> Catalog = new(() => OriginalItemCatalog.Load(OriginalAssets.Root!));

    [RequiresOriginalAssetsTheory]
    [MemberData(nameof(Pins))]
    public void RowMatchesPinnedCatalog(Pin pin)
    {
        var item = Catalog.Value.ById(pin.Id);
        Assert.Equal(pin.Row, item.RowNumber);
        Assert.Equal(pin.Type, item.RecordType);
        Assert.Equal(pin.Id, item.Id);
        Assert.Equal(pin.Name, item.Name);
        Assert.Equal(pin.Category, item.Category);
        Assert.Equal(pin.Logic, item.Record.Value(5));
        Assert.Equal(pin.Mass, item.Mass.Value);
        Assert.Equal(pin.Buy, item.Buy.Value);
        Assert.Equal(pin.Sell, item.Sell.Value);
    }

    [RequiresOriginalAssetsFact]
    public void SixIdsAreEachPresentExactlyOnce()
    {
        foreach (var pin in Rows)
            Assert.Single(Catalog.Value.Items, i => i.Id == pin.Id);
    }

    [RequiresOriginalAssetsFact]
    public void UnknownIdsThrowKeyNotFound()
    {
        Assert.Throws<KeyNotFoundException>(() => Catalog.Value.ById(-1));
        Assert.Throws<KeyNotFoundException>(() => Catalog.Value.ById(0));
        Assert.Throws<KeyNotFoundException>(() => Catalog.Value.ById(999999));
    }

    [RequiresOriginalAssetsFact]
    public void RepeatedLookupReturnsSameItem()
    {
        foreach (var pin in Rows)
        {
            var first = Catalog.Value.ById(pin.Id);
            var second = Catalog.Value.ById(pin.Id);
            Assert.Same(first, second);
            Assert.Equal(pin.Row, second.RowNumber);
            Assert.Equal(pin.Logic, second.Record.Value(5));
        }
    }

    [RequiresOriginalAssetsFact]
    public void MixedValuesAcrossSixRowsAreNotUniform()
    {
        var items = Rows.Select(p => Catalog.Value.ById(p.Id)).ToArray();
        Assert.Equal(3, items.Select(i => i.Record.Value(5)).Distinct().Count());
        Assert.Equal(4, items.Select(i => i.Category).Distinct().Count());
        Assert.Equal(4, items.Select(i => i.RecordType).Distinct().Count());
        Assert.Equal(5, items.Select(i => i.Buy.Value).Distinct().Count());
        Assert.Equal(5, items.Select(i => i.Sell.Value).Distinct().Count());
    }
}
