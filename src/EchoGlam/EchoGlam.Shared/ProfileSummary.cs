namespace EchoGlam.Shared;

public class ProfileSummary
{
	public string Id { get; set; } = string.Empty;

	public string DisplayName { get; set; } = string.Empty;

	public string HomeWorld { get; set; } = string.Empty;

	public bool HasAvatar { get; set; }

	public bool HasBanner { get; set; }

	public string ImageStamp { get; set; } = string.Empty;

	public int Followers { get; set; }

	public int Following { get; set; }

	public int Published { get; set; }

	public bool Mine { get; set; }

	public bool IsFollowing { get; set; }
}
