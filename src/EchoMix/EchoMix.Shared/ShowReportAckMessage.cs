namespace EchoMix.Shared;

public sealed class ShowReportAckMessage
{
	public bool Accepted { get; set; }

	public string? Error { get; set; }
}
