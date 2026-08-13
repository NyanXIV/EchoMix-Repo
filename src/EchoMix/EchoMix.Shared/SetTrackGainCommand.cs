namespace EchoMix.Shared;

public sealed class SetTrackGainCommand
{
	public string PlaylistName { get; set; } = string.Empty;

	public string TrackFilePath { get; set; } = string.Empty;

	public float Gain { get; set; }
}
