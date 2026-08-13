namespace EchoMix.Shared;

public sealed class RemoveTrackCommand
{
	public string PlaylistName { get; set; } = string.Empty;

	public string TrackFilePath { get; set; } = string.Empty;
}
