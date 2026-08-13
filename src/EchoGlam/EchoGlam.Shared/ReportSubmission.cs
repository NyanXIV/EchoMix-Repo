namespace EchoGlam.Shared;

public sealed class ReportSubmission
{
	public string OwnerKey { get; set; } = string.Empty;

	public string TargetId { get; set; } = string.Empty;

	public string Reason { get; set; } = string.Empty;

	public string Note { get; set; } = string.Empty;
}
