using System.Collections;
using System.Globalization;
using System.Reflection;
using System.Text;
using RogueTrader.OriginalData;

namespace RogueTrader.UnitTests;

/// <summary>
/// What a card says about one ITM row. The required values are written down for every row. The optional ones have to be written down when the row has
/// something there: <see cref="OriginalItemPins.AssertRow(ItemPin)"/> fails on data that a pin leaves out, so a gap shows before a review does.
/// </summary>
public sealed record ItemPin
{
    public required int Row { get; init; }
    public required int Id { get; init; }
    public required string Name { get; init; }
    public required string Category { get; init; }
    public required int RecordType { get; init; }
    public required int FieldCount { get; init; }
    public required int Mass { get; init; }
    public required int Buy { get; init; }
    public required int Sell { get; init; }

    /// <summary>f[5] exactly as in the file, "" when empty.</summary>
    public required string Logic { get; init; }

    /// <summary>The skills of the logic in order, each with the name of its hull, or null when no hull has that skill.</summary>
    public (int Skill, string? Hull)[] Skills { get; init; } = [];
    public int[] Percents { get; init; } = [];

    /// <summary>Type 16 only: the logic copy f[31], the target skill f[32] and the hull with that skill.</summary>
    public (string Logic, int Skill, string Hull, int VehicleId)? Exchange { get; init; }

    /// <summary>The type-6 layout only: f[31] and f[142], also when they are 0.</summary>
    public int? AmmoItem { get; init; }
    public int? ExplodeItem { get; init; }

    /// <summary>The ids that the f[142] chain leads to, in order.</summary>
    public int[] Children { get; init; } = [];

    /// <summary>Type 8 only: field position, item id and item name of every entry in use.</summary>
    public (int Field, int Id, string Name)[] Entries { get; init; } = [];

    /// <summary>First field, archive and member of every asset pair, the empty "None" ones included.</summary>
    public (int Field, string Archive, string Member)[] Assets { get; init; } = [];

    /// <summary>Kind, row and record id of everything that names this item.</summary>
    public (string Kind, int Row, int? Id)[] NamedBy { get; init; } = [];

    /// <summary>Any further field the card names, by position, as the text in the file.</summary>
    public Dictionary<int, string> Fields { get; init; } = [];
}

/// <summary>
/// The checks that every card about original item rows needs. A test class of such a card has these three tests, and its own for anything more:
/// <code>
/// [RequiresOriginalAssetsFact] public void RowsMatchTheirPins() => OriginalItemPins.AssertRows(Pins);
/// [RequiresOriginalAssetsFact] public void LookupsRepeatAndFailWithoutATrace() => OriginalItemPins.AssertStable(Pins);
/// [Fact] public void MissingAssetsSkipInsteadOfPassing() => OriginalItemPins.AssertGated(GetType());
/// </code>
/// The expected values come from the original record, never from the output of the resolver. This names no field and claims nothing about how a row behaves.
/// </summary>
public static class OriginalItemPins
{
    private const int Unknown = 999999;
    private static readonly Lazy<OriginalItemReferenceResolver> Shared = new(Load);

    private static OriginalItemReferenceResolver Load() => OriginalItemReferenceResolver.Load(OriginalAssets.Root!);

    public static void AssertRows(IReadOnlyCollection<ItemPin> pins)
    {
        Assert.NotEmpty(pins);
        Assert.Equal(pins.Count, pins.Select(p => p.Id).Distinct().Count());
        Assert.Equal(pins.Count, pins.Select(p => p.Row).Distinct().Count());
        foreach (var pin in pins) AssertRow(pin);
    }

    /// <summary>Every value of the pin against the row, with one message that lists all differences.</summary>
    public static void AssertRow(ItemPin pin)
    {
        var differences = Differences(pin, Shared.Value.Resolve(pin.Id));
        Assert.True(differences.Count == 0, $"{pin.Name} ({pin.Id}):{Environment.NewLine}{string.Join(Environment.NewLine, differences)}");
    }

    internal static IReadOnlyList<string> Differences(ItemPin pin, OriginalItemReferences row)
    {
        var found = new List<string>();
        void Same(string what, object? expected, object? actual)
        {
            var (wanted, got) = (Text(expected), Text(actual));
            if (wanted != got) found.Add($"{what}: the pin says {wanted}, the row has {got}");
        }

        Same("source file", "ITM/Rogue_mp.itm", row.SourceFile);
        Same("version", "v57", row.VersionToken);
        Same("row", pin.Row, row.RowNumber);
        Same("id", pin.Id, row.Id);
        Same("name", pin.Name, row.Name);
        Same("category", pin.Category, row.Category);
        Same("record type", pin.RecordType, row.RecordType);
        Same("field count", pin.FieldCount, row.FieldCount);
        Same("mass", new OriginalInt(ItmFields.Mass, pin.Mass, pin.Mass < 0), row.Mass);
        Same("buy", new OriginalInt(ItmFields.Buy, pin.Buy, pin.Buy < 0), row.Buy);
        Same("sell", new OriginalInt(ItmFields.Sell, pin.Sell, pin.Sell < 0), row.Sell);
        Same("logic", pin.Logic, row.LogicRaw);
        Same("logic is empty", pin.Logic.Length == 0, row.Logic is SkillLogicEmpty);
        Same("skills", pin.Skills, row.SkillReferences.Select(s => (s.SkillId, s.Hull?.Name)));
        Same("percents", pin.Percents, row.PercentReferences);
        Same("hull exchange", pin.Exchange, row.ExchangeTargetSkill is { } skill
            ? (row.ExchangeLogicCopy, skill.Value, row.ExchangeTargetHull?.Name, row.ExchangeTargetHull?.VehicleId) : null);
        Same("ammo item f[31]", pin.AmmoItem, row.AmmoItemRaw?.Value);
        Same("explode item f[142]", pin.ExplodeItem, row.ExplodeItemRaw?.Value);
        Same("children", pin.Children, row.Chain?.Children.Select(c => c.Id) ?? []);
        Same("entries", pin.Entries, EntriesOf(row));
        Same("asset pairs", pin.Assets, row.AssetPairs.Select(a => (a.FirstFieldIndex, a.Archive, a.Member)));
        Same("named by", pin.NamedBy, row.ReverseReferences.Select(r => (r.Kind, r.Row, r.RecordId)));
        foreach (var (index, value) in pin.Fields.OrderBy(f => f.Key))
            Same($"f[{index}]", value, index >= 0 && index < row.FieldCount ? row.Fields[index].Value : null);
        return found;
    }

