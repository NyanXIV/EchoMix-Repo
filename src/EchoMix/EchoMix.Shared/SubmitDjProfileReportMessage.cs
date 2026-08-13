namespace EchoMix.Shared;

public sealed class SubmitDjProfileReportMessage
{
	public string ProfileId { get; set; } = string.Empty;

	public string Reason { get; set; } = string.Empty;

	public string? ReporterCharacterName { get; set; }
}
