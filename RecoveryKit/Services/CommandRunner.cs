using System.Diagnostics;
using RecoveryKit.Models;
using RecoveryKit.Views;

namespace RecoveryKit.Services;

/// <summary>
/// Executes recovery commands either via the embedded terminal (user sees real console)
/// or via hidden process with captured output (for logging/chain use).
/// </summary>
public class CommandRunner : IDisposable
{
    private Process? _currentProcess;
    private CancellationTokenSource? _cts;
    private bool _disposed;
    private EmbeddedTerminal? _terminal;

    public event Action<string>? OutputReceived;
    public event Action<string>? ErrorReceived;
    public event Action<int>? CommandCompleted;
    public event Action? CommandCancelled;

    public bool IsRunning { get; private set; }

    /// <summary>
    /// Attach an embedded terminal. When set, commands run visibly inside the terminal.
    /// </summary>
    public void AttachTerminal(EmbeddedTerminal terminal)
    {
        _terminal = terminal;
    }

    /// <summary>
    /// Runs a command inside the embedded terminal so the user sees the real console.
    /// For CMD commands, sends the command directly.
    /// For PowerShell commands, wraps them in a powershell invocation.
    /// </summary>
    public async Task<int> RunAsync(RecoveryCommand command, CancellationToken cancellationToken = default)
    {
        if (_terminal != null && _terminal.IsReady)
        {
            return await RunInTerminalAsync(command, cancellationToken);
        }
        else
        {
            return await RunHiddenAsync(command, cancellationToken);
        }
    }

    /// <summary>
    /// Runs the command inside the embedded terminal. The user sees everything live.
    /// We use a sentinel file to detect when the command finishes and capture the exit code.
    /// </summary>
    private async Task<int> RunInTerminalAsync(RecoveryCommand command, CancellationToken cancellationToken)
    {
        IsRunning = true;
        _cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        // Create a temp file to signal completion. The command writes its exit code to this file.
        var sentinelPath = Path.Combine(Path.GetTempPath(), $"rk_sentinel_{Guid.NewGuid():N}.tmp");

        try
        {
            OutputReceived?.Invoke($">>> Executing: {command.Name}");

            // Write a header into the terminal
            _terminal!.WriteHeader($"Running: {command.Name}");

            // Inform the user about risk level
            _terminal.SendRawLine($"echo  Risk: {command.Risk} ^| Est. Time: {FormatTime(command.EstimatedSeconds)}");
            if (command.RequiresRestart)
                _terminal.SendRawLine("echo  WARNING: This command may require a restart.");
            _terminal.SendRawLine("echo.");

            // Build the actual command to run
            string cmdLine;
            if (command.Type == CommandType.PowerShell)
            {
                // Run PowerShell script, then write exit code to sentinel
                var escapedScript = command.Command.Replace("\"", "\\\"");
                cmdLine = $"powershell.exe -NoProfile -ExecutionPolicy Bypass -Command \"{escapedScript}; exit $LASTEXITCODE\"";
            }
            else
            {
                if (command.Command.Equals("cmd.exe", StringComparison.OrdinalIgnoreCase))
                {
                    // Command is already a cmd /c wrapper
                    cmdLine = $"{command.Command} {command.Arguments}";
                }
                else
                {
                    cmdLine = $"{command.Command} {command.Arguments}".Trim();
                }
            }

            // Send: run the command, then write exit code to sentinel file
            // The sentinel lets us know when the command is done
            _terminal.SendRawLine("@echo on");
            _terminal.SendRawLine(cmdLine);
            _terminal.SendRawLine("@echo off");
            _terminal.SendRawLine($"echo %ERRORLEVEL% > \"{sentinelPath}\"");

            // Poll for the sentinel file
            int exitCode = await WaitForSentinelAsync(sentinelPath, _cts.Token);

            _terminal.SendRawLine("echo.");
            _terminal.SendRawLine($"echo  [Completed with exit code: {exitCode}]");
            _terminal.SendRawLine("echo.");

            OutputReceived?.Invoke($">>> Completed with exit code: {exitCode}");
            CommandCompleted?.Invoke(exitCode);
            return exitCode;
        }
        catch (OperationCanceledException)
        {
            _terminal!.SendCancel();
            _terminal.SendRawLine("echo  [CANCELLED]");
            OutputReceived?.Invoke(">>> Cancelled.");
            CommandCancelled?.Invoke();
            return -1;
        }
        catch (Exception ex)
        {
            ErrorReceived?.Invoke($">>> Error: {ex.Message}");
            _terminal?.SendRawLine($"echo  [ERROR: {ex.Message}]");
            return -1;
        }
        finally
        {
            IsRunning = false;
            try { if (File.Exists(sentinelPath)) File.Delete(sentinelPath); } catch { }
        }
    }

