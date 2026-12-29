namespace RogueTrader.OriginalData;

/// <summary>
/// One named computer requirement, kept distinct by source: an NWS-named requirement (line number and verbatim
/// text) or a manufactory ITM f[34] requirement (item id). Resolution is an exact-name or exact-id lookup in the
/// supplied catalog only; an unresolved reference is reported, never given an invented id or record.
/// </summary>
public sealed record OriginalComputerRequirement(
    string Name,
    bool IsResolved,
    OriginalItem? Item,
    int? NwsLineNumber,
    string? NwsLineText,
    int? RequiredItemId)
{
    public bool IsUnresolved => !IsResolved;
}

/// <summary>
/// Read-only RT-F057 view contrasting the two computer requirements that must not be conflated: the NWS-named
/// "Advanced Fire Control" (NWS line 222, for missiles/beam weapons) and each manufactory's ITM f[34]=2023
/// requirement. NWS text comes from hash-verified <see cref="OriginalNws.LoadRogue"/> and manufactories from
/// <see cref="OriginalManufactories.Load"/>; no recipe, cost, timing or f[34]/f[35] value is changed here.
/// </summary>
public sealed class OriginalManufactoryRequirementReport
{
    internal OriginalManufactoryRequirementReport(
        OriginalNws nws,
        OriginalComputerRequirement advancedFireControl,
        IReadOnlyList<OriginalComputerRequirement> manufactoryRequirements)
    {
        Nws = nws;
        AdvancedFireControl = advancedFireControl;
        ManufactoryRequirements = manufactoryRequirements;
    }

    /// <summary>The hash-verified NWS/Rogue.nws text; use <see cref="OriginalNws.Text"/> for any line verbatim.</summary>
    public OriginalNws Nws { get; }

    /// <summary>NWS line 222's "Advanced Fire Control": unresolved unless an item has that exact name.</summary>
    public OriginalComputerRequirement AdvancedFireControl { get; }

    /// <summary>One entry per manufactory, in manufactory order, from its ITM f[34] (not from NWS).</summary>
    public IReadOnlyList<OriginalComputerRequirement> ManufactoryRequirements { get; }
}

public static class OriginalManufactoryRequirements
{
    public const string AdvancedFireControlName = "Advanced Fire Control";
    public const int AdvancedFireControlNwsLine = 222;

    public static OriginalManufactoryRequirementReport Load(string assetsRoot, OriginalItemCatalog items)
    {
        var nws = OriginalNws.LoadRogue(assetsRoot);
        return Resolve(nws, OriginalManufactories.Load(assetsRoot, items), items);
    }

    public static OriginalManufactoryRequirementReport Resolve(
        OriginalNws nws,
        IReadOnlyList<OriginalManufactory> manufactories,
        OriginalItemCatalog items)
    {
        var afcItem = items.Items.FirstOrDefault(i => i.Name == AdvancedFireControlName);
        var advancedFireControl = new OriginalComputerRequirement(
            AdvancedFireControlName,
            afcItem is not null,
            afcItem,
            AdvancedFireControlNwsLine,
            nws.Text(AdvancedFireControlNwsLine),
            afcItem?.Id);

        var manufactoryRequirements = new List<OriginalComputerRequirement>();
        foreach (var manufactory in manufactories)
        {
            var required = manufactory.RequiredComputer
                ?? throw new OriginalDataException(
                    $"{manufactory.Item.Record.SourceFile} row {manufactory.Item.RowNumber}: ITM f[{OriginalManufactories.RequiredComputerField}]={manufactory.RequiredComputerId.Value} does not resolve to a catalog item.");
            manufactoryRequirements.Add(new OriginalComputerRequirement(
                required.Name,
                true,
                required,
                null,
                null,
                manufactory.RequiredComputerId.Value));
        }
        return new OriginalManufactoryRequirementReport(nws, advancedFireControl, manufactoryRequirements);
    }
}
