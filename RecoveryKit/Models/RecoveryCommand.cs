namespace RecoveryKit.Models;

public enum RiskLevel
{
    Safe,       // Read-only / diagnostic commands
    Moderate,   // Makes changes but generally safe
    High        // Requires restart or potentially destructive
}

public enum CommandType
{
    Cmd,
    PowerShell
}

public class RecoveryCommand
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Command { get; set; } = string.Empty;
    public string? Arguments { get; set; }
    public CommandType Type { get; set; } = CommandType.Cmd;
    public RiskLevel Risk { get; set; } = RiskLevel.Safe;
    public bool RequiresRestart { get; set; }
    public string Category { get; set; } = string.Empty;
    public int EstimatedSeconds { get; set; } = 60;

    /// <summary>
    /// Gets the full command string for display purposes.
    /// </summary>
    public string DisplayCommand => Type == CommandType.PowerShell
        ? $"powershell -Command \"{Command} {Arguments}\""
        : $"{Command} {Arguments}".Trim();
}
