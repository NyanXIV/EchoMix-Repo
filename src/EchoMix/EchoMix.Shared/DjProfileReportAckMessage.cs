namespace EchoMix.Shared;

public sealed class DjProfileReportAckMessage
{
	public bool Accepted { get; set; }

	public string? Error { get; set; }
}
