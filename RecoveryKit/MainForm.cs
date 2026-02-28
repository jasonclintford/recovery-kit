using RecoveryKit.Models;
using RecoveryKit.Services;
using RecoveryKit.Views;

namespace RecoveryKit;

public partial class MainForm : Form
{
    private readonly LogService _logService;
    private readonly CommandRunner _commandRunner;
    private readonly ChainRunner _chainRunner;

    private TabControl _tabControl = null!;
    private EmbeddedTerminal _terminal = null!;
    private Button _cancelButton = null!;
    private Button _clearButton = null!;
    private Button _openLogButton = null!;
    private Label _statusLabel = null!;
    private ProgressBar _progressBar = null!;

    // Chain tab controls
    private CheckedListBox _chainChecklist = null!;
    private Button _chainRunButton = null!;
    private Button _chainSelectAllButton = null!;
    private Button _chainDeselectAllButton = null!;
    private Label _chainStatusLabel = null!;
    private ProgressBar _chainProgressBar = null!;
    private List<ChainStep> _chainSteps = new();

    public MainForm()
    {
        _logService = new LogService();
        _commandRunner = new CommandRunner();
        _chainRunner = new ChainRunner(_commandRunner, _logService);

        InitializeComponent();
        SetupUI();
        WireEvents();

        _logService.StartSession();
        _logService.Log("Windows Recovery Kit started.");
        _logService.Log($"Running as: {(IsAdmin() ? "Administrator" : "Standard User (some commands may fail)")}");

        // Start the embedded terminal after the form loads
        this.Load += async (_, _) =>
        {
            await _terminal.StartAsync();
            _commandRunner.AttachTerminal(_terminal);

            if (!IsAdmin())
            {
                _terminal.SendRawLine("echo.");
                _terminal.SendRawLine("echo  [WARNING] Not running as Administrator. Some commands may fail.");
                _terminal.SendRawLine("echo.");
            }
        };
    }

    private void SetupUI()
    {
        // Main form settings
        this.Text = "Windows Recovery Kit";
        this.Size = new Size(1100, 800);
        this.MinimumSize = new Size(900, 650);
        this.StartPosition = FormStartPosition.CenterScreen;
        this.BackColor = Color.FromArgb(30, 30, 30);
        this.ForeColor = Color.White;
        this.Font = new Font("Segoe UI", 9.5f);

        // Status bar at very bottom (add first so it docks below everything)
        var statusBar = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 30,
            BackColor = Color.FromArgb(40, 40, 40),
            Padding = new Padding(8, 4, 8, 4),
        };
        this.Controls.Add(statusBar);

        _statusLabel = new Label
        {
            Text = "Ready",
            Dock = DockStyle.Left,
            ForeColor = Color.FromArgb(150, 150, 150),
            Font = new Font("Segoe UI", 9f),
            AutoSize = true,
            TextAlign = ContentAlignment.MiddleLeft,
        };
        statusBar.Controls.Add(_statusLabel);

        _progressBar = new ProgressBar
        {
            Dock = DockStyle.Right,
            Width = 200,
            Style = ProgressBarStyle.Marquee,
            MarqueeAnimationSpeed = 30,
            Visible = false,
        };
        statusBar.Controls.Add(_progressBar);

        // Main split: top = tabs, bottom = terminal
        var splitContainer = new SplitContainer
        {
            Dock = DockStyle.Fill,
            Orientation = Orientation.Horizontal,
            SplitterDistance = 380,
            BackColor = Color.FromArgb(30, 30, 30),
            ForeColor = Color.White,
            Panel1MinSize = 200,
            Panel2MinSize = 150,
            SplitterWidth = 6,
        };
        this.Controls.Add(splitContainer);

