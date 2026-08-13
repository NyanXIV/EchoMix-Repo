namespace EchoMix.Shared;

public sealed class SpotifyModeStatusMessage
{
	public bool IsActive { get; set; }

	public string? Error { get; set; }

	public string? NowPlayingTitle { get; set; }

	public string? NowPlayingArtist { get; set; }

	public double NowPlayingPositionSeconds { get; set; }

	public double NowPlayingDurationSeconds { get; set; }

	public bool NowPlayingIsPlaying { get; set; }
}
