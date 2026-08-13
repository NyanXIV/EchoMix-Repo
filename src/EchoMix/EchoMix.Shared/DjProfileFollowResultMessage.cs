namespace EchoMix.Shared;

public sealed class DjProfileFollowResultMessage
{
	public bool Success { get; set; }

	public string? Error { get; set; }

	public string ProfileId { get; set; } = string.Empty;

	public int FollowerCount { get; set; }

	public bool IsFollowing { get; set; }
}
