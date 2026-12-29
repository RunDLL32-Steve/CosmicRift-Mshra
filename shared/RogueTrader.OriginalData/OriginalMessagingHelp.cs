using System.Collections.ObjectModel;
using System.Security.Cryptography;
using System.Text;

namespace RogueTrader.OriginalData;

/// <summary>One heading and its raw body lines of the archived comms.txt (RT-F370).</summary>
public sealed record MessagingHelpSection(
    int LineNumber,
    string Heading,
    IReadOnlyList<string> BodyLines)
{
    /// <summary>Alias for <see cref="Heading"/>.</summary>
    public string Title => Heading;

    /// <summary>Alias for <see cref="BodyLines"/>.</summary>
    public IReadOnlyList<string> Lines => BodyLines;

    /// <summary>Alias for <see cref="BodyLines"/>.</summary>
    public IReadOnlyList<string> Body => BodyLines;
}

/// <summary>
/// Raw-preserving reader for the archived Rogue <c>comms.txt</c> (the "Messaging System" help, RT-F370).
/// The file is NOT committed (licence unknown); it is read from a caller-supplied path and verified against its pinned
/// provenance (SOURCE_MANIFEST.json: InfantryOnline/Zone-Assets commit 401633b9, git blob 66b8d4fc, 1692 bytes, plus
/// the SHA-256 recorded here) before parsing. Body lines are kept verbatim as Latin-1 text: blank lines inside a
/// section are preserved and non-ASCII bytes are kept as Latin-1 characters, never transliterated or replaced.
/// Help display only: no chat, private-message, teammate-channel or <c>?chat</c> routing is implemented here.
/// </summary>
public sealed class OriginalMessagingHelp
{
    public const string SourceRepository = "InfantryOnline/Zone-Assets";
    public const string SourceCommit = "401633b9b6829d9e5ae56b76a2563b1b95bbe4b9";
    public const string SourcePath = "Incompatible Zone Archives/SilentClientCrash/rogue/comms.txt";
    public const long Length = 1692;
    public const string GitBlobSha1 = "66b8d4fc47ec43c8112f2e2ce08e7c6da3a9f7e4";
    public const string Sha256 = "a9cf2b48ff37d8dae0e17ecd356573a36283c8a2b9ccaefbcfe12a089c920747";

    /// <summary>The six heading lines of the archived file, in file order (ordinal, case-sensitive).</summary>
    public static readonly IReadOnlyList<string> Headings = new ReadOnlyCollection<string>(
    [
        "COMMUNICATION",
        "Simple Message",
        "Teammate Message",
        "Private Message",
        "QuickBack Message",
        "Chat channels",
    ]);

    private static readonly HashSet<string> HeadingSet = new(Headings, StringComparer.Ordinal);

    private OriginalMessagingHelp(IReadOnlyList<MessagingHelpSection> sections, int lineCount, string sourceFile)
    {
        Sections = sections;
        LineCount = lineCount;
        SourceFile = sourceFile;
    }

    /// <summary>Number of text lines in the file (a final line terminator does not start a new line).</summary>
    public int LineCount { get; }

    /// <summary>Sections in file order.</summary>
    public IReadOnlyList<MessagingHelpSection> Sections { get; }

    /// <summary>The source file name the document was parsed from.</summary>
    public string SourceFile { get; }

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
    public static OriginalMessagingHelp Load(string path)
    {
        if (!File.Exists(path))
            throw new AssetIntegrityException(SourcePath, AssetIntegrityFailure.Missing, "file present", "missing: " + path);
        var bytes = File.ReadAllBytes(path);
        Verify(bytes);
        return Parse(Encoding.Latin1.GetString(bytes), SourcePath);
    }

    /// <summary>
    /// Parses comms.txt text with no provenance check (synthetic tests). A line is a heading only when it equals one of
    /// the six known heading strings exactly (ordinal, case-sensitive); every other line is a body line of the current
    /// section, kept verbatim (including blank lines and leading/trailing spaces). CRLF is accepted. A repeated
    /// heading starts a new section (sections are never merged). Body before the first heading, and an empty or
    /// blank-only document, raise <see cref="OriginalDataException"/>. Returned sections and body lines are
    /// read-only snapshots: neither a <c>List&lt;T&gt;</c> nor an array backing store is exposed.
    /// </summary>
    public static OriginalMessagingHelp Parse(string text, string sourceFile)
    {
        ArgumentNullException.ThrowIfNull(text);
        var lines = text.Split('\n');
        var count = lines.Length;
        if (count > 0 && lines[^1].Length == 0) count--;
        var sections = new List<(int LineNumber, string Heading, List<string> Body)>();
        for (var i = 0; i < count; i++)
        {
            var raw = lines[i];
            if (raw.EndsWith('\r')) raw = raw[..^1];
            if (HeadingSet.Contains(raw))
            {
                sections.Add((i + 1, raw, []));
                continue;
            }
            if (sections.Count == 0)
                throw new OriginalDataException($"{sourceFile} line {i + 1}: body line before the first heading.");
            sections[^1].Body.Add(raw);
        }
        if (sections.Count == 0)
            throw new OriginalDataException($"{sourceFile}: no heading found; the document is empty or contains only blank lines.");
        var built = sections
            .Select(s => new MessagingHelpSection(s.LineNumber, s.Heading, new ReadOnlyCollection<string>(s.Body.ToArray())))
            .ToArray();
        return new OriginalMessagingHelp(new ReadOnlyCollection<MessagingHelpSection>(built), count, sourceFile);
    }
}

/// <summary>Plain-text formatter for the messaging help: headings and body lines in file order, joined with '\n'.</summary>
public static class MessagingHelp
{
    /// <summary>Formats <paramref name="help"/> as plain text with no trailing newline.</summary>
    public static string Format(OriginalMessagingHelp help)
    {
        ArgumentNullException.ThrowIfNull(help);
        var lines = new List<string>();
        foreach (var section in help.Sections)
        {
            lines.Add(section.Heading);
            lines.AddRange(section.BodyLines);
        }
        return string.Join("\n", lines);
    }
}
