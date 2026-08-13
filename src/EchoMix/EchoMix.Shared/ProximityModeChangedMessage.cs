namespace EchoMix.Shared;

public sealed class ProximityModeChangedMessage
{
	public bool IsProximityAudio { get; set; }

	public float ProximityRange { get; set; } = 30f;
}
