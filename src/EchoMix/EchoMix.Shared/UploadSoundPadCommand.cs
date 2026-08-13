namespace EchoMix.Shared;

public sealed class UploadSoundPadCommand
{
	public int PadIndex { get; set; }

	public string SourceFilePath { get; set; } = string.Empty;
}
