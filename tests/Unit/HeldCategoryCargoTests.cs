using RogueTrader.OriginalData;
using RogueTrader.Simulation;
using RogueTrader.Trading;
using Xunit;

namespace RogueTrader.UnitTests;

public sealed class HeldCategoryCargoTests
{
    private static CargoCatalog Cat() => new(1_000_000, [
        new("2003", 1) { HeldCategory = 15, ExtendedLimit = 50 },
        new("2004", 1) { HeldCategory = 15, ExtendedLimit = 50 },
        new("2008", 1) { HeldCategory = 16, ExtendedLimit = 25 },
        new("2005", 1) { HeldCategory = 17, ExtendedLimit = 50 },
        new("2006", 1) { HeldCategory = 17, ExtendedLimit = 50 },
        new("2019", 1) { HeldCategory = 20, ExtendedLimit = 35 },
        new("2020", 1) { HeldCategory = 20, ExtendedLimit = 35 },
        new("9999", 1),
    ]);
    private static Dictionary<string, int> D(params (string, int)[] xs) => xs.ToDictionary(x => x.Item1, x => x.Item2);

    [Fact] public void Mixed30Plus15_AllowsOnly5() { var h = new CargoHold(Cat(), D(("2003", 30), ("2004", 15))); Assert.Equal(5, h.MaxAccept("2003")); Assert.Equal(5, h.MaxAccept("2004")); }
    [Fact] public void AtCapZero_OneBelowOne() { var h = new CargoHold(Cat(), D(("2003", 50))); Assert.Equal(0, h.MaxAccept("2003")); var h2 = new CargoHold(Cat(), D(("2003", 49))); Assert.Equal(1, h2.MaxAccept("2003")); }
    [Fact] public void PartialPickup() { var h = new CargoHold(Cat()); var r = h.Add("2008", 30); Assert.Equal(25, r.Accepted); Assert.Equal(5, r.Refused); }
    [Fact] public void CategoriesIndependent() { var h = new CargoHold(Cat(), D(("2003", 50))); Assert.Equal(25, h.MaxAccept("2008")); }
    [Fact] public void FitsStrict() { Assert.False(Cat().Fits(D(("2003", 30), ("2004", 21)))); Assert.True(Cat().Fits(D(("2003", 30), ("2004", 20)))); }
    [Fact] public void AllowsChangeShrinkOnly() { Assert.False(Cat().AllowsChange(D(("2003", 50)), D(("2003", 51)))); Assert.True(Cat().AllowsChange(D(("2003", 51)), D(("2003", 51)))); Assert.True(Cat().AllowsChange(D(("2003", 51)), D(("2004", 51)))); Assert.True(Cat().AllowsChange(D(("2003", 51)), D(("2003", 10)))); }
    [Fact] public void OverCapLoadsUnchanged() { var h = new CargoHold(Cat(), D(("2003", 60))); Assert.Equal(60, h.Quantity("2003")); Assert.Equal(0, h.MaxAccept("2003")); }
    [Fact] public void RefineOneToOneNeverBlocked() { var h = new CargoHold(Cat(), D(("2003", 50))); Assert.True(Cat().AllowsChange(h.Items, D(("2004", 50)))); }
    [Fact] public void UncappedItem() { var h = new CargoHold(Cat()); Assert.Equal(1_000_000, h.MaxAccept("9999")); }
    [Theory][InlineData("2003", 50)][InlineData("2008", 25)][InlineData("2019", 35)] public void Caps(string id, int cap) { Assert.Equal(cap, new CargoHold(Cat()).MaxAccept(id)); }
    [Fact] public void AllowsChangeDuplicateCurrentEntriesDoNotInflateCurrentTotal() { Assert.False(Cat().AllowsChange([new("2003", 30), new("2003", 30)], D(("2003", 51)))); Assert.True(Cat().AllowsChange([new("2003", 60), new("2003", 60)], D(("2003", 60)))); }
    [Fact] public void MixedCappedAndMinusOneSameCategoryThrows() { Assert.Throws<ArgumentException>(() => new CargoCatalog(10000, [new("2003", 1) { HeldCategory = 15, ExtendedLimit = 50 }, new("2004", 1) { HeldCategory = 15, ExtendedLimit = -1 }])); }
    [Fact] public void MixedCappedAndNullSameCategoryThrows() { Assert.Throws<ArgumentException>(() => new CargoCatalog(10000, [new("2003", 1) { HeldCategory = 15, ExtendedLimit = 50 }, new("2004", 1) { HeldCategory = 15, ExtendedLimit = null }])); }
    [Fact] public void UniformUncappedCategoryStillAllowed() { var c = new CargoCatalog(10000, [new("9001", 1) { HeldCategory = 18, ExtendedLimit = -1 }, new("9002", 1) { HeldCategory = 18, ExtendedLimit = null }]); Assert.Equal(10000, new CargoHold(c).MaxAccept("9001")); }

    [RequiresOriginalAssetsFact]
    public void VehHullOverridesAllMinusOne()
    {
        var veh = RawRecordReader.Parse(AssetIntegrity.ReadVerified(OriginalAssets.Root!, PinnedAssets.Veh), PinnedAssets.Veh.RelativePath);
        var rows = veh.Where(r => r.RowNumber >= 18 && r.RowNumber <= 29).ToList();
        Assert.Equal(12, rows.Count);
        foreach (var r in rows) for (var f = VehComputerFields.HoldItemFirst; f < VehComputerFields.HoldItemFirst + VehComputerFields.HoldItemStride * VehComputerFields.HoldItemCount; f++) Assert.Equal(-1, r.Int(f).Value);
    }

    [RequiresOriginalAssetsFact]
    public void BuilderDerivesCaps()
    {
        var station = OriginalStationBuilder.Build(OriginalAssets.Root!, TestWorld.RogueMap, TestWorld.RogueCatalog().Sector.Teams);
        var expect = new Dictionary<string, (int, int)> { ["2003"] = (15, 50), ["2004"] = (15, 50), ["2008"] = (16, 25), ["2005"] = (17, 50), ["2006"] = (17, 50), ["2019"] = (20, 35), ["2020"] = (20, 35) };
        // The caps must also survive into the hold the game uses, not only into the station's goods.
        var cargo = station.CreateCargoCatalog(100_000);
        foreach (var (id, (cat, cap)) in expect)
        {
            var g = station.Goods.Single(x => x.Id == id);
            Assert.Equal(cat, g.HeldCategory);
            Assert.Equal(cap, g.ExtendedLimit);
            Assert.Equal(cat, cargo.HeldCategory(id));
            Assert.Equal(cap, cargo.ExtendedLimit(cat));
        }
    }
}
