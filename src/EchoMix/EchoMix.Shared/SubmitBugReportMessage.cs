namespace EchoMix.Shared;

public sealed class SubmitBugReportMessage
{
	public string PluginVersion { get; set; } = string.Empty;

	public string? DjName { get; set; }

	public string? CharacterName { get; set; }

	public string? Description { get; set; }

	public string? DiscordName { get; set; }

	public string? StatusSnapshot { get; set; }

	public string? SystemInfo { get; set; }

	public string? LogContent { get; set; }
}
