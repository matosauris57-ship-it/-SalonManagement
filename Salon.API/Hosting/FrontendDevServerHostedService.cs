using System.Diagnostics;
using System.Net.Sockets;

namespace Salon.API.Hosting;

/// <summary>
/// Development-only: starts Vite with node.exe (not npm.cmd) so Visual Studio F5
/// actually brings up the SPA, then opens the login page when port 5173 is listening.
/// </summary>
public sealed class FrontendDevServerHostedService : IHostedService, IDisposable
{
    private readonly IConfiguration _configuration;
    private readonly IHostEnvironment _environment;
    private readonly ILogger<FrontendDevServerHostedService> _logger;
    private Process? _vite;
    private CancellationTokenSource? _cts;

    public FrontendDevServerHostedService(
        IConfiguration configuration,
        IHostEnvironment environment,
        ILogger<FrontendDevServerHostedService> logger)
    {
        _configuration = configuration;
        _environment = environment;
        _logger = logger;
    }

    public Task StartAsync(CancellationToken cancellationToken)
    {
        if (!_environment.IsDevelopment())
            return Task.CompletedTask;

        if (!_configuration.GetValue("Spa:LaunchDevServer", true))
            return Task.CompletedTask;

        _cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        _ = Task.Run(() => RunAsync(_cts.Token), CancellationToken.None);
        return Task.CompletedTask;
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        _cts?.Cancel();
        StopVite();
        return Task.CompletedTask;
    }

    public void Dispose()
    {
        _cts?.Cancel();
        StopVite();
        _cts?.Dispose();
    }

    private async Task RunAsync(CancellationToken cancellationToken)
    {
        var url = (_configuration["Spa:DevServerUrl"] ?? "http://localhost:5173").TrimEnd('/');
        var loginUrl = url + "/login";

        try
        {
            if (!await IsReachableAsync(url, cancellationToken))
            {
                var spaRoot = FindSpaRoot();
                if (spaRoot is null)
                {
                    _logger.LogWarning("Could not find salon-frontend/package.json. SPA was not started.");
                    return;
                }

                var node = FindNodeExecutable();
                if (node is null)
                {
                    _logger.LogError(
                        "Node.js was not found. Install Node.js LTS and restart Visual Studio, then press F5.");
                    return;
                }

                EnsureNpmPackages(spaRoot, node);

                var viteJs = Path.Combine(spaRoot, "node_modules", "vite", "bin", "vite.js");
                if (!File.Exists(viteJs))
                {
                    _logger.LogError("Vite is not installed at {Path}. Run npm install in salon-frontend.", viteJs);
                    return;
                }

                StartVite(node, spaRoot, viteJs);

                var ready = await WaitUntilReachableAsync(url, TimeSpan.FromSeconds(90), cancellationToken);
                if (!ready)
                {
                    _logger.LogWarning("Vite did not become ready at {Url}. Check the Output window for Vite: lines.", url);
                    return;
                }
            }

            _logger.LogInformation("Frontend ready at {Url}", loginUrl);

            if (_configuration.GetValue("Spa:OpenBrowser", true))
                OpenBrowser(loginUrl);
        }
        catch (OperationCanceledException)
        {
            // shutdown
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to start the frontend dev server.");
        }
    }

    private void StartVite(string nodePath, string spaRoot, string viteJs)
    {
        var psi = new ProcessStartInfo
        {
            FileName = nodePath,
            Arguments = $"\"{viteJs}\" --host localhost --port 5173 --strictPort",
            WorkingDirectory = spaRoot,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };

        var nodeDir = Path.GetDirectoryName(nodePath);
        if (!string.IsNullOrEmpty(nodeDir))
        {
            var path = Environment.GetEnvironmentVariable("PATH") ?? "";
            psi.Environment["PATH"] = nodeDir + Path.PathSeparator + path;
        }

        var process = new Process { StartInfo = psi, EnableRaisingEvents = true };
        process.OutputDataReceived += (_, e) =>
        {
            if (!string.IsNullOrWhiteSpace(e.Data))
                _logger.LogInformation("Vite: {Line}", e.Data);
        };
        process.ErrorDataReceived += (_, e) =>
        {
            if (!string.IsNullOrWhiteSpace(e.Data))
                _logger.LogInformation("Vite: {Line}", e.Data);
        };

        if (!process.Start())
            throw new InvalidOperationException("Could not start the Vite process.");

        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        _vite = process;
        _logger.LogInformation("Started Vite with {Node} (pid {Pid}) in {Dir}", nodePath, process.Id, spaRoot);
    }

