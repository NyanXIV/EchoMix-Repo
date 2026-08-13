namespace EchoMix.Shared;

public sealed class DjProfileImageAckMessage
{
	public bool Success { get; set; }

	public string? Error { get; set; }

	public string ProfileId { get; set; } = string.Empty;

	public string Slot { get; set; } = string.Empty;
}
