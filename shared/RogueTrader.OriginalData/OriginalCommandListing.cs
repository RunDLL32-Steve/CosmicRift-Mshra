using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace RogueTrader.OriginalData;

/// <summary>One section header line (<c>~B~4Title~2~B</c>) of the archived infcmdlst.txt, with the colour codes kept raw and stripped.</summary>
/// <param name="Suffix">Stripped text after the closing <c>~2~B</c> (e.g. the <c>%commands</c> usage note), empty when none.</param>
public sealed record CommandListingSection(int LineNumber, string RawLine, string Title, string Suffix);

/// <summary>One command line (<c> ~5&lt;command&gt;~2 - &lt;description&gt;</c>) of the archived infcmdlst.txt.</summary>
public sealed record CommandListingEntry(
    int LineNumber,
    int SectionIndex,
    string RawLine,
    string RawCommand,
    string Command,
    string RawDescription,
    string Description);

/// <summary>A non-blank line after the last entry (footer/signature), kept raw and colour-stripped.</summary>
public sealed record CommandListingTrailingLine(int LineNumber, string RawLine, string Text);

/// <summary>
/// Raw-preserving reader for the archived Rogue <c>infcmdlst.txt</c> (the "Command Listing", RT-F369 source). The file is
/// NOT in the pinned fowlmouth/cosmic-rift-assets clone and is NOT redistributed in this repository (licence unknown); it is
/// read from a caller-supplied path and verified against its pinned provenance (SOURCE_MANIFEST.json: InfantryOnline/Zone-Assets
/// commit 401633b9, git blob d644a34e, 11315 bytes, plus the SHA-256 recorded here) before parsing. Colour codes
/// (<c>~B ~1 ~2 ~4 ~5</c>) are kept raw and also stripped. Help display only: no listed command is executed here.
/// </summary>
public sealed class OriginalCommandListing
{
    public const string SourceRepository = "InfantryOnline/Zone-Assets";
    public const string SourceCommit = "401633b9b6829d9e5ae56b76a2563b1b95bbe4b9";
    public const string SourcePath = "Incompatible Zone Archives/SilentClientCrash/rogue/infcmdlst.txt";
    public const long Length = 11315;
    public const string GitBlobSha1 = "d644a34e08d6a3238e03eceedd8a36d3409d4f7e";
    public const string Sha256 = "d9202b00d892c097ee4019bbbae9cb24cb999d622cba8156b3cbe11b688208a1";

    private static readonly Regex ColourCode = new(@"~[0-9A-Za-z]", RegexOptions.CultureInvariant);
    private const string TitleOpen = "~B~1";
    private const string HeaderOpen = "~B~4";
    private const string CodeClose = "~2~B";
    private const string EntryDelimiter = "~2 - ";

    private OriginalCommandListing(string title, IReadOnlyList<CommandListingSection> sections,
        IReadOnlyList<CommandListingEntry> entries, IReadOnlyList<CommandListingTrailingLine> trailingLines, int lineCount)
    {
        Title = title;
        Sections = sections;
        Entries = entries;
        TrailingLines = trailingLines;
        LineCount = lineCount;
    }

    /// <summary>Stripped title text (pinned file: "The commands explained").</summary>
    public string Title { get; }

    /// <summary>Number of text lines in the file (a final line terminator does not start a new line).</summary>
    public int LineCount { get; }

    public IReadOnlyList<CommandListingSection> Sections { get; }

    /// <summary>All command entries in file order.</summary>
    public IReadOnlyList<CommandListingEntry> Entries { get; }

    /// <summary>Lines after the last entry (footer/signature) in file order.</summary>
    public IReadOnlyList<CommandListingTrailingLine> TrailingLines { get; }

    public IReadOnlyList<CommandListingEntry> EntriesIn(int sectionIndex) =>
        Entries.Where(e => e.SectionIndex == sectionIndex).ToList();

    /// <summary>Git blob id of <paramref name="bytes"/>: lowercase hex of sha1("blob &lt;length&gt;\0" + bytes).</summary>
    public static string GitBlobSha1Hex(ReadOnlySpan<byte> bytes)
    {
        var header = Encoding.ASCII.GetBytes("blob " + bytes.Length.ToString(System.Globalization.CultureInfo.InvariantCulture) + "\0");
        var all = new byte[header.Length + bytes.Length];
        header.CopyTo(all, 0);
        bytes.CopyTo(all.AsSpan(header.Length));
        return Convert.ToHexString(SHA1.HashData(all)).ToLowerInvariant();
    }

