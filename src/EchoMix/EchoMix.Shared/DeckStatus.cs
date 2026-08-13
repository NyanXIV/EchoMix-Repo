namespace EchoMix.Shared;

public sealed class DeckStatus
{
	public bool HasTrack { get; set; }

	public string? TrackTitle { get; set; }

	public bool IsPlaying { get; set; }

	public double PositionSeconds { get; set; }

	public double DurationSeconds { get; set; }

	public double CuePointSeconds { get; set; }

	public float Gain { get; set; }

	public float Trim { get; set; }

	public float LowGainDb { get; set; }

	public float MidGainDb { get; set; }

	public float HighGainDb { get; set; }

	public float FilterKnob { get; set; }

	public float PeakLevel { get; set; }

	public bool AutoplayEnabled { get; set; } = true;

	public float? Bpm { get; set; }

	public bool SyncEnabled { get; set; }

	public float TempoRatio { get; set; } = 1f;
}
