namespace EchoMix.Shared;

public sealed class RequestSongCommand
{
	public string SourceFilePath { get; set; } = string.Empty;

	public string RequesterName { get; set; } = string.Empty;
}
