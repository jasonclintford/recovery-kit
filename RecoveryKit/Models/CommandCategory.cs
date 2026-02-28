namespace RecoveryKit.Models;

public class CommandCategory
{
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string IconChar { get; set; } = "⚙";
    public List<RecoveryCommand> Commands { get; set; } = new();
}
