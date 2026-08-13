using System;
using System.Collections.Generic;
using System.Linq;

namespace EchoGlam.Game;

public sealed class Outfit
{
	public string Name { get; set; } = string.Empty;

	public List<OutfitSlot> Slots { get; set; } = new List<OutfitSlot>();

	public string? Appearance { get; set; }

	public DateTime SavedAtUtc { get; set; } = DateTime.UtcNow;

	public bool HasAppearance => !string.IsNullOrEmpty(Appearance);

	public Dictionary<GlamSlot, GlamEntry> ToLook()
	{
		return Slots.ToDictionary((OutfitSlot s) => s.Slot, (OutfitSlot s) => new GlamEntry(s.ItemId, s.Stain0, s.Stain1));
	}

	public CustomizeSet? ToAppearance()
	{
		if (!string.IsNullOrEmpty(Appearance))
		{
			return CustomizeSet.FromBase64(Appearance);
		}
		return null;
	}
}
