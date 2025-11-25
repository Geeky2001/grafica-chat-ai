using System.Diagnostics;
using System.Text;
using System.Linq; // OrderBy

namespace GraficaChat.Services;

public sealed class PythonRunnerOptions
{
    public string Exe { get; set; } = "python"; // oppure "py"
    public string Args { get; set; } = "";      // es. "-3.13" se usi "py"
}

public sealed class PyRunResult
{
    public string Stdout { get; set; } = "";
    public string Stderr { get; set; } = "";
    public List<string> ImageUrls { get; set; } = new();
}

public sealed class PythonRunner
{
    private readonly PythonRunnerOptions _opt;

    public PythonRunner(IConfiguration cfg, IWebHostEnvironment _)
    {
        _opt = cfg.GetSection("Python").Get<PythonRunnerOptions>() ?? new();
    }

    public async Task<PyRunResult> RunAsync(string code, int timeoutMs = 15000)
    {
        // Dir di lavoro temporanea
        var workDir = Path.Combine(Path.GetTempPath(), "pyrun_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(workDir);
        var scriptPath = Path.Combine(workDir, "script.py");

        // === PRE: backend non-GUI + tema Aurum (dark + purple) + blocco override colori ===
        var pre = """
import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
from matplotlib import cycler

# ---- Aurum theme ----
plt.rcParams.update({
    "figure.facecolor": "#0b0b0b",
    "axes.facecolor":   "#0f0f0f",
    "savefig.facecolor":"#0b0b0b",
    "axes.edgecolor":   "#E5E7EB22",
    "axes.labelcolor":  "#E5E7EB",
    "text.color":       "#E5E7EB",
    "xtick.color":      "#D1D5DB",
    "ytick.color":      "#D1D5DB",
    "grid.color":       "#FFFFFF22",
    "grid.linestyle":   "-",
    "grid.linewidth":   0.6,
    "axes.grid":        True,
    "figure.figsize":   (8, 5),
    "figure.dpi":       150,
    "font.size":        11,
    "lines.linewidth":  2.4,
    "lines.markersize": 6.8,
})
# 1 sola tinta: viola dell'app
plt.rcParams["axes.prop_cycle"] = cycler(color=["#8b5cf6"])

# --- harden: impedisci override del colore nei tracciati comuni ---
def _aurum_no_color_kw(func):
    def _wrap(*args, **kwargs):
        kwargs.pop("color", None)
        kwargs.pop("c", None)
        return func(*args, **kwargs)
    return _wrap

plt.plot    = _aurum_no_color_kw(plt.plot)
plt.scatter = _aurum_no_color_kw(plt.scatter)
plt.bar     = _aurum_no_color_kw(plt.bar)
""";


        // === EPI: salva tutte le figure aperte in PNG dentro OUT_DIR ===
        var epi = """
        import os
        _OUT = os.environ.get("OUT_DIR", ".")
        try:
            nums = plt.get_fignums()
        except Exception:
            nums = []
        for i, n in enumerate(nums, start=1):
            fig = plt.figure(n)
            try:
                fig.tight_layout()
            except Exception:
                pass
            fig.savefig(os.path.join(_OUT, f"fig_{i}.png"), dpi=150, bbox_inches="tight")
        """;

        await File.WriteAllTextAsync(scriptPath, pre + "\n" + code + "\n" + epi, Encoding.UTF8);

        var psi = new ProcessStartInfo
        {
            FileName = _opt.Exe,
            Arguments = string.IsNullOrWhiteSpace(_opt.Args) ? $"\"{scriptPath}\"" : $"{_opt.Args} \"{scriptPath}\"",
            WorkingDirectory = workDir,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        psi.Environment["OUT_DIR"] = workDir;

        var p = new Process { StartInfo = psi, EnableRaisingEvents = true };
        var stdout = new StringBuilder();
        var stderr = new StringBuilder();
        p.OutputDataReceived += (_, e) => { if (e.Data is not null) stdout.AppendLine(e.Data); };
        p.ErrorDataReceived += (_, e) => { if (e.Data is not null) stderr.AppendLine(e.Data); };

        p.Start();
        p.BeginOutputReadLine();
        p.BeginErrorReadLine();
        var exited = await Task.Run(() => p.WaitForExit(timeoutMs));
        if (!exited)
        {
            try { p.Kill(true); } catch { }
            stderr.AppendLine($"Timed out after {timeoutMs} ms.");
        }

        // === Sposta le PNG in %LOCALAPPDATA%/GraficaChat/pyplots/<id>/ e costruisci URL pubbliche ===
        var id = Guid.NewGuid().ToString("N");
        var baseDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "GraficaChat", "pyplots", id);
        Directory.CreateDirectory(baseDir);

        var res = new PyRunResult { Stdout = stdout.ToString().Trim(), Stderr = stderr.ToString().Trim() };

        foreach (var png in Directory.EnumerateFiles(workDir, "fig_*.png").OrderBy(f => f))
        {
            var dest = Path.Combine(baseDir, Path.GetFileName(png));
            File.Copy(png, dest, overwrite: true);
            res.ImageUrls.Add($"/pyplots/{id}/{Path.GetFileName(png)}");
        }

        // cleanup best-effort
        _ = Task.Run(() =>
        {
            try { Directory.Delete(workDir, true); } catch { }
        });

        return res;
    }
}
