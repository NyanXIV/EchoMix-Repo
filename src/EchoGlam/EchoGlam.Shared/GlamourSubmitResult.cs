namespace EchoGlam.Shared;

public sealed class GlamourSubmitResult
{
	public bool Accepted { get; set; }

	public string Reason { get; set; } = string.Empty;

	public string Id { get; set; } = string.Empty;
}
