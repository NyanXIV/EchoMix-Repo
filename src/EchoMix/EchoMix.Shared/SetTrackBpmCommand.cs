namespace EchoMix.Shared;

public sealed class SetTrackBpmCommand
{
	public string PlaylistName { get; set; } = string.Empty;

	public string TrackFilePath { get; set; } = string.Empty;

	public float? Bpm { get; set; }
}
