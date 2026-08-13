namespace EchoSim.Shared;

public sealed class BugReportAck
{
	public bool Ok { get; set; }

	public bool Delivered { get; set; }

	public string Error { get; set; } = string.Empty;
}
