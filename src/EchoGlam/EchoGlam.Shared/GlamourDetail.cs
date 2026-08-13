using System.Collections.Generic;

namespace EchoGlam.Shared;

public sealed class GlamourDetail : GlamourSummary
{
	public string Description { get; set; } = string.Empty;

	public List<GlamourSlotDto> Slots { get; set; } = new List<GlamourSlotDto>();

	public string? Appearance { get; set; }
}
