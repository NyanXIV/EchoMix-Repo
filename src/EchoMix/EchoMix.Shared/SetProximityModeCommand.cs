namespace EchoMix.Shared;

public sealed class SetProximityModeCommand
{
	public bool IsProximityAudio { get; set; }

	public float ProximityRange { get; set; } = 30f;
}
