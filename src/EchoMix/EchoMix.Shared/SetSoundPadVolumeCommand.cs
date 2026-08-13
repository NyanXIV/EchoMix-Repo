namespace EchoMix.Shared;

public sealed class SetSoundPadVolumeCommand
{
	public int PadIndex { get; set; }

	public float Volume { get; set; }
}
