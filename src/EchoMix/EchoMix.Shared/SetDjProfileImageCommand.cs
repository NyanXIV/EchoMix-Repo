namespace EchoMix.Shared;

public sealed class SetDjProfileImageCommand
{
	public string ProfileId { get; set; } = string.Empty;

	public string CharacterName { get; set; } = string.Empty;

	public string Slot { get; set; } = string.Empty;

	public string SourceFilePath { get; set; } = string.Empty;
}