    /// <summary>The positions are read from the row itself, because an entry of the resolver does not say where it stood.</summary>
    private static IEnumerable<(int, int, string?)> EntriesOf(OriginalItemReferences row)
    {
        if (row.RecordType != OriginalWeaponChain.MultiItemType) return [];
        var fields = Enumerable.Range(0, row.FieldCount)
            .Where(f => f >= OriginalWeaponChain.MultiItemFirstEntryField && (f - OriginalWeaponChain.MultiItemFirstEntryField) % OriginalWeaponChain.MultiItemEntryStride == 0)
            .Where(f => row.Item.Record.Int(f).Value != 0).ToArray();
        Assert.Equal(fields.Length, row.MultiItemEntries.Count);
        return fields.Zip(row.MultiItemEntries, (field, entry) => (field, entry.ItemId, entry.Item?.Name));
    }

    /// <summary>
    /// The complete result of each row, not only its id: again on the same resolver and in reverse order, from a second fresh load, and after lookups that
    /// fail. The results held from before must not have changed either.
    /// </summary>
    public static void AssertStable(IReadOnlyCollection<ItemPin> pins)
    {
        Assert.NotEmpty(pins);
        var resolver = Load();
        var held = pins.Select(p => resolver.Resolve(p.Id)).ToArray();
        var before = held.Select(Snapshot).ToArray();
        foreach (var id in new[] { Unknown, 0, -1 })
            Assert.Throws<KeyNotFoundException>(() => resolver.Resolve(id));
        var fresh = Load();
        foreach (var (pin, i) in pins.Select((pin, i) => (pin, i)).Reverse())
        {
            Assert.Equal(before[i], Snapshot(resolver.Resolve(pin.Id)));
            Assert.Equal(before[i], Snapshot(fresh.Resolve(pin.Id)));
        }
        Assert.Equal(before, held.Select(Snapshot).ToArray());
    }

    /// <summary>Every test of the class that reads original data is skipped without it. Plain tests are named here, because each could pass on nothing.</summary>
    public static void AssertGated(Type tests, params string[] plain)
    {
        var methods = tests.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly)
            .Where(m => m.GetCustomAttributes<FactAttribute>().Any()).ToArray();
        var ungated = methods.Where(m => !m.GetCustomAttributes().Any(a => a is RequiresOriginalAssetsFactAttribute or RequiresOriginalAssetsTheoryAttribute))
            .Select(m => m.Name).ToArray();
        Assert.NotEqual(methods.Length, ungated.Length);
        var self = ungated.Except(plain).ToArray();
        Assert.True(self.Length == 1, $"Only the test that calls this may be a plain [Fact]. Without the original data these would pass or fail for nothing: {string.Join(", ", self)}");
        Assert.Equal(OriginalAssets.Root is null, new RequiresOriginalAssetsFactAttribute().Skip is not null);
        Assert.Equal(OriginalAssets.Root is null, new RequiresOriginalAssetsTheoryAttribute().Skip is not null);
    }

    /// <summary>Everything the resolver says about a row, as text. It walks all public properties, so a property added later is compared too.</summary>
    internal static string Snapshot(OriginalItemReferences row)
    {
        var text = new StringBuilder();
        Write(text, "", row, new HashSet<object>(ReferenceEqualityComparer.Instance));
        return text.ToString();
    }

    private static void Write(StringBuilder text, string path, object? value, HashSet<object> above)
    {
        if (value is null || value is string || value.GetType().IsPrimitive || value.GetType().IsEnum)
        {
            text.Append(path).Append(" = ").Append(Text(value)).Append('\n');
            return;
        }
        if (!value.GetType().IsValueType && !above.Add(value)) return;      // It holds itself. It was written further up
        if (value is IEnumerable list)
        {
            var i = 0;
            foreach (var one in list) Write(text, $"{path}[{i++}]", one, above);
            text.Append(path).Append(".Count = ").Append(i).Append('\n');
        }
        else
        {
            foreach (var property in value.GetType().GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.GetIndexParameters().Length == 0))
                Write(text, $"{path}.{property.Name}", property.GetValue(value), above);
            foreach (var field in value.GetType().GetFields(BindingFlags.Public | BindingFlags.Instance))       // Tuples
                Write(text, $"{path}.{field.Name}", field.GetValue(value), above);
        }
        if (!value.GetType().IsValueType) above.Remove(value);
    }

    private static string Text(object? value) => value switch
    {
        null => "nothing",
        string s => $"\"{s}\"",
        IEnumerable list => $"[{string.Join(", ", list.Cast<object?>().Select(Text))}]",
        IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
        _ => value.ToString() ?? "",
    };
}
