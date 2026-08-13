using System;
using System.Collections.Generic;

namespace EchoGlam.Shared;

public static class GalleryTags
{
	public static readonly string[] All = new string[33]
	{
		"Casual", "Formal", "Elegant", "Cute", "Dark", "Edgy", "Gothic", "Punk", "Regal", "Rustic",
		"Minimal", "Ornate", "Monochrome", "Colourful", "Armour", "Knight", "Mage", "Witch", "Rogue", "Pirate",
		"Uniform", "Maid", "Idol", "Tribal", "Steampunk", "Kimono", "Swimwear", "Seasonal", "Festival", "Nightlife",
		"Cosplay", "Roleplay", "Wedding"
	};

	public const int MaximumPerGlamour = 4;

	public static bool IsValid(string? tag)
	{
		if (tag != null)
		{
			return Array.IndexOf<string>(All, tag) >= 0;
		}
		return false;
	}

	public static string[] Clean(IEnumerable<string>? tags)
	{
		if (tags == null)
		{
			return Array.Empty<string>();
		}
		List<string> kept = new List<string>();
		string[] all = All;
		foreach (string tag in all)
		{
			if (kept.Count >= 4)
			{
				break;
			}
			foreach (string tag2 in tags)
			{
				if (string.Equals(tag2, tag, StringComparison.OrdinalIgnoreCase))
				{
					kept.Add(tag);
					break;
				}
			}
		}
		return kept.ToArray();
	}
}
