namespace EchoMix.Shared;

public sealed class SubmitShowReportMessage
{
	public string RoomCode { get; set; } = string.Empty;

	public string? ShowName { get; set; }

	public string? DjName { get; set; }

	public string Reason { get; set; } = string.Empty;

	public string? ReporterCharacterName { get; set; }
}
