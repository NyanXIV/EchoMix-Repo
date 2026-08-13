using EchoGlam.Shared;

namespace EchoGlam.Game;

public sealed class GallerySettings
{
	public string[] Tags { get; set; } = GalleryTags.All;

	public int MaximumPerGlamour { get; set; } = 4;

	public string[] ReportReasons { get; set; } = EchoGlam.Shared.ReportReasons.All;

	public bool SubmissionsOpen { get; set; }

	public int MaximumImages { get; set; } = 3;

	public int MaximumTitle { get; set; } = 60;

	public int MaximumDescription { get; set; } = 600;

	public int MaximumPerOwner { get; set; } = 20;

	public int BanThreshold { get; set; } = 3;
}
