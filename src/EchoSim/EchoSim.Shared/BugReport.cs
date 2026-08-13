namespace EchoSim.Shared;

public sealed class BugReport
{
	public string Description { get; set; } = string.Empty;

	public string Name { get; set; } = string.Empty;

	public string PluginVersion { get; set; } = string.Empty;

	public bool DevBuild { get; set; }

	public string SelectedJob { get; set; } = string.Empty;

	public string CurrentJob { get; set; } = string.Empty;

	public string Stats { get; set; } = string.Empty;

	public string Consumables { get; set; } = string.Empty;

	public string Screen { get; set; } = string.Empty;

	public string GameVersion { get; set; } = string.Empty;

	public string DalamudVersion { get; set; } = string.Empty;
}
