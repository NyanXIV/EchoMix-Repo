namespace EchoGlam.Game;

public sealed record BugReportAck
{
	public bool Ok { get; init; }

	public bool Delivered { get; init; }

	public string Error { get; init; } = string.Empty;
}
