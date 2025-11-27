using System.Diagnostics;
using System.Text;
using System.Linq; // OrderBy
using System.Runtime.InteropServices;

namespace GraficaChat.Services;

public sealed class PythonRunnerOptions
{
    /// <summary>
    /// Python executable name or full path. Common values:
    /// - Windows: "python", "py", "python3", or full path like "C:\Python312\python.exe"
    /// - Linux/Mac: "python3", "python", or full path like "/usr/bin/python3"
    /// </summary>
    public string Exe { get; set; } = "";

    /// <summary>
    /// Additional arguments for Python launcher. Example: "-3.12" for Windows py launcher
    /// </summary>
    public string Args { get; set; } = "";

    /// <summary>
    /// Enable automatic Python detection. If true, will try common Python paths.
    /// </summary>
    public bool AutoDetect { get; set; } = true;
}

public sealed class PyRunResult
{
    public string Stdout { get; set; } = "";
    public string Stderr { get; set; } = "";
    public List<string> ImageUrls { get; set; } = new();
    public bool Success { get; set; } = true;
    public string? ErrorMessage { get; set; }
}

public sealed class PythonRunner
{
    private readonly PythonRunnerOptions _opt;
    private readonly ILogger<PythonRunner> _logger;
    private string? _detectedPythonPath = null;
    private bool _hasAttemptedDetection = false;

    public PythonRunner(IConfiguration cfg, IWebHostEnvironment _, ILogger<PythonRunner> logger)
    {
        _opt = cfg.GetSection("Python").Get<PythonRunnerOptions>() ?? new();
        _logger = logger;
    }

    /// <summary>
    /// Attempts to find Python executable on the system
    /// </summary>
    private string? DetectPython()
    {
        if (_hasAttemptedDetection)
            return _detectedPythonPath;

        _hasAttemptedDetection = true;

        // If user configured a specific path, use it
        if (!string.IsNullOrWhiteSpace(_opt.Exe))
        {
            if (IsPythonExecutable(_opt.Exe))
            {
                _detectedPythonPath = _opt.Exe;
                _logger.LogInformation($"Using configured Python: {_opt.Exe}");
                return _detectedPythonPath;
            }
        }

        if (!_opt.AutoDetect)
        {
            _logger.LogWarning("Python auto-detection is disabled and no valid Exe configured");
            return null;
        }

        // Try common Python executables
        var candidates = RuntimeInformation.IsOSPlatform(OSPlatform.Windows)
            ? new[] { "py", "python", "python3", "python.exe", @"C:\Python312\python.exe", @"C:\Python311\python.exe", @"C:\Python310\python.exe" }
            : new[] { "python3", "python", "/usr/bin/python3", "/usr/local/bin/python3" };

        foreach (var candidate in candidates)
        {
            if (IsPythonExecutable(candidate))
            {
                _detectedPythonPath = candidate;
                _logger.LogInformation($"Auto-detected Python: {candidate}");
                return _detectedPythonPath;
            }
        }

        _logger.LogError("Could not detect Python installation. Please configure Python.Exe in appsettings.json");
        return null;
    }

    private bool IsPythonExecutable(string exe)
    {
        try
        {
            var psi = new ProcessStartInfo
            {
                FileName = exe,
                Arguments = "--version",
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true
            };

            using var process = Process.Start(psi);
            if (process == null) return false;

            process.WaitForExit(2000);
            return process.ExitCode == 0;
        }
        catch
        {
            return false;
        }
    }

    public async Task<PyRunResult> RunAsync(string code, int timeoutMs = 15000)
    {
        // Detect Python executable
        var pythonExe = DetectPython();
        if (pythonExe == null)
        {
            return new PyRunResult
            {
                Success = false,
                ErrorMessage = "Python not found. Please install Python 3.8+ and configure it in appsettings.json",
                Stderr = "Python executable not detected. Install Python from https://www.python.org/ or configure 'Python:Exe' in appsettings.json"
            };
        }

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

        try
        {
            await File.WriteAllTextAsync(scriptPath, pre + "\n" + code + "\n" + epi, Encoding.UTF8);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to write Python script");
            return new PyRunResult
            {
                Success = false,
                ErrorMessage = $"Failed to write script: {ex.Message}",
                Stderr = ex.ToString()
            };
        }

        var psi = new ProcessStartInfo
        {
            FileName = pythonExe,
            Arguments = string.IsNullOrWhiteSpace(_opt.Args) ? $"\"{scriptPath}\"" : $"{_opt.Args} \"{scriptPath}\"",
            WorkingDirectory = workDir,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        };
        psi.Environment["OUT_DIR"] = workDir;

        Process? p = null;
        var stdout = new StringBuilder();
        var stderr = new StringBuilder();

        try
        {
            p = new Process { StartInfo = psi, EnableRaisingEvents = true };
            p.OutputDataReceived += (_, e) => { if (e.Data is not null) stdout.AppendLine(e.Data); };
            p.ErrorDataReceived += (_, e) => { if (e.Data is not null) stderr.AppendLine(e.Data); };

            p.Start();
            p.BeginOutputReadLine();
            p.BeginErrorReadLine();
            var exited = await Task.Run(() => p.WaitForExit(timeoutMs));
            if (!exited)
            {
                try { p.Kill(true); } catch { }
                stderr.AppendLine($"Python script timed out after {timeoutMs} ms.");
                _logger.LogWarning($"Python script execution timeout after {timeoutMs}ms");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to execute Python script");
            return new PyRunResult
            {
                Success = false,
                ErrorMessage = $"Failed to run Python: {ex.Message}",
                Stderr = $"Error executing Python:\n{ex.Message}\n\nMake sure Python 3.8+ is installed with matplotlib."
            };
        }
        finally
        {
            p?.Dispose();
        }

        // === Sposta le PNG in %LOCALAPPDATA%/GraficaChat/pyplots/<id>/ e costruisci URL pubbliche ===
        var id = Guid.NewGuid().ToString("N");
        var baseDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "GraficaChat", "pyplots", id);

        try
        {
            Directory.CreateDirectory(baseDir);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to create output directory");
        }

        var stderrText = stderr.ToString().Trim();
        var res = new PyRunResult
        {
            Stdout = stdout.ToString().Trim(),
            Stderr = stderrText,
            Success = string.IsNullOrEmpty(stderrText) || !stderrText.Contains("Error") && !stderrText.Contains("Traceback"),
            ErrorMessage = string.IsNullOrEmpty(stderrText) ? null : "Python execution completed with errors. Check Stderr for details."
        };

        try
        {
            foreach (var png in Directory.EnumerateFiles(workDir, "fig_*.png").OrderBy(f => f))
            {
                var dest = Path.Combine(baseDir, Path.GetFileName(png));
                File.Copy(png, dest, overwrite: true);
                res.ImageUrls.Add($"/pyplots/{id}/{Path.GetFileName(png)}");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to copy chart images");
            res.Stderr += $"\nWarning: Could not save charts: {ex.Message}";
        }

        // cleanup best-effort
        _ = Task.Run(() =>
        {
            try { Directory.Delete(workDir, true); } catch { }
        });

        return res;
    }
}