    /// <summary>Throws <see cref="AssetIntegrityException"/> unless the bytes match the pinned length, git blob SHA-1 and SHA-256.</summary>
    public static void Verify(ReadOnlySpan<byte> bytes)
    {
        if (bytes.Length != Length)
            throw new AssetIntegrityException(SourcePath, AssetIntegrityFailure.LengthMismatch, Length.ToString(), bytes.Length.ToString());
        var blob = GitBlobSha1Hex(bytes);
        if (!string.Equals(blob, GitBlobSha1, StringComparison.OrdinalIgnoreCase))
            throw new AssetIntegrityException(SourcePath, AssetIntegrityFailure.GitBlobSha1Mismatch, GitBlobSha1, blob);
        var sha = AssetIntegrity.Sha256Hex(bytes);
        if (!string.Equals(sha, Sha256, StringComparison.OrdinalIgnoreCase))
            throw new AssetIntegrityException(SourcePath, AssetIntegrityFailure.Sha256Mismatch, Sha256, sha);
    }

    /// <summary>Reads <paramref name="path"/> (a file outside the repository), verifies the pinned provenance, then parses it.</summary>
    public static OriginalCommandListing Load(string path)
    {
        if (!File.Exists(path))
            throw new AssetIntegrityException(SourcePath, AssetIntegrityFailure.Missing, "file present", "missing: " + path);
        var bytes = File.ReadAllBytes(path);
        Verify(bytes);
        return Parse(Encoding.Latin1.GetString(bytes), SourcePath);
    }

    /// <summary>
    /// Parses infcmdlst.txt text with no provenance check (synthetic tests). Blank lines and dashes-only separators are skipped.
    /// The first non-blank line must be the title; section headers and entries follow; once a non-blank line that is neither
    /// appears after at least one entry, every later non-blank line must also be such a line (the trailing part). Anything
    /// else raises <see cref="OriginalDataException"/>, so nothing is silently dropped.
    /// </summary>
    public static OriginalCommandListing Parse(string text, string sourceFile)
    {
        var sections = new List<CommandListingSection>();
        var entries = new List<CommandListingEntry>();
        var trailing = new List<CommandListingTrailingLine>();
        var lines = text.Split('\n');
        var count = lines.Length;
        if (count > 0 && lines[^1].Length == 0) count--;
        string? title = null;
        var inTrailing = false;
        for (var i = 0; i < count; i++)
        {
            var raw = lines[i].TrimEnd('\r');
            var no = i + 1;
            if (raw.Trim().Length == 0) continue;
            if (IsSeparator(raw)) continue;
            if (raw.StartsWith(TitleOpen, StringComparison.Ordinal))
            {
                if (title is not null)
                    throw new OriginalDataException($"{sourceFile} line {no}: second title line; exactly one title is allowed.");
                title = ParseTitle(raw, sourceFile, no);
                continue;
            }
            if (title is null)
                throw new OriginalDataException($"{sourceFile} line {no}: expected the title line first.");
            if (IsHeader(raw))
            {
                if (inTrailing)
                    throw new OriginalDataException($"{sourceFile} line {no}: section header after the trailing part has started.");
                sections.Add(ParseHeader(raw, sourceFile, no));
                continue;
            }
            if (IsEntry(raw))
            {
                if (inTrailing)
                    throw new OriginalDataException($"{sourceFile} line {no}: command entry after the trailing part has started.");
                if (sections.Count == 0)
                    throw new OriginalDataException($"{sourceFile} line {no}: command entry before any section header.");
                entries.Add(ParseEntry(raw, no, sections.Count - 1, sourceFile));
                continue;
            }
            if (entries.Count == 0)
                throw new OriginalDataException($"{sourceFile} line {no}: unrecognised line before any command entry.");
            inTrailing = true;
            trailing.Add(new CommandListingTrailingLine(no, raw, Strip(raw, sourceFile, no).Trim()));
        }
        if (title is null)
            throw new OriginalDataException($"{sourceFile}: missing title line.");
        return new OriginalCommandListing(title, sections, entries, trailing, count);
    }

