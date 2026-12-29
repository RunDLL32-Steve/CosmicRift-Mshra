using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// RT-F057 residual pin: NWS line 222 names "Advanced Fire Control" and no catalog item has that exact name
/// (unresolved), while each manufactory's ITM f[34]=2023 resolves to "Nanobot Control System" (row 199).
/// Skipped, never passed, without the pinned assets. The already-pinned manufactory/Nanobot/absence facts
/// stay in OriginalManufactoryTests.cs.
/// </summary>
public sealed class OriginalManufactoryAfcMismatchTests
{
    private static readonly Lazy<OriginalItemCatalog> Catalog = new(() => OriginalItemCatalog.Load(OriginalAssets.Root!));

    private static OriginalManufactoryRequirementReport Load() =>
        OriginalManufactoryRequirements.Load(OriginalAssets.Root!, Catalog.Value);

    [RequiresOriginalAssetsFact]
    public void NwsLine222VerbatimNamesAdvancedFireControlAndItIsUnresolved()
    {
        var report = Load();

        Assert.Equal(222, report.AdvancedFireControl.NwsLineNumber);
        Assert.Equal(report.Nws.Text(222), report.AdvancedFireControl.NwsLineText);
        Assert.Contains("Advanced Fire Control", report.AdvancedFireControl.NwsLineText);
        Assert.Equal("Advanced Fire Control", report.AdvancedFireControl.Name);
        Assert.False(report.AdvancedFireControl.IsResolved);
        Assert.True(report.AdvancedFireControl.IsUnresolved);
        Assert.Null(report.AdvancedFireControl.Item);
        Assert.Null(report.AdvancedFireControl.RequiredItemId);
    }

    [RequiresOriginalAssetsFact]
    public void ManufactoryF34RequirementsAreResolvedToNanobotDistinctlyFromAdvancedFireControl()
    {
        var report = Load();

        Assert.Equal(3, report.ManufactoryRequirements.Count);
        Assert.All(report.ManufactoryRequirements, requirement =>
        {
            Assert.True(requirement.IsResolved);
            Assert.False(requirement.IsUnresolved);
            Assert.Equal(2023, requirement.RequiredItemId);
            Assert.Equal("Nanobot Control System", requirement.Name);
            Assert.Equal("Nanobot Control System", requirement.Item!.Name);
            Assert.Equal(199, requirement.Item.RowNumber);
            Assert.Equal(2023, requirement.Item.Id);
            Assert.Null(requirement.NwsLineNumber);
            Assert.Null(requirement.NwsLineText);
            Assert.NotEqual(report.AdvancedFireControl.Name, requirement.Name);
        });
        Assert.NotEqual(report.AdvancedFireControl.IsResolved, report.ManufactoryRequirements[0].IsResolved);
    }
}
