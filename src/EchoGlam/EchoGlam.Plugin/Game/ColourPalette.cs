using System;
using System.Collections.Generic;
using System.Numerics;
using Lumina.Data;

namespace EchoGlam.Game;

public static class ColourPalette
{
	private const int ExpectedSize = 186752;

	private const int ColourSize = 4;

	private const int ParametersSize = 9216;

	private const int ParametersOffset = 0;

	private const int InterfaceOffset = 9216;

	private const int EyesOffset = 0;

	private const int HairHighlightsOffset = 1024;

	private const int LipsDarkOffset = 2048;

	private const int FacePaintDarkOffset = 2560;

	private const int FeaturesOffset = 3072;

	private const int LipsLightOffset = 4096;

	private const int FacePaintLightOffset = 4608;

	private const int RacesOffset = 18432;

	private const int GenderClanSize = 5120;

	private const int SkinInterfaceOffset = 3072;

	private const int HairInterfaceOffset = 4096;

	private const int FullCount = 192;

	private const int TonedCount = 96;

	private const int LightBase = 128;

	private static byte[]? data;

	public static bool Ready { get; private set; }

	public static void Build()
	{
		if (Ready)
		{
			return;
		}
		try
		{
			FileResource file = Plugin.DataManager.GetFile("chara/xls/charamake/human.cmp");
			if (file == null)
			{
				Plugin.Log.Warning("[EchoGlam] human.cmp is missing; colour swatches are unavailable.", Array.Empty<object>());
			}
			else if (file.Data.Length != 186752)
			{
				Plugin.Log.Error($"[EchoGlam] human.cmp is {file.Data.Length} bytes, expected {186752}. " + "The colour tables have changed shape; swatches stay off and the editor falls back to palette numbers.", Array.Empty<object>());
			}
			else
			{
				data = file.Data;
				Ready = true;
				Plugin.Log.Information("[EchoGlam] Colour palettes loaded from human.cmp.", Array.Empty<object>());
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.Error(ex, "[EchoGlam] Could not read human.cmp", Array.Empty<object>());
		}
	}

	public static IReadOnlyList<(byte Value, Vector4 Colour)> For(CustomizeIndex index, byte tribe, byte sex)
	{
		if (!Ready || data == null)
		{
			return Array.Empty<(byte, Vector4)>();
		}
		switch (index)
		{
		case CustomizeIndex.EyeColourRight:
		case CustomizeIndex.EyeColourLeft:
			return Full(9216);
		case CustomizeIndex.HighlightsColour:
			return Full(10240);
		case CustomizeIndex.FacialFeatureColour:
			return Full(12288);
		case CustomizeIndex.SkinColour:
			return Full(ClanOffset(tribe, sex) + 3072);
		case CustomizeIndex.HairColour:
			return Full(ClanOffset(tribe, sex) + 4096);
		case CustomizeIndex.LipColour:
			return Toned(2048, 4096);
		case CustomizeIndex.FacepaintColour:
			return Toned(2560, 4608);
		default:
			return new List<(byte, Vector4)>();
		}
	}

	private static int ClanOffset(byte tribe, byte sex)
	{
		int index = Math.Clamp(Math.Max(0, tribe - 1) * 2 + ((sex == 1) ? 1 : 0), 0, 31);
		return 18432 + index * 5120;
	}

	private static List<(byte, Vector4)> Full(int byteOffset)
	{
		List<(byte, Vector4)> list = new List<(byte, Vector4)>(192);
		for (int i = 0; i < 192; i++)
		{
			list.Add(((byte)i, Read(byteOffset + i * 4)));
		}
		return list;
	}

	private static List<(byte, Vector4)> Toned(int darkOffset, int lightOffset)
	{
		List<(byte, Vector4)> list = new List<(byte, Vector4)>(192);
		for (int i = 0; i < 96; i++)
		{
			list.Add(((byte)i, Read(darkOffset + i * 4)));
		}
		for (int j = 0; j < 96; j++)
		{
			list.Add(((byte)(128 + j), Read(lightOffset + j * 4)));
		}
		return list;
	}

	private static Vector4 Read(int offset)
	{
		if (data == null || offset + 3 >= data.Length)
		{
			return new Vector4(0f, 0f, 0f, 1f);
		}
		return new Vector4((float)(int)data[offset] / 255f, (float)(int)data[offset + 1] / 255f, (float)(int)data[offset + 2] / 255f, 1f);
	}
}
