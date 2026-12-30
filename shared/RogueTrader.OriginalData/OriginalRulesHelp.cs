using System.Security.Cryptography;
using System.Text;

namespace RogueTrader.OriginalData;

/// <summary>
/// Raw-preserving reader for the archived Rogue <c>rules.txt</c> (the "Rules" help, RT-F371; CFG row 186
/// <c>Link3="Rules","rules.txt"</c>). The file is NOT committed (licence unknown); it is read from a
/// caller-supplied path and verified against its pinned provenance (SOURCE_MANIFEST.json:
/// InfantryOnline/Zone-Assets commit 401633b9, git blob 0c4c237b, 13509 bytes, plus the SHA-256 recorded
/// here) before parsing. Lines are kept verbatim in file order: blank lines and <c>~</c> colour codes are
/// preserved exactly, with no section parsing, colour stripping or enforcement behaviour. The archived
/// document is internally dated November 3, 2009; that is the document's own date, not a service policy,
/// and nothing here restates or implements any of its rules.
/// </summary>
public sealed class OriginalRulesHelp
{
    public const string SourceRepository = "InfantryOnline/Zone-Assets";
    public const string SourceCommit = "401633b9b6829d9e5ae56b76a2563b1b95bbe4b9";
    public const string SourcePath = "Incompatible Zone Archives/SilentClientCrash/rogue/rules.txt";
    public const long Length = 13509;
    public const string GitBlobSha1 = "0c4c237be4b8ebc4cd4747194d5567792c11ff13";
    public const string Sha256 = "44fb5d385727ddf5ebc97d3780afab32ef45dbd0f6ad4d762c8cc1493a931ea4";

    private OriginalRulesHelp(IReadOnlyList<string> lines, string sourceFile)
    {
        Lines = lines;
        SourceFile = sourceFile;
    }

    /// <summary>Every line of the document in file order, verbatim (blank lines and <c>~</c> codes kept).</summary>
    public IReadOnlyList<string> Lines { get; }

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

    /// <summary>Throws <see cref="AssetIntegrityException"/> unless the bytes match the pinned length, git blob SHA-1 and SHA-256 (checked in that order).</summary>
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
    public static OriginalRulesHelp Load(string path)
    {
        if (!File.Exists(path))
            throw new AssetIntegrityException(SourcePath, AssetIntegrityFailure.Missing, "file present", "missing: " + path);
        var bytes = File.ReadAllBytes(path);
        Verify(bytes);
        return Parse(Encoding.Latin1.GetString(bytes), SourcePath);
    }

    /// <summary>
    /// Parses rules.txt text with no provenance check (synthetic tests). The text is split on <c>\n</c> and a
    /// single trailing <c>\r</c> is stripped from each line; a final line terminator does not start a new
    /// line. Every other line, including blank lines and lines containing <c>~</c> colour codes, is kept
    /// exactly as written.
    /// </summary>
    public static OriginalRulesHelp Parse(string text, string sourceFile)
    {
        ArgumentNullException.ThrowIfNull(text);
        var split = text.Split('\n');
        var count = split.Length;
        if (count > 0 && split[^1].Length == 0) count--;
        var lines = new List<string>(count);
        for (var i = 0; i < count; i++)
        {
            var line = split[i];
            if (line.EndsWith('\r'))
                line = line[..^1];
            lines.Add(line);
        }
        return new OriginalRulesHelp(lines, sourceFile);
    }
}

/// <summary>Pure display formatter for the rules help: the parsed lines verbatim, joined with <c>\n</c>.</summary>
public static class RulesHelp
{
    /// <summary>Formats <paramref name="help"/> as its lines joined with <c>\n</c> and no trailing newline.</summary>
    public static string Format(OriginalRulesHelp help)
    {
        ArgumentNullException.ThrowIfNull(help);
        return string.Join("\n", help.Lines);
    }
}
