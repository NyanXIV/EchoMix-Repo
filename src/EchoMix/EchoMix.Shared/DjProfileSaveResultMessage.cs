namespace EchoMix.Shared;

public sealed class DjProfileSaveResultMessage
{
	public bool Success { get; set; }

	public string? Error { get; set; }

	public string? ProfileId { get; set; }
}
