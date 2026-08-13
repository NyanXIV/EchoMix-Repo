namespace EchoMix.Shared;

public sealed class DjProfileDetailSnapshotMessage
{
	public DjProfileDetailDto? Profile { get; set; }

	public string? Error { get; set; }
}
