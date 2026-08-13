namespace EchoMix.Shared;

public sealed class AssignTrackToDeckCommand
{
	public DeckId Deck { get; set; }

	public string Title { get; set; } = string.Empty;

	public string FilePath { get; set; } = string.Empty;

	public float Gain { get; set; } = 1f;

	public double DurationSeconds { get; set; }

	public float? Bpm { get; set; }

	public float? BeatGridOffsetSeconds { get; set; }
}
