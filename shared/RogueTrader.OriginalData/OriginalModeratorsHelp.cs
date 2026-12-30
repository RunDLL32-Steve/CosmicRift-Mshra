using System.Text;

namespace RogueTrader.OriginalData;

/// <summary>
/// Raw-preserving reader for the archived Rogue <c>mods.txt</c> (the "Moderators" help, RT-F372). The file is NOT
/// redistributed in this repository (licence unknown); it is read from a caller-supplied path and verified against
/// its pinned provenance (SOURCE_MANIFEST.json: InfantryOnline/Zone-Assets commit 401633b9, git blob 95680c2f,
/// 2942 bytes, SHA-256 recorded here) before parsing. The roster is historical (dated June 21, 2010 in the file);
/// it is never a current operational roster. Lines are kept raw: <c>~</c> colour codes, blank lines and trailing
/// spaces are preserved exactly, with no section parsing and no colour stripping.
/// </summary>
public sealed class OriginalModeratorsHelp
{
    public const string SourceRepository = "InfantryOnline/Zone-Assets";
    public const string SourceCommit = "401633b9b6829d9e5ae56b76a2563b1b95bbe4b9";
    public const string SourcePath = "Incompatible Zone Archives/SilentClientCrash/rogue/mods.txt";
    public const long Length = 2942;
    public const string GitBlobSha1 = "95680c2f4eabc01dac6189b69fdda97ebf46fa7c";
    public const string Sha256 = "669f7b3d53ec6fe6979c2e6f16fff5025b02f64e3cea355926855c4141f2d1fd";

    private OriginalModeratorsHelp(string sourceFile, string[] lines)
    {
        SourceFile = sourceFile;
        Lines = lines;
    }

    /// <summary>The source file the text was parsed from (the pinned path for <see cref="Load"/>, the caller's name for <see cref="Parse"/>).</summary>
    public string SourceFile { get; }

    /// <summary>Raw lines in file order, exactly as in the file; a final <c>\n</c> terminator does not add a line.</summary>
    public IReadOnlyList<string> Lines { get; }

    /// <summary>Git blob id of <paramref name="bytes"/>: lowercase hex of sha1("blob &lt;length&gt;\0" + bytes).</summary>
    public static string GitBlobSha1Hex(ReadOnlySpan<byte> bytes) => OriginalKeyListing.GitBlobSha1Hex(bytes);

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
    public static OriginalModeratorsHelp Load(string path)
    {
        if (!File.Exists(path))
            throw new AssetIntegrityException(SourcePath, AssetIntegrityFailure.Missing, "file present", "missing: " + path);
        var bytes = File.ReadAllBytes(path);
        Verify(bytes);
        return Parse(Encoding.Latin1.GetString(bytes), SourcePath);
    }

    /// <summary>
    /// Parses mods.txt text with no provenance check (synthetic tests). Splits on <c>\n</c>, strips one trailing
    /// <c>\r</c> from each segment, and drops the single empty segment produced by a final <c>\n</c> terminator only;
    /// every other segment, including blank lines, is kept verbatim.
    /// </summary>
    public static OriginalModeratorsHelp Parse(string text, string sourceFile)
    {
        ArgumentNullException.ThrowIfNull(text);
        ArgumentNullException.ThrowIfNull(sourceFile);
        var segments = text.Split('\n');
        var count = segments.Length;
        if (text.EndsWith('\n') && count > 0 && segments[^1].Length == 0) count--;
        var lines = new string[count];
        for (var i = 0; i < count; i++)
        {
            var segment = segments[i];
            lines[i] = segment.EndsWith('\r') ? segment[..^1] : segment;
        }
        return new OriginalModeratorsHelp(sourceFile, lines);
    }
}

/// <summary>Formatting for the archived moderators help: the raw lines joined in file order.</summary>
public static class ModeratorsHelp
{
    /// <summary>Returns <see cref="OriginalModeratorsHelp.Lines"/> joined with <c>\n</c>.</summary>
    public static string Format(OriginalModeratorsHelp document)
    {
        ArgumentNullException.ThrowIfNull(document);
        return string.Join("\n", document.Lines);
    }
}
