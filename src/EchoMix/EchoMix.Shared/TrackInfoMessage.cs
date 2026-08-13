namespace EchoMix.Shared;

public sealed class TrackInfoMessage
{
	public string? TitleA { get; set; }

	public double PositionSecondsA { get; set; }

	public double DurationSecondsA { get; set; }

	public string? TitleB { get; set; }

	public double PositionSecondsB { get; set; }

	public double DurationSecondsB { get; set; }

	public bool IsSpotifyModeActive { get; set; }
}
