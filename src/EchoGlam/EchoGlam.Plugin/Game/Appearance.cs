using System;
using System.Collections.Generic;
using System.Linq;
using FFXIVClientStructs.FFXIV.Client.Game.Character;

namespace EchoGlam.Game;

public static class Appearance
{
	public const byte FlagBit = 128;

	private static bool verified;

	public static bool LayoutTrusted { get; private set; } = true;

	public static bool HasFlagBit(CustomizeIndex index)
	{
		if (index == CustomizeIndex.HasHighlights || index == CustomizeIndex.EyeShape)
		{
			return true;
		}
		return false;
	}

	public unsafe static CustomizeSet Read(Character* character)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		CustomizeSet set = new CustomizeSet();
		CustomizeData source = ((DrawDataContainer)(&((Character)character).DrawData)).CustomizeData;
		for (int i = 0; i < 26; i++)
		{
			set.Data[i] = ((CustomizeData)(ref source)).Data[i];
		}
		return set;
	}

	public unsafe static void Write(Character* character, CustomizeSet set)
	{
		for (int i = 0; i < 26; i++)
		{
			((CustomizeData)(&((DrawDataContainer)(&((Character)character).DrawData)).CustomizeData)).Data[i] = set.Data[i];
		}
	}

	public unsafe static void VerifyLayout(Character* character)
	{
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		if (verified)
		{
			return;
		}
		verified = true;
		CustomizeData data = ((DrawDataContainer)(&((Character)character).DrawData)).CustomizeData;
		(CustomizeIndex, byte, string)[] anchors = new(CustomizeIndex, byte, string)[11]
		{
			(CustomizeIndex.Race, data.Race, "Race"),
			(CustomizeIndex.Sex, data.Sex, "Sex"),
			(CustomizeIndex.BodyType, data.BodyType, "BodyType"),
			(CustomizeIndex.Height, data.Height, "Height"),
			(CustomizeIndex.Tribe, data.Tribe, "Tribe"),
			(CustomizeIndex.Face, data.Face, "Face"),
			(CustomizeIndex.SkinColour, data.SkinColor, "SkinColor"),
			(CustomizeIndex.HairColour, data.HairColor, "HairColor"),
			(CustomizeIndex.Eyebrows, data.Eyebrows, "Eyebrows"),
			(CustomizeIndex.EyeShape, ((CustomizeData)(ref data)).EyeShape, "EyeShape"),
			(CustomizeIndex.BustSize, data.BustSize, "BustSize")
		};
		List<(CustomizeIndex, byte, string)> bad = anchors.Where(((CustomizeIndex Index, byte Named, string Label) a) => (((CustomizeData)(ref data)).Data[(int)a.Index] & 0x7F) != (a.Named & 0x7F)).ToList();
		if (bad.Count == 0)
		{
			Plugin.Log.Information($"[EchoGlam] Customise layout verified against {anchors.Length} named fields.", Array.Empty<object>());
			return;
		}
		LayoutTrusted = false;
		foreach (var (index, named, label) in bad)
		{
			Plugin.Log.Error($"[EchoGlam] Customise layout MISMATCH: {label} is {named} but index {(int)index} ({index}) holds {((CustomizeData)(ref data)).Data[(int)index]}. The appearance editor is disabled - the " + "index map in CustomizeIndex no longer matches the game.", Array.Empty<object>());
		}
	}
}
