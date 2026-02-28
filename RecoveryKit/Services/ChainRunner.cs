using RecoveryKit.Models;

namespace RecoveryKit.Services;

/// <summary>
/// Runs a chain of recovery commands sequentially with progress reporting.
/// </summary>
public class ChainRunner
{
    private readonly CommandRunner _commandRunner;
    private readonly LogService _logService;
    private CancellationTokenSource? _cts;

    public event Action<int, int, ChainStep>? StepStarted;     // currentIndex, total, step
    public event Action<int, int, ChainStep>? StepCompleted;    // currentIndex, total, step
    public event Action<int, int>? ChainCompleted;              // succeeded, total
    public event Action? ChainCancelled;

    public bool IsRunning { get; private set; }

    public ChainRunner(CommandRunner commandRunner, LogService logService)
    {
        _commandRunner = commandRunner;
        _logService = logService;
    }

    public async Task RunChainAsync(List<ChainStep> steps)
    {
        _cts = new CancellationTokenSource();
        IsRunning = true;

        var enabledSteps = steps.Where(s => s.IsEnabled).ToList();
        var total = enabledSteps.Count;
        var succeeded = 0;

        _logService.LogSeparator();
        _logService.Log($"Starting Recovery Chain: {total} steps");
        _logService.LogSeparator();

        // Mark disabled steps
        foreach (var step in steps.Where(s => !s.IsEnabled))
        {
            step.Status = ChainStepStatus.Skipped;
            step.ResultMessage = "Skipped by user";
        }

        for (int i = 0; i < enabledSteps.Count; i++)
        {
            var step = enabledSteps[i];

            if (_cts.Token.IsCancellationRequested)
            {
                step.Status = ChainStepStatus.Cancelled;
                step.ResultMessage = "Chain cancelled";
                continue;
            }

            step.Status = ChainStepStatus.Running;
            StepStarted?.Invoke(i + 1, total, step);
            _logService.Log($"Step {i + 1}/{total}: {step.Command.Name}");

            try
            {
                var exitCode = await _commandRunner.RunAsync(step.Command, _cts.Token);

                if (_cts.Token.IsCancellationRequested)
                {
                    step.Status = ChainStepStatus.Cancelled;
                    step.ResultMessage = "Cancelled";
                }
                else if (exitCode == 0)
                {
                    step.Status = ChainStepStatus.Success;
                    step.ResultMessage = "Completed successfully";
                    succeeded++;
                }
                else
                {
                    step.Status = ChainStepStatus.Failed;
                    step.ResultMessage = $"Exited with code {exitCode}";
                }
            }
            catch (OperationCanceledException)
            {
                step.Status = ChainStepStatus.Cancelled;
                step.ResultMessage = "Cancelled";
                ChainCancelled?.Invoke();
                break;
            }
            catch (Exception ex)
            {
                step.Status = ChainStepStatus.Failed;
                step.ResultMessage = ex.Message;
            }

            StepCompleted?.Invoke(i + 1, total, step);
        }

        _logService.LogSeparator();
        _logService.Log($"Recovery Chain Complete: {succeeded}/{total} steps succeeded");
        _logService.LogSeparator();

        IsRunning = false;
        ChainCompleted?.Invoke(succeeded, total);
    }

    public void Cancel()
    {
        _cts?.Cancel();
        _commandRunner.Cancel();
    }
}
