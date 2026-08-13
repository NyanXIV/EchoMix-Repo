namespace EchoMix.Shared;

public sealed class DjProfileLikeResultMessage
{
	public bool Success { get; set; }

	public string? Error { get; set; }

	public string ProfileId { get; set; } = string.Empty;

	public int LikeCount { get; set; }

	public bool IsLiked { get; set; }
}
