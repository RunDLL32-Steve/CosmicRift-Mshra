using System.Globalization;
using System.Text;

namespace RogueTrader.OriginalData;

/// <summary>
/// Pure display formatter for the archived Rogue <c>keys.txt</c> ("Keystroke Listing", RT-F368): renders an
/// <see cref="OriginalKeyListing"/> as plain text in file order, using the parser's already colour-stripped
/// section titles, labels and notes. Substitution tokens are printed exactly as <c>~~&lt;n&gt;key</c> and joined by
/// their raw separators; they are placeholders for the native client's binding table, which no pinned file
/// contains, so nothing here maps a token to a physical key. No I/O and no Godot dependency.
/// </summary>
public static class KeyListingHelp
{
    /// <summary>
    /// One header line per section (its stripped title), then one line per action of that section in file order:
    /// <c>&lt;Label&gt;: ~~&lt;n&gt;key[&lt;raw separator&gt; ~~&lt;m&gt;key][ &lt;Note&gt;]</c>. Lines are joined with <c>\n</c>
    /// and there is no trailing newline; an empty listing formats to the empty string.
    /// </summary>
    public static string Format(OriginalKeyListing listing)
    {
        ArgumentNullException.ThrowIfNull(listing);
        var lines = new List<string>(listing.Sections.Count + listing.Actions.Count);
        for (var sectionIndex = 0; sectionIndex < listing.Sections.Count; sectionIndex++)
        {
            lines.Add(listing.Sections[sectionIndex].Title);
            foreach (var action in listing.ActionsIn(sectionIndex))
                lines.Add(FormatAction(action));
        }
        return string.Join("\n", lines);
    }

    private static string FormatAction(KeyListingAction action)
    {
        var builder = new StringBuilder(action.Label);
        builder.Append(": ");
        for (var i = 0; i < action.Tokens.Count; i++)
        {
            if (i > 0 && i - 1 < action.Separators.Count)
                builder.Append(action.Separators[i - 1]);
            builder.Append("~~").Append(action.Tokens[i].ToString(CultureInfo.InvariantCulture)).Append("key");
        }
        if (action.Note is { Length: > 0 })
            builder.Append(' ').Append(action.Note);
        return builder.ToString();
    }
}
