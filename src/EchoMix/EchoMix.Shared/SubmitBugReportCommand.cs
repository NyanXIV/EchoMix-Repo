namespace EchoMix.Shared;

public sealed class SubmitBugReportCommand
{
	public string? Description { get; set; }

	public string? DiscordName { get; set; }

	public string PluginVersion { get; set; } = string.Empty;

	public string? CharacterName { get; set; }

	public string? SystemInfo { get; set; }
}
