namespace EchoMix.Shared;

public sealed class SetSoundPadLoopIntervalCommand
{
	public int PadIndex { get; set; }

	public float IntervalSeconds { get; set; }
}