    /// <summary>
    /// Waits for the sentinel file to appear and reads the exit code from it.
    /// </summary>
    private static async Task<int> WaitForSentinelAsync(string path, CancellationToken ct)
    {
        // Give it up to 4 hours (for long-running commands like full CHKDSK/Defender scan)
        var timeout = TimeSpan.FromHours(4);
        var sw = Stopwatch.StartNew();

        while (sw.Elapsed < timeout)
        {
            ct.ThrowIfCancellationRequested();

            if (File.Exists(path))
            {
                // Small delay to let the file flush
                await Task.Delay(200, ct);
                try
                {
                    var content = (await File.ReadAllTextAsync(path, ct)).Trim();
                    if (int.TryParse(content, out int code))
                        return code;
                    return 0; // File exists but couldn't parse — treat as success
                }
                catch
                {
                    return 0;
                }
            }

            await Task.Delay(500, ct);
        }

        return -1; // Timeout
    }

    /// <summary>
    /// Fallback: runs the command as a hidden process with captured output.
    /// Used when no terminal is attached (shouldn't happen in normal use).
    /// </summary>
    private async Task<int> RunHiddenAsync(RecoveryCommand command, CancellationToken cancellationToken)
    {
        IsRunning = true;
        _cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

        ProcessStartInfo psi;

        if (command.Type == CommandType.PowerShell)
        {
            var escaped = command.Command.Replace("\"", "\\\"");
            psi = new ProcessStartInfo
            {
                FileName = "powershell.exe",
                Arguments = $"-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command \"{escaped}\"",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                WorkingDirectory = Environment.GetFolderPath(Environment.SpecialFolder.System)
            };
        }
        else
        {
            psi = new ProcessStartInfo
            {
                FileName = command.Command,
                Arguments = command.Arguments ?? string.Empty,
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
                WorkingDirectory = Environment.GetFolderPath(Environment.SpecialFolder.System)
            };
        }

        _currentProcess = new Process { StartInfo = psi, EnableRaisingEvents = true };
        var tcs = new TaskCompletionSource<int>();

        _currentProcess.OutputDataReceived += (_, e) =>
        {
            if (e.Data != null) OutputReceived?.Invoke(e.Data);
        };
        _currentProcess.ErrorDataReceived += (_, e) =>
        {
            if (e.Data != null) ErrorReceived?.Invoke(e.Data);
        };
        _currentProcess.Exited += (_, _) =>
        {
            try { tcs.TrySetResult(_currentProcess.ExitCode); } catch { tcs.TrySetResult(-1); }
        };

        try
        {
            OutputReceived?.Invoke($">>> Executing: {command.DisplayCommand}");

            _currentProcess.Start();
            _currentProcess.BeginOutputReadLine();
            _currentProcess.BeginErrorReadLine();

            _cts.Token.Register(() =>
            {
                try
                {
                    if (_currentProcess != null && !_currentProcess.HasExited)
                    {
                        _currentProcess.Kill(entireProcessTree: true);
                        CommandCancelled?.Invoke();
                        tcs.TrySetCanceled();
                    }
                }
                catch { }
            });

            var exitCode = await tcs.Task;

            OutputReceived?.Invoke($">>> Completed with exit code: {exitCode}");
            CommandCompleted?.Invoke(exitCode);
            return exitCode;
        }
        catch (OperationCanceledException)
        {
            OutputReceived?.Invoke(">>> Cancelled.");
            CommandCancelled?.Invoke();
            return -1;
        }
        catch (Exception ex)
        {
            ErrorReceived?.Invoke($">>> Error: {ex.Message}");
            return -1;
        }
        finally
        {
            IsRunning = false;
        }
    }

    public void Cancel()
    {
        if (_terminal != null && _terminal.IsReady)
        {
            _terminal.SendCancel();
        }
        _cts?.Cancel();
    }

    private static string FormatTime(int seconds)
    {
        if (seconds < 60) return $"~{seconds}s";
        if (seconds < 3600) return $"~{seconds / 60}m";
        return $"~{seconds / 3600}h {(seconds % 3600) / 60}m";
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        _cts?.Cancel();
        _cts?.Dispose();
        if (_currentProcess != null)
        {
            try { if (!_currentProcess.HasExited) _currentProcess.Kill(entireProcessTree: true); } catch { }
            _currentProcess.Dispose();
        }
    }
}
