namespace EchoMix.Shared;

public sealed class SetSoundPadLoopCommand
{
	public int PadIndex { get; set; }

	public bool Looping { get; set; }
}
