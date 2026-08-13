namespace EchoMix.Shared;

public sealed class BugReportAckMessage
{
	public bool Accepted { get; set; }

	public string? Error { get; set; }
}
