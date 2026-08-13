namespace EchoMix.Shared;

public sealed class SetSoundPadLabelCommand
{
	public int PadIndex { get; set; }

	public string Label { get; set; } = string.Empty;
}
