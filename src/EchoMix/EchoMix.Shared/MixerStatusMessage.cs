namespace EchoMix.Shared;

public sealed class MixerStatusMessage
{
	public DeckStatus DeckA { get; set; } = new DeckStatus();

	public DeckStatus DeckB { get; set; } = new DeckStatus();

	public float CrossfaderPosition { get; set; }

	public CrossfaderCurve? CrossfaderCurve { get; set; }

	public bool AutoDjEnabled { get; set; }

	public float AutoDjFadeSeconds { get; set; } = 6f;

	public float MasterVolume { get; set; }

	public bool IsOutputMuted { get; set; }

	public float OutputPeak { get; set; }

	public BroadcastStatusMessage Broadcast { get; set; } = new BroadcastStatusMessage();

	public SpotifyModeStatusMessage SpotifyMode { get; set; } = new SpotifyModeStatusMessage();

	public ExternalInputModeStatusMessage ExternalInputMode { get; set; } = new ExternalInputModeStatusMessage();

	public string? PreviewingFilePath { get; set; }
}