    private static bool IsSeparator(string raw)
    {
        var trimmed = raw.Trim();
        return trimmed.Length > 0 && trimmed.All(c => c == '-');
    }

    private static bool IsHeader(string raw) => raw.StartsWith(HeaderOpen, StringComparison.Ordinal);

    private static bool IsEntry(string raw) => raw.TrimStart().StartsWith("~5", StringComparison.Ordinal);

    private static string ParseTitle(string raw, string sourceFile, int no)
    {
        var close = raw.IndexOf(CodeClose, TitleOpen.Length, StringComparison.Ordinal);
        if (close < 0)
            throw new OriginalDataException($"{sourceFile} line {no}: title line has no closing '{CodeClose}'.");
        return Strip(raw[(TitleOpen.Length)..close], sourceFile, no).Trim();
    }

    private static CommandListingSection ParseHeader(string raw, string sourceFile, int no)
    {
        var close = raw.IndexOf(CodeClose, HeaderOpen.Length, StringComparison.Ordinal);
        if (close < 0)
            throw new OriginalDataException($"{sourceFile} line {no}: section header has no closing '{CodeClose}'.");
        var title = Strip(raw[(HeaderOpen.Length)..close], sourceFile, no).Trim();
        var suffix = Strip(raw[(close + CodeClose.Length)..], sourceFile, no).Trim();
        if (title.Length == 0)
            throw new OriginalDataException($"{sourceFile} line {no}: section header has an empty title.");
        return new CommandListingSection(no, raw, title, suffix);
    }

    private static CommandListingEntry ParseEntry(string raw, int no, int sectionIndex, string sourceFile)
    {
        var body = raw.TrimStart();
        var delimiter = body.IndexOf(EntryDelimiter, "~5".Length, StringComparison.Ordinal);
        if (delimiter < 0)
            throw new OriginalDataException($"{sourceFile} line {no}: command entry has no '{EntryDelimiter}' delimiter.");
        var rawCommand = body["~5".Length..delimiter];
        var rawDescription = body[(delimiter + EntryDelimiter.Length)..];
        var command = Strip(rawCommand, sourceFile, no).Trim();
        var description = Strip(rawDescription, sourceFile, no).Trim();
        if (command.Length == 0)
            throw new OriginalDataException($"{sourceFile} line {no}: command entry has an empty command.");
        if (description.Length == 0)
            throw new OriginalDataException($"{sourceFile} line {no}: command entry has an empty description.");
        return new CommandListingEntry(no, sectionIndex, raw, rawCommand, command, rawDescription, description);
    }

    /// <summary>Removes the two-character <c>~X</c> colour codes; a '~' that does not start such a code is an error.</summary>
    private static string Strip(string raw, string sourceFile, int no)
    {
        var stripped = ColourCode.Replace(raw, "");
        if (stripped.Contains('~'))
            throw new OriginalDataException($"{sourceFile} line {no}: unrecognised '~' sequence after removing colour codes.");
        return stripped;
    }
}

/// <summary>Plain-text rendering of a parsed <see cref="OriginalCommandListing"/> for the help display.</summary>
public static class CommandListingHelp
{
    /// <summary>
    /// Title on its own line, then per section a header line (<c>Title</c> plus <c> Suffix</c> when non-empty) followed by
    /// one <c>Command - Description</c> line per entry in file order, then each trailing line's text on its own line.
    /// Lines are joined with <c>\n</c> and there is no trailing newline.
    /// </summary>
    public static string Format(OriginalCommandListing listing)
    {
        ArgumentNullException.ThrowIfNull(listing);
        var lines = new List<string> { listing.Title };
        for (var s = 0; s < listing.Sections.Count; s++)
        {
            var section = listing.Sections[s];
            lines.Add(section.Suffix.Length > 0 ? section.Title + " " + section.Suffix : section.Title);
            foreach (var entry in listing.EntriesIn(s))
                lines.Add(entry.Command + " - " + entry.Description);
        }
        foreach (var trailing in listing.TrailingLines)
            lines.Add(trailing.Text);
        return string.Join("\n", lines);
    }
}
