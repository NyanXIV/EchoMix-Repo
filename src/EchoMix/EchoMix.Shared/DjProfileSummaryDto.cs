using System.Collections.Generic;

namespace EchoMix.Shared;

public sealed class DjProfileSummaryDto
{
	public string Id { get; set; } = string.Empty;

	public string DjName { get; set; } = string.Empty;

	public string? Bio { get; set; }

	public List<string> Genres { get; set; } = new List<string>();

	public string? AvatarBase64 { get; set; }

	public float FrameColorR { get; set; }

	public float FrameColorG { get; set; }

	public float FrameColorB { get; set; }

	public string FrameStyle { get; set; } = "Solid";

	public string NameEffect { get; set; } = "None";

	public float NameColorR { get; set; }

	public float NameColorG { get; set; }

	public float NameColorB { get; set; }

	public int LikeCount { get; set; }

	public bool IsLikedByRequester { get; set; }

	public int FollowerCount { get; set; }

	public bool IsFollowedByRequester { get; set; }

	public bool IsLiveNow { get; set; }

	public string? LiveRoomCode { get; set; }

	public int ListenerCount { get; set; }

	public bool IsOwnProfile { get; set; }
}
