using System.Diagnostics;
using System.Runtime.InteropServices;

namespace RecoveryKit.Views;

/// <summary>
/// A Panel that hosts a real cmd.exe console window embedded inside it.
/// The user sees the actual terminal with native rendering.
/// Commands are sent to stdin and output appears naturally in the console.
/// </summary>
public class EmbeddedTerminal : Panel
{
    // Win32 interop for reparenting the console window
    [DllImport("user32.dll", SetLastError = true)]
    private static extern IntPtr SetParent(IntPtr hWndChild, IntPtr hWndNewParent);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool MoveWindow(IntPtr hWnd, int X, int Y, int nWidth, int nHeight, bool bRepaint);

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr hWnd, System.Text.StringBuilder lpClassName, int nMaxCount);

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    private const int GWL_STYLE = -16;
    private const int WS_VISIBLE = 0x10000000;
    private const int WS_CHILD = 0x40000000;
    private const int WS_BORDER = 0x00800000;
    private const int WS_DLGFRAME = 0x00400000;
    private const int WS_CAPTION = WS_BORDER | WS_DLGFRAME;
    private const int WS_THICKFRAME = 0x00040000;
    private const int WS_SYSMENU = 0x00080000;
    private const int WS_MAXIMIZEBOX = 0x00010000;
    private const int WS_MINIMIZEBOX = 0x00020000;
    private const int SW_SHOW = 5;
    private const int SW_MAXIMIZE = 3;

    private Process? _cmdProcess;
    private IntPtr _consoleHwnd = IntPtr.Zero;
    private bool _disposed;
    private StreamWriter? _stdin;

    /// <summary>
    /// Fires when the underlying cmd.exe process exits unexpectedly.
    /// </summary>
    public event Action? TerminalExited;

    /// <summary>
    /// Whether the embedded terminal is running and ready for commands.
    /// </summary>
    public bool IsReady => _cmdProcess != null && !_cmdProcess.HasExited && _consoleHwnd != IntPtr.Zero;

    public EmbeddedTerminal()
    {
        this.BackColor = Color.Black;
        this.Resize += (_, _) => FitConsoleToPanel();
    }

    /// <summary>
    /// Starts a cmd.exe process and embeds its console window into this panel.
    /// </summary>
    public async Task StartAsync()
    {
        if (_cmdProcess != null) return;

        var psi = new ProcessStartInfo
        {
            FileName = "cmd.exe",
            Arguments = "/k \"@echo off & title Recovery Kit Terminal & color 0A & echo. & echo  Windows Recovery Kit - Terminal Ready & echo  ======================================= & echo. & echo  Commands will appear here when you click Run. & echo.\"",
            UseShellExecute = false,
            RedirectStandardInput = true,
            CreateNoWindow = false,
        };

        _cmdProcess = Process.Start(psi);
        if (_cmdProcess == null) return;

        _stdin = _cmdProcess.StandardInput;
        _stdin.AutoFlush = true;

        _cmdProcess.EnableRaisingEvents = true;
        _cmdProcess.Exited += (_, _) =>
        {
            _consoleHwnd = IntPtr.Zero;
            BeginInvoke(() => TerminalExited?.Invoke());
        };

        // Wait for the console window to appear
        _consoleHwnd = await WaitForConsoleWindowAsync(_cmdProcess.Id, timeoutMs: 5000);

        if (_consoleHwnd == IntPtr.Zero)
        {
            // Fallback: try the MainWindowHandle
            _cmdProcess.WaitForInputIdle(3000);
            _consoleHwnd = _cmdProcess.MainWindowHandle;
        }

        if (_consoleHwnd != IntPtr.Zero)
        {
            EmbedWindow(_consoleHwnd);
        }
    }

    /// <summary>
    /// Sends a command string to the embedded cmd.exe terminal.
    /// The user will see the command echoed and its output in real time.
    /// </summary>
    public void SendCommand(string command)
    {
        if (_stdin == null || _cmdProcess == null || _cmdProcess.HasExited) return;

        // Turn echo on so user sees the command, then run it
        _stdin.WriteLine("@echo on");
        _stdin.WriteLine(command);
        _stdin.WriteLine("@echo off");
        _stdin.Flush();
    }

    /// <summary>
    /// Sends a sequence of raw lines to stdin (for multi-line scripts).
    /// </summary>
    public void SendRawLine(string line)
    {
        if (_stdin == null || _cmdProcess == null || _cmdProcess.HasExited) return;
        _stdin.WriteLine(line);
        _stdin.Flush();
    }

    /// <summary>
    /// Sends Ctrl+C to the process to cancel the running command.
    /// </summary>
    public void SendCancel()
    {
        if (_cmdProcess == null || _cmdProcess.HasExited) return;

        // Attach to the console and send Ctrl+C
        try
        {
            // Write a known cancel marker so the user sees it
            _stdin?.WriteLine("echo.");
            _stdin?.WriteLine("echo [CANCELLED BY USER]");
            _stdin?.Flush();

            // We can't easily send Ctrl+C to an embedded console, so we
            // create a taskkill for child processes of cmd.exe
            KillChildProcesses(_cmdProcess.Id);
        }
        catch { }
    }

    /// <summary>
    /// Writes a visual separator / header into the terminal.
    /// </summary>
    public void WriteHeader(string text)
    {
        if (_stdin == null || _cmdProcess == null || _cmdProcess.HasExited) return;
        _stdin.WriteLine($"echo.");
        _stdin.WriteLine($"echo ============================================================");
        _stdin.WriteLine($"echo  {text}");
        _stdin.WriteLine($"echo ============================================================");
        _stdin.WriteLine($"echo.");
        _stdin.Flush();
    }

    /// <summary>
    /// Clears the terminal screen.
    /// </summary>
    public void Clear()
    {
        SendRawLine("cls");
    }

    private async Task<IntPtr> WaitForConsoleWindowAsync(int processId, int timeoutMs)
    {
        var sw = Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < timeoutMs)
        {
            var hwnd = FindWindowByProcessId(processId);
            if (hwnd != IntPtr.Zero)
                return hwnd;
            await Task.Delay(100);
        }
        return IntPtr.Zero;
    }

    private static IntPtr FindWindowByProcessId(int processId)
    {
        IntPtr found = IntPtr.Zero;
        EnumWindows((hwnd, _) =>
        {
            GetWindowThreadProcessId(hwnd, out uint pid);
            if (pid == (uint)processId && IsWindowVisible(hwnd))
            {
                // Verify it's a console window
                var sb = new System.Text.StringBuilder(256);
                GetClassName(hwnd, sb, sb.Capacity);
                var className = sb.ToString();
                if (className == "ConsoleWindowClass" || className.Contains("Pseudo"))
                {
                    found = hwnd;
                    return false; // stop enumerating
                }
                // Also accept the window if it belongs to our process
                if (found == IntPtr.Zero)
                    found = hwnd;
            }
            return true;
        }, IntPtr.Zero);
        return found;
    }

    private void EmbedWindow(IntPtr hwnd)
    {
        // Remove title bar, borders, etc. and make it a child window
        int style = GetWindowLong(hwnd, GWL_STYLE);
        style &= ~(WS_CAPTION | WS_THICKFRAME | WS_SYSMENU | WS_MAXIMIZEBOX | WS_MINIMIZEBOX);
        style |= WS_CHILD | WS_VISIBLE;
        SetWindowLong(hwnd, GWL_STYLE, style);

        // Reparent into our panel
        SetParent(hwnd, this.Handle);

        // Fit to panel size
        FitConsoleToPanel();
        ShowWindow(hwnd, SW_SHOW);
    }

    private void FitConsoleToPanel()
    {
        if (_consoleHwnd != IntPtr.Zero)
        {
            MoveWindow(_consoleHwnd, 0, 0, this.ClientSize.Width, this.ClientSize.Height, true);
        }
    }

    /// <summary>
    /// Focuses the embedded console window (e.g. when the user clicks on the panel).
    /// </summary>
    public void FocusTerminal()
    {
        if (_consoleHwnd != IntPtr.Zero)
            SetForegroundWindow(_consoleHwnd);
    }

    private static void KillChildProcesses(int parentId)
    {
        try
        {
            // Use taskkill to kill child processes but not the cmd.exe itself
            var psi = new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = $"/c \"wmic process where (ParentProcessId={parentId} and not Name='cmd.exe') get ProcessId /format:list 2>nul\"",
                UseShellExecute = false,
                RedirectStandardOutput = true,
                CreateNoWindow = true,
            };
            var p = Process.Start(psi);
            if (p == null) return;
            var output = p.StandardOutput.ReadToEnd();
            p.WaitForExit(3000);

            // Parse PIDs and kill them
            foreach (var line in output.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                var trimmed = line.Trim();
                if (trimmed.StartsWith("ProcessId="))
                {
                    var pidStr = trimmed["ProcessId=".Length..].Trim();
                    if (int.TryParse(pidStr, out int childPid))
                    {
                        try { Process.GetProcessById(childPid).Kill(true); } catch { }
                    }
                }
            }
        }
        catch { }
    }

    protected override void Dispose(bool disposing)
    {
        if (!_disposed && disposing)
        {
            _disposed = true;
            try
            {
                _stdin?.Close();
                if (_cmdProcess != null && !_cmdProcess.HasExited)
                {
                    _cmdProcess.Kill(entireProcessTree: true);
                }
                _cmdProcess?.Dispose();
            }
            catch { }
        }
        base.Dispose(disposing);
    }
}