    private void EnsureNpmPackages(string spaRoot, string nodePath)
    {
        if (Directory.Exists(Path.Combine(spaRoot, "node_modules", "vite")))
            return;

        var npm = Path.Combine(Path.GetDirectoryName(nodePath) ?? "", "npm.cmd");
        if (!File.Exists(npm))
            npm = "npm.cmd";

        _logger.LogInformation("Installing frontend packages (npm install)…");

        var psi = new ProcessStartInfo
        {
            FileName = OperatingSystem.IsWindows() ? "cmd.exe" : npm,
            Arguments = OperatingSystem.IsWindows() ? $"/c \"{npm}\" install" : "install",
            WorkingDirectory = spaRoot,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };

        using var install = Process.Start(psi)
            ?? throw new InvalidOperationException("Could not start npm install.");
        install.WaitForExit(TimeSpan.FromMinutes(3));
        if (install.ExitCode != 0)
            throw new InvalidOperationException($"npm install failed with exit code {install.ExitCode}.");
    }

    private static string? FindNodeExecutable()
    {
        foreach (var candidate in EnumerateNodeCandidates())
        {
            if (File.Exists(candidate))
                return candidate;
        }

        return null;
    }

    private static IEnumerable<string> EnumerateNodeCandidates()
    {
        foreach (var name in new[] { "node.exe", "node" })
        {
            var fromPath = FindOnPath(name);
            if (fromPath is not null)
                yield return fromPath;
        }

        yield return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
            "nodejs",
            "node.exe");
        yield return Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),
            "nodejs",
            "node.exe");
    }

    private static string? FindOnPath(string fileName)
    {
        var path = Environment.GetEnvironmentVariable("PATH") ?? "";
        foreach (var dir in path.Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries))
        {
            try
            {
                var candidate = Path.Combine(dir.Trim(), fileName);
                if (File.Exists(candidate))
                    return candidate;
            }
            catch
            {
                // ignore invalid PATH entries
            }
        }

        return null;
    }

    private static string? FindSpaRoot()
    {
        var starts = new[]
        {
            Directory.GetCurrentDirectory(),
            AppContext.BaseDirectory,
            Path.Combine(AppContext.BaseDirectory, "..", "..", ".."),
            Path.Combine(AppContext.BaseDirectory, "..", "..", "..", ".."),
        };

        foreach (var start in starts)
        {
            DirectoryInfo? dir;
            try
            {
                dir = new DirectoryInfo(Path.GetFullPath(start));
            }
            catch
            {
                continue;
            }

            for (var i = 0; i < 8 && dir is not null; i++, dir = dir.Parent)
            {
                var spa = Path.Combine(dir.FullName, "salon-frontend");
                if (File.Exists(Path.Combine(spa, "package.json")))
                    return spa;
            }
        }

        return null;
    }

    private static async Task<bool> WaitUntilReachableAsync(string url, TimeSpan timeout, CancellationToken ct)
    {
        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline && !ct.IsCancellationRequested)
        {
            if (await IsReachableAsync(url, ct))
                return true;
            await Task.Delay(400, ct);
        }

        return false;
    }

    private static async Task<bool> IsReachableAsync(string url, CancellationToken ct)
    {
        try
        {
            var uri = new Uri(url);
            var hosts = new[] { uri.Host, "127.0.0.1" }.Distinct(StringComparer.OrdinalIgnoreCase);
            foreach (var host in hosts)
            {
                try
                {
                    using var client = new TcpClient();
                    using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                    timeoutCts.CancelAfter(500);
                    await client.ConnectAsync(host, uri.Port, timeoutCts.Token);
                    if (client.Connected)
                        return true;
                }
                catch
                {
                    // try next host
                }
            }

            return false;
        }
        catch
        {
            return false;
        }
    }

    private static void OpenBrowser(string url)
    {
        try
        {
            Process.Start(new ProcessStartInfo { FileName = url, UseShellExecute = true });
        }
        catch
        {
            // ignored
        }
    }

    private void StopVite()
    {
        try
        {
            if (_vite is { HasExited: false })
                _vite.Kill(entireProcessTree: true);
        }
        catch
        {
            // ignored
        }
        finally
        {
            _vite?.Dispose();
            _vite = null;
        }
    }
}
