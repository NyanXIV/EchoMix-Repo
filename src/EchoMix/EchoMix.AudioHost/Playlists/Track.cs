namespace EchoMix.AudioHost.Playlists;

public sealed class Track
{
	public string Title { get; set; } = string.Empty;

	public string FilePath { get; set; } = string.Empty;

	public double DurationSeconds { get; set; }

	public float Gain { get; set; } = 1f;

	public float? Bpm { get; set; }

	public float? BeatGridOffsetSeconds { get; set; }
}
