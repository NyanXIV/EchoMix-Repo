using System.Collections.Generic;

namespace EchoGlam.Shared;

public sealed class GlamourPage
{
	public List<GlamourSummary> Entries { get; set; } = new List<GlamourSummary>();

	public int Total { get; set; }

	public int Page { get; set; }

	public int PageSize { get; set; }
}
