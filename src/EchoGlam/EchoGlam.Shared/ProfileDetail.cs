using System.Collections.Generic;

namespace EchoGlam.Shared;

public sealed class ProfileDetail : ProfileSummary
{
	public string Bio { get; set; } = string.Empty;

	public List<GlamourSummary> Glamours { get; set; } = new List<GlamourSummary>();

	public List<GlamourSummary> Favourites { get; set; } = new List<GlamourSummary>();
}