        // --- TOP: Tab Control ---
        _tabControl = new TabControl
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 10f),
            Padding = new Point(12, 6),
        };
        splitContainer.Panel1.Controls.Add(_tabControl);

        // Build category tabs
        var categories = CommandRegistry.GetAllCategories();
        foreach (var category in categories)
        {
            var tab = CreateCategoryTab(category);
            _tabControl.TabPages.Add(tab);
        }

        // Build chain tab
        var chainTab = CreateChainTab();
        _tabControl.TabPages.Add(chainTab);

        // --- BOTTOM: Terminal Panel ---
        var terminalContainer = new Panel
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Black,
            Padding = new Padding(0),
        };
        splitContainer.Panel2.Controls.Add(terminalContainer);

        // Terminal header bar with buttons
        var terminalHeader = new Panel
        {
            Dock = DockStyle.Top,
            Height = 36,
            BackColor = Color.FromArgb(20, 20, 20),
        };
        terminalContainer.Controls.Add(terminalHeader);

        var terminalTitle = new Label
        {
            Text = "  Terminal",
            Font = new Font("Cascadia Mono", 10f, FontStyle.Bold),
            ForeColor = Color.FromArgb(80, 200, 100),
            Location = new Point(4, 8),
            AutoSize = true,
        };
        terminalHeader.Controls.Add(terminalTitle);

        _cancelButton = new Button
        {
            Text = "Cancel",
            Size = new Size(75, 26),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(160, 40, 40),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 8.5f, FontStyle.Bold),
            Enabled = false,
        };
        _cancelButton.FlatAppearance.BorderColor = Color.FromArgb(200, 60, 60);
        _cancelButton.Click += (_, _) => CancelCurrent();
        terminalHeader.Controls.Add(_cancelButton);

        _clearButton = new Button
        {
            Text = "Clear",
            Size = new Size(65, 26),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(50, 50, 50),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 8.5f),
        };
        _clearButton.FlatAppearance.BorderColor = Color.FromArgb(70, 70, 70);
        _clearButton.Click += (_, _) => _terminal.Clear();
        terminalHeader.Controls.Add(_clearButton);

        _openLogButton = new Button
        {
            Text = "Open Log",
            Size = new Size(80, 26),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(50, 50, 50),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 8.5f),
        };
        _openLogButton.FlatAppearance.BorderColor = Color.FromArgb(70, 70, 70);
        _openLogButton.Click += (_, _) => OpenLogFile();
        terminalHeader.Controls.Add(_openLogButton);

        // Position header buttons on the right
        terminalHeader.Resize += (_, _) =>
        {
            _openLogButton.Location = new Point(terminalHeader.Width - 90, 5);
            _clearButton.Location = new Point(terminalHeader.Width - 162, 5);
            _cancelButton.Location = new Point(terminalHeader.Width - 244, 5);
        };
        // Trigger initial layout
        _openLogButton.Location = new Point(terminalHeader.Width - 90, 5);
        _clearButton.Location = new Point(terminalHeader.Width - 162, 5);
        _cancelButton.Location = new Point(terminalHeader.Width - 244, 5);

        // The actual embedded terminal
        _terminal = new EmbeddedTerminal
        {
            Dock = DockStyle.Fill,
        };
        terminalContainer.Controls.Add(_terminal);
        _terminal.BringToFront(); // ensure it's below the header in dock order

        // Click on terminal to focus it
        _terminal.Click += (_, _) => _terminal.FocusTerminal();
    }

    private TabPage CreateCategoryTab(CommandCategory category)
    {
        var tab = new TabPage($" {category.IconChar} {category.Name} ")
        {
            BackColor = Color.FromArgb(35, 35, 35),
            ForeColor = Color.White,
            AutoScroll = true,
            Padding = new Padding(12),
        };

        // Category description at top
        var descLabel = new Label
        {
            Text = category.Description,
            Font = new Font("Segoe UI", 10f, FontStyle.Italic),
            ForeColor = Color.FromArgb(160, 160, 160),
            Dock = DockStyle.Top,
            Height = 30,
            Padding = new Padding(0, 4, 0, 4),
        };
        tab.Controls.Add(descLabel);

        // Flow panel for command cards
        var flowPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            WrapContents = true,
            FlowDirection = FlowDirection.LeftToRight,
            BackColor = Color.FromArgb(35, 35, 35),
            Padding = new Padding(0, 8, 0, 0),
        };
        tab.Controls.Add(flowPanel);
        flowPanel.BringToFront();

        foreach (var command in category.Commands)
        {
            var card = CreateCommandCard(command);
            flowPanel.Controls.Add(card);
        }

        return tab;
    }

    private Panel CreateCommandCard(RecoveryCommand command)
    {
        var riskColor = command.Risk switch
        {
            RiskLevel.Safe => Color.FromArgb(50, 150, 80),
            RiskLevel.Moderate => Color.FromArgb(200, 160, 40),
            RiskLevel.High => Color.FromArgb(200, 60, 60),
            _ => Color.Gray
        };

        var riskBg = command.Risk switch
        {
            RiskLevel.Safe => Color.FromArgb(35, 60, 40),
            RiskLevel.Moderate => Color.FromArgb(60, 55, 30),
            RiskLevel.High => Color.FromArgb(60, 30, 30),
            _ => Color.FromArgb(45, 45, 45)
        };

        var card = new Panel
        {
            Size = new Size(310, 120),
            BackColor = Color.FromArgb(45, 45, 45),
            Margin = new Padding(6),
            Padding = new Padding(10),
        };

        // Risk indicator stripe on left
        var riskStripe = new Panel
        {
            Dock = DockStyle.Left,
            Width = 4,
            BackColor = riskColor,
        };
        card.Controls.Add(riskStripe);

        // Command name
        var nameLabel = new Label
        {
            Text = command.Name,
            Font = new Font("Segoe UI Semibold", 10.5f),
            ForeColor = Color.White,
            Location = new Point(20, 8),
            AutoSize = true,
            MaximumSize = new Size(270, 0),
        };
        card.Controls.Add(nameLabel);

        // Risk badge
        var riskBadge = new Label
        {
            Text = command.Risk.ToString(),
            Font = new Font("Segoe UI", 7.5f, FontStyle.Bold),
            ForeColor = riskColor,
            BackColor = riskBg,
            TextAlign = ContentAlignment.MiddleCenter,
            Size = new Size(65, 18),
            Location = new Point(235, 10),
            Padding = new Padding(2),
        };
        card.Controls.Add(riskBadge);

        // Description
        var descLabel = new Label
        {
            Text = command.Description,
            Font = new Font("Segoe UI", 8.5f),
            ForeColor = Color.FromArgb(170, 170, 170),
            Location = new Point(20, 32),
            Size = new Size(275, 44),
        };
        card.Controls.Add(descLabel);

        // Restart warning
        if (command.RequiresRestart)
        {
            var restartLabel = new Label
            {
                Text = "!! Requires restart",
                Font = new Font("Segoe UI", 7.5f),
                ForeColor = Color.FromArgb(220, 160, 50),
                Location = new Point(20, 76),
                AutoSize = true,
            };
            card.Controls.Add(restartLabel);
        }

        // Time estimate
        var timeStr = command.EstimatedSeconds < 60 ? $"~{command.EstimatedSeconds}s"
            : command.EstimatedSeconds < 3600 ? $"~{command.EstimatedSeconds / 60}m"
            : $"~{command.EstimatedSeconds / 3600}h";

        var timeLabel = new Label
        {
            Text = timeStr,
            Font = new Font("Segoe UI", 7.5f),
            ForeColor = Color.FromArgb(130, 130, 130),
            Location = new Point(command.RequiresRestart ? 140 : 20, 76),
            AutoSize = true,
        };
        card.Controls.Add(timeLabel);

        // Run button
        var runButton = new Button
        {
            Text = "> Run",
            Size = new Size(70, 28),
            Location = new Point(225, 82),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(45, 100, 160),
            ForeColor = Color.White,
            Font = new Font("Segoe UI Semibold", 9f),
            Cursor = Cursors.Hand,
        };
        runButton.FlatAppearance.BorderColor = Color.FromArgb(60, 120, 180);
        runButton.Click += async (_, _) =>
        {
            if (command.Risk == RiskLevel.High)
            {
                var msg = $"This is a HIGH RISK command:\n\n{command.Name}\n{command.Description}";
                if (command.RequiresRestart) msg += "\n\nThis command requires a system restart.";
                msg += "\n\nAre you sure you want to proceed?";

                var result = MessageBox.Show(msg, "Confirm High Risk Action",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (result != DialogResult.Yes) return;
            }

            await RunCommandAsync(command, runButton);
        };
        card.Controls.Add(runButton);

        return card;
    }

    private TabPage CreateChainTab()
    {
        var tab = new TabPage(" Full Recovery Pass ")
        {
            BackColor = Color.FromArgb(35, 35, 35),
            ForeColor = Color.White,
            Padding = new Padding(12),
        };

        // Header
        var headerLabel = new Label
        {
            Text = "Full Recovery Pass - Run multiple recovery steps in sequence",
            Font = new Font("Segoe UI", 11f, FontStyle.Bold),
            ForeColor = Color.White,
            Dock = DockStyle.Top,
            Height = 35,
        };
        tab.Controls.Add(headerLabel);

        var descLabel = new Label
        {
            Text = "Select the steps you want to include, then click Start. Steps run in order with live progress.",
            Font = new Font("Segoe UI", 9.5f),
            ForeColor = Color.FromArgb(160, 160, 160),
            Dock = DockStyle.Top,
            Height = 25,
        };
        tab.Controls.Add(descLabel);

        // Button panel
        var buttonPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 42,
            FlowDirection = FlowDirection.LeftToRight,
            BackColor = Color.FromArgb(35, 35, 35),
            Padding = new Padding(0, 6, 0, 6),
        };
        tab.Controls.Add(buttonPanel);

        _chainRunButton = new Button
        {
            Text = "> Start Recovery Pass",
            Size = new Size(180, 30),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(40, 130, 60),
            ForeColor = Color.White,
            Font = new Font("Segoe UI Semibold", 10f),
            Cursor = Cursors.Hand,
            Margin = new Padding(0, 0, 8, 0),
        };
        _chainRunButton.FlatAppearance.BorderColor = Color.FromArgb(50, 160, 70);
        _chainRunButton.Click += async (_, _) => await RunChainAsync();
        buttonPanel.Controls.Add(_chainRunButton);

        _chainSelectAllButton = new Button
        {
            Text = "Select All",
            Size = new Size(90, 30),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(60, 60, 60),
            ForeColor = Color.White,
            Margin = new Padding(0, 0, 4, 0),
        };
        _chainSelectAllButton.FlatAppearance.BorderColor = Color.FromArgb(80, 80, 80);
        _chainSelectAllButton.Click += (_, _) =>
        {
            for (int i = 0; i < _chainChecklist.Items.Count; i++)
                _chainChecklist.SetItemChecked(i, true);
        };
        buttonPanel.Controls.Add(_chainSelectAllButton);

        _chainDeselectAllButton = new Button
        {
            Text = "Deselect All",
            Size = new Size(100, 30),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(60, 60, 60),
            ForeColor = Color.White,
            Margin = new Padding(0, 0, 4, 0),
        };
        _chainDeselectAllButton.FlatAppearance.BorderColor = Color.FromArgb(80, 80, 80);
        _chainDeselectAllButton.Click += (_, _) =>
        {
            for (int i = 0; i < _chainChecklist.Items.Count; i++)
                _chainChecklist.SetItemChecked(i, false);
        };
        buttonPanel.Controls.Add(_chainDeselectAllButton);

        // Chain progress
        _chainProgressBar = new ProgressBar
        {
            Dock = DockStyle.Top,
            Height = 20,
            Visible = false,
            Style = ProgressBarStyle.Continuous,
        };
        tab.Controls.Add(_chainProgressBar);

        _chainStatusLabel = new Label
        {
            Text = "",
            Font = new Font("Segoe UI", 9.5f),
            ForeColor = Color.FromArgb(100, 200, 120),
            Dock = DockStyle.Top,
            Height = 25,
        };
        tab.Controls.Add(_chainStatusLabel);

        // Checklist
        _chainChecklist = new CheckedListBox
        {
            Dock = DockStyle.Fill,
            BackColor = Color.FromArgb(25, 25, 25),
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 10f),
            BorderStyle = BorderStyle.None,
            CheckOnClick = true,
            IntegralHeight = false,
        };
        tab.Controls.Add(_chainChecklist);
        _chainChecklist.BringToFront();

        // Populate chain steps
        PopulateChainSteps();

        return tab;
    }

    private void PopulateChainSteps()
    {
        var defaultCommands = CommandRegistry.GetDefaultChainCommands();
        _chainSteps.Clear();
        _chainChecklist.Items.Clear();

        foreach (var cmd in defaultCommands)
        {
            var step = new ChainStep { Command = cmd, IsEnabled = !cmd.RequiresRestart };
            _chainSteps.Add(step);

            var riskLabel = cmd.Risk switch
            {
                RiskLevel.Safe => "[Safe]",
                RiskLevel.Moderate => "[Mod]",
                RiskLevel.High => "[HIGH]",
                _ => ""
            };

            var restartNote = cmd.RequiresRestart ? " !!Restart" : "";
            var display = $"{riskLabel} {cmd.Name} - {cmd.Description}{restartNote}";
            _chainChecklist.Items.Add(display, step.IsEnabled);
        }
    }

    private void WireEvents()
    {
        _commandRunner.OutputReceived += line =>
        {
            _logService.LogRaw(line);
        };

        _commandRunner.ErrorReceived += line =>
        {
            _logService.Log($"[ERROR] {line}");
        };

        _commandRunner.CommandCompleted += exitCode =>
        {
            BeginInvoke(() =>
            {
                _cancelButton.Enabled = false;
                _progressBar.Visible = false;
                SetStatus(exitCode == 0 ? "Command completed successfully" : $"Command exited with code {exitCode}");
                EnableAllRunButtons(true);
            });
        };

        _commandRunner.CommandCancelled += () =>
        {
            BeginInvoke(() =>
            {
                _cancelButton.Enabled = false;
                _progressBar.Visible = false;
                SetStatus("Command cancelled");
                EnableAllRunButtons(true);
            });
        };

        _chainRunner.StepStarted += (current, total, step) =>
        {
            BeginInvoke(() =>
            {
                _chainStatusLabel.Text = $"Step {current}/{total}: {step.Command.Name}";
                _chainProgressBar.Value = (int)((double)(current - 1) / total * 100);
                UpdateChainChecklistStatus(current - 1, "> RUNNING");
            });
        };

        _chainRunner.StepCompleted += (current, total, step) =>
        {
            BeginInvoke(() =>
            {
                var icon = step.Status == ChainStepStatus.Success ? "[OK]" : "[FAIL]";
                UpdateChainChecklistStatus(current - 1, $"{icon} {step.Status}");
                _chainProgressBar.Value = (int)((double)current / total * 100);
            });
        };

        _chainRunner.ChainCompleted += (succeeded, total) =>
        {
            BeginInvoke(() =>
            {
                _chainRunButton.Enabled = true;
                _chainRunButton.Text = "> Start Recovery Pass";
                _chainRunButton.BackColor = Color.FromArgb(40, 130, 60);
                _chainProgressBar.Value = 100;
                _chainStatusLabel.Text = $"Recovery Pass Complete: {succeeded}/{total} steps succeeded";
                _cancelButton.Enabled = false;
                _progressBar.Visible = false;
                EnableAllRunButtons(true);
                SetStatus("Recovery pass complete");
                PopulateChainSteps();
            });
        };
    }

    private async Task RunCommandAsync(RecoveryCommand command, Button sourceButton)
    {
        if (_commandRunner.IsRunning)
        {
            MessageBox.Show("A command is already running. Please wait or cancel it first.",
                "Busy", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        _logService.LogSeparator();
        _logService.Log($"User initiated: {command.Name}");

        EnableAllRunButtons(false);
        sourceButton.Enabled = false;
        _cancelButton.Enabled = true;
        _progressBar.Visible = true;
        SetStatus($"Running: {command.Name}...");

        await _commandRunner.RunAsync(command);
    }

    private async Task RunChainAsync()
    {
        if (_commandRunner.IsRunning || _chainRunner.IsRunning)
        {
            MessageBox.Show("A command is already running.", "Busy", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        // Sync checkbox state with steps
        for (int i = 0; i < _chainSteps.Count; i++)
        {
            _chainSteps[i].IsEnabled = _chainChecklist.GetItemChecked(i);
            _chainSteps[i].Status = ChainStepStatus.Pending;
        }

        var enabled = _chainSteps.Where(s => s.IsEnabled).ToList();
        if (enabled.Count == 0)
        {
            MessageBox.Show("No steps selected. Please check at least one step.",
                "No Steps", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        // Confirm if any high-risk steps
        var highRisk = enabled.Where(s => s.Command.Risk == RiskLevel.High).ToList();
        if (highRisk.Count > 0)
        {
            var names = string.Join("\n", highRisk.Select(s => $"  - {s.Command.Name}"));
            var result = MessageBox.Show(
                $"The following HIGH RISK steps are selected:\n\n{names}\n\nProceed with recovery pass?",
                "Confirm Recovery Pass", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (result != DialogResult.Yes) return;
        }

        _chainRunButton.Enabled = false;
        _chainRunButton.Text = "Running...";
        _chainRunButton.BackColor = Color.FromArgb(80, 80, 80);
        _chainProgressBar.Visible = true;
        _chainProgressBar.Value = 0;
        _cancelButton.Enabled = true;
        _progressBar.Visible = true;
        EnableAllRunButtons(false);
        SetStatus("Running recovery pass...");

        await _chainRunner.RunChainAsync(_chainSteps);
    }

    private void CancelCurrent()
    {
        if (_chainRunner.IsRunning)
            _chainRunner.Cancel();
        else
            _commandRunner.Cancel();
    }

    private void SetStatus(string text)
    {
        _statusLabel.Text = text;
    }

    private void OpenLogFile()
    {
        if (_logService.CurrentLogPath != null && File.Exists(_logService.CurrentLogPath))
        {
            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = _logService.CurrentLogPath,
                UseShellExecute = true,
            });
        }
        else
        {
            MessageBox.Show("No log file available yet.", "Log", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    private void EnableAllRunButtons(bool enabled)
    {
        foreach (TabPage tab in _tabControl.TabPages)
        {
            SetRunButtonsEnabled(tab, enabled);
        }
    }

    private void SetRunButtonsEnabled(Control parent, bool enabled)
    {
        foreach (Control c in parent.Controls)
        {
            if (c is Button btn && btn.Text.Contains("Run"))
                btn.Enabled = enabled;
            if (c.HasChildren)
                SetRunButtonsEnabled(c, enabled);
        }
    }

    private void UpdateChainChecklistStatus(int enabledIndex, string statusText)
    {
        int enabledCount = 0;
        for (int i = 0; i < _chainChecklist.Items.Count; i++)
        {
            if (_chainChecklist.GetItemChecked(i))
            {
                if (enabledCount == enabledIndex)
                {
                    var original = _chainChecklist.Items[i].ToString() ?? "";
                    var baseText = original;
                    var arrow = baseText.IndexOf(" -> ");
                    if (arrow >= 0)
                        baseText = baseText[..arrow];
                    _chainChecklist.Items[i] = $"{baseText} -> {statusText}";
                    return;
                }
                enabledCount++;
            }
        }
    }

    private static bool IsAdmin()
    {
        using var identity = System.Security.Principal.WindowsIdentity.GetCurrent();
        var principal = new System.Security.Principal.WindowsPrincipal(identity);
        return principal.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (_commandRunner.IsRunning || _chainRunner.IsRunning)
        {
            var result = MessageBox.Show(
                "A command is still running. Cancel it and exit?",
                "Confirm Exit", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            if (result != DialogResult.Yes)
            {
                e.Cancel = true;
                return;
            }
            CancelCurrent();
        }

        _terminal.Dispose();
        _commandRunner.Dispose();
        _logService.Dispose();
        base.OnFormClosing(e);
    }
}
