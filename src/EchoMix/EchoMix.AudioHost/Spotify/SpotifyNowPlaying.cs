namespace EchoMix.AudioHost.Spotify;

public sealed class SpotifyNowPlaying
{
	public string? Title { get; set; }

	public string? Artist { get; set; }

	public double DurationMs { get; set; }

	public double ProgressMs { get; set; }

	public bool IsPlaying { get; set; }
}
