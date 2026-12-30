using System.Diagnostics;
using System.Text;

namespace RogueTrader.UnitTests;

// Kept from blind test 1/4 of PR 197.
public sealed class Blind197FetchRogueInfCmdLstTests
{
    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "scripts", "original-assets", "fetch_rogue_infcmdlst.py")))
            dir = dir.Parent;
        Assert.NotNull(dir);
        return dir!.FullName;
    }

    private static string ScriptPath() => Path.Combine(RepoRoot(), "scripts", "original-assets", "fetch_rogue_infcmdlst.py");

    private static (int Exit, string Output) RunPython(IReadOnlyList<string> args)
    {
        var psi = new ProcessStartInfo("python")
        {
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
        };
        foreach (var a in args) psi.ArgumentList.Add(a);
        using var p = Process.Start(psi)!;
        var output = p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd();
        p.WaitForExit();
        return (p.ExitCode, output);
    }

    private const string VerifyDriver = @"import hashlib, importlib.util, sys
script = sys.argv[1]
spec = importlib.util.spec_from_file_location(""fetch_rogue_infcmdlst"", script)
mod = importlib.util.module_from_spec(spec)
spec.loader.exec_module(mod)
print(""SHORT:"" + ""|"".join(mod.verify(bytes(11314))))
print(""ZERO: "" + ""|"".join(mod.verify(bytes(11315))))
pinned = sys.argv[2] if len(sys.argv) > 2 else """"
if pinned:
    with open(pinned, ""rb"") as f:
        print(""PINNED: "" + ""|"".join(mod.verify(f.read())))
else:
    print(""PINNED:SKIPPED-NO-ENV"")
";

    private const string MainDriver = @"import hashlib, importlib.util, sys, urllib.request
script, datafile, out, mode = sys.argv[1], sys.argv[2], sys.argv[3], sys.argv[4]
with open(datafile, ""rb"") as f:
    good = f.read()
spec = importlib.util.spec_from_file_location(""fetch_rogue_infcmdlst"", script)
mod = importlib.util.module_from_spec(spec)
spec.loader.exec_module(mod)
mod.LENGTH = len(good)
mod.BLOB_SHA1 = hashlib.sha1(b""blob %d\0"" % len(good) + good).hexdigest()
mod.SHA256 = hashlib.sha256(good).hexdigest()
payload = good if mode == ""good"" else b""0123456789""
class Resp:
    def __init__(self, data):
        self.data = data
    def __enter__(self):
        return self
    def __exit__(self, *args):
        return False
    def read(self):
        return self.data
urllib.request.urlopen = lambda url, timeout=None: Resp(payload)
rc = mod.main([""fetch_rogue_infcmdlst.py"", out])
print(""RC="" + str(rc))
sys.exit(rc)
";

    [Fact]
    public void VerifyRejectsLengthBlobAndSha256Mismatches()
    {
        var pinned = Environment.GetEnvironmentVariable("RT_ROGUE_INFCMDLST_TXT");
        if (!string.IsNullOrEmpty(pinned) && !File.Exists(pinned)) pinned = null;
        var driver = Path.Combine(Path.GetTempPath(), "rt-f369-verify-" + Guid.NewGuid().ToString("N") + ".py");
        try
        {
            File.WriteAllText(driver, VerifyDriver);
            var args = new List<string> { driver, ScriptPath() };
            if (pinned != null) args.Add(pinned);
            var (exit, output) = RunPython(args);
            Assert.Equal(0, exit);
            var shortLine = output.Split('\n').Single(l => l.StartsWith("SHORT:"));
            Assert.Contains("length", shortLine);
            var zeroLine = output.Split('\n').Single(l => l.StartsWith("ZERO:"));
            Assert.Contains("git blob", zeroLine);
            Assert.DoesNotContain("length", zeroLine);
            if (pinned != null)
            {
                var pinnedLine = output.Split('\n').Single(l => l.StartsWith("PINNED:"));
                Assert.Equal("PINNED: ", pinnedLine.TrimEnd('\r'));
            }
        }
        finally { if (File.Exists(driver)) File.Delete(driver); }
    }

    [Fact]
    public void RefusesInsideRepoAndOverwrite()
    {
        var (insideExit, insideOut) = RunPython(new[] { ScriptPath(), RepoRoot() });
        Assert.Equal(2, insideExit);
        Assert.Contains("inside", insideOut, StringComparison.OrdinalIgnoreCase);

        var folder = Path.Combine(Path.GetTempPath(), "rt-f369-overwrite-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(folder);
        try
        {
            var target = Path.Combine(folder, "infcmdlst.txt");
            File.WriteAllText(target, "sentinel");
            var (exit, output) = RunPython(new[] { ScriptPath(), folder });
            Assert.Equal(2, exit);
            Assert.Contains("overwrite", output, StringComparison.OrdinalIgnoreCase);
            Assert.Equal("sentinel", File.ReadAllText(target));
        }
        finally { Directory.Delete(folder, true); }
    }

    [Fact]
    public void WritesOnlyAfterAllHashesMatch()
    {
        var root = Path.Combine(Path.GetTempPath(), "rt-f369-write-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        try
        {
            var driver = Path.Combine(root, "driver.py");
            var dataFile = Path.Combine(root, "good.bin");
            File.WriteAllText(driver, MainDriver);
            File.WriteAllBytes(dataFile, Encoding.ASCII.GetBytes("stub-pinned-infcmdlst-data"));

            var goodFolder = Path.Combine(root, "good");
            var (goodExit, goodOut) = RunPython(new[] { driver, ScriptPath(), dataFile, goodFolder, "good" });
            Assert.Equal(0, goodExit);
            Assert.Contains("export RT_ROGUE_INFCMDLST_TXT=", goodOut);
            var written = Path.Combine(goodFolder, "infcmdlst.txt");
            Assert.True(File.Exists(written));
            Assert.Equal("stub-pinned-infcmdlst-data", File.ReadAllText(written));

            var badFolder = Path.Combine(root, "bad");
            var (badExit, badOut) = RunPython(new[] { driver, ScriptPath(), dataFile, badFolder, "bad" });
            Assert.NotEqual(0, badExit);
            Assert.Contains("VERIFICATION FAILED", badOut);
            Assert.False(File.Exists(Path.Combine(badFolder, "infcmdlst.txt")));
        }
        finally { Directory.Delete(root, true); }
    }
}
