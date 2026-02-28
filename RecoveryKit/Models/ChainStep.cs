namespace RecoveryKit.Models;

public class ChainStep
{
    public RecoveryCommand Command { get; set; } = null!;
    public bool IsEnabled { get; set; } = true;
    public ChainStepStatus Status { get; set; } = ChainStepStatus.Pending;
    public string? ResultMessage { get; set; }
}

public enum ChainStepStatus
{
    Pending,
    Running,
    Success,
    Failed,
    Skipped,
    Cancelled
}
