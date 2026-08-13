namespace EchoMix.Shared;

public sealed class UploadTrackCommand
{
	public string PlaylistName { get; set; } = string.Empty;

	public string SourceFilePath { get; set; } = string.Empty;
}
