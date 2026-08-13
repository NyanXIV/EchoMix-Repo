namespace EchoNav;

public sealed record BugReportAck
{
	public string Error { get; init; } = string.Empty;
}
