using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace EchoMix.Plugin.UI;

public static class UiHelpers
{
	private const float IconDrawScale = 0.82f;

	private static readonly Dictionary<FontAwesomeIcon, Vector2> IconCenterNudge = new Dictionary<FontAwesomeIcon, Vector2>
	{
		[(FontAwesomeIcon)61543] = new Vector2(0.7f, 0f),
		[(FontAwesomeIcon)61444] = new Vector2(0.44f, 0.5f),
		[(FontAwesomeIcon)61683] = new Vector2(0.8f, 0f)
	};

	public static float WindowSizeCompensation
	{
		get
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			//IL_0005: Unknown result type (might be due to invalid IL or missing references)
			try
			{
				ImGuiIOPtr iO = ImGui.GetIO();
				float globalScale = ((ImGuiIOPtr)(ref iO)).FontGlobalScale;
				return (globalScale > 0f) ? (1f / globalScale) : 1f;
			}
			catch
			{
				return 1f;
			}
		}
	}

	public static float Lerp(float current, float target, float speed, float deltaTime)
	{
		float t = 1f - MathF.Exp((0f - speed) * deltaTime);
		return current + (target - current) * t;
	}

	public static void DrawScaledIcon(ImDrawListPtr drawList, FontAwesomeIcon icon, Vector2 center, uint color)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		DrawScaledIcon(drawList, icon, center, color, ImGui.GetFontSize() * 0.82f);
	}

	public static void DrawScaledIcon(ImDrawListPtr drawList, FontAwesomeIcon icon, Vector2 center, uint color, float drawFontSize)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_010d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		string glyph = FontAwesomeExtensions.ToIconString(icon);
		ImFontPtr font = ImGui.GetFont();
		Vector2 iconNudge;
		Vector2 nudge = (IconCenterNudge.TryGetValue(icon, out iconNudge) ? iconNudge : Vector2.Zero);
		ImFontGlyphPtr glyphInfo = ImGui.FindGlyph(font, (ushort)glyph[0]);
		if (!((ImFontGlyphPtr)(ref glyphInfo)).IsNull && ((ImFontPtr)(ref font)).FontSize > 0f)
		{
			float inkScale = drawFontSize / ((ImFontPtr)(ref font)).FontSize;
			Vector2 vector = new Vector2(((ImFontGlyphPtr)(ref glyphInfo)).X0, ((ImFontGlyphPtr)(ref glyphInfo)).Y0) * inkScale;
			Vector2 inkMax = new Vector2(((ImFontGlyphPtr)(ref glyphInfo)).X1, ((ImFontGlyphPtr)(ref glyphInfo)).Y1) * inkScale;
			Vector2 inkCenter = (vector + inkMax) / 2f;
			((ImDrawListPtr)(ref drawList)).AddText(font, drawFontSize, center - inkCenter + nudge, color, ImU8String.op_Implicit(glyph), 0f);
		}
		else
		{
			Vector2 scaledSize = ImGui.CalcTextSize(ImU8String.op_Implicit(glyph), false, -1f) * (drawFontSize / ImGui.GetFontSize());
			((ImDrawListPtr)(ref drawList)).AddText(font, drawFontSize, center - scaledSize / 2f + nudge, color, ImU8String.op_Implicit(glyph), 0f);
		}
	}

	public static string TruncateToWidth(string text, float maxWidth)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		if (ImGui.CalcTextSize(ImU8String.op_Implicit(text), false, -1f).X <= maxWidth)
		{
			return text;
		}
		int lo = 0;
		int hi = text.Length;
		while (lo < hi)
		{
			int mid = (lo + hi + 1) / 2;
			if (ImGui.CalcTextSize(ImU8String.op_Implicit(text.Substring(0, mid) + "..."), false, -1f).X <= maxWidth)
			{
				lo = mid;
			}
			else
			{
				hi = mid - 1;
			}
		}
		if (lo > 0)
		{
			return text.Substring(0, lo) + "...";
		}
		return "...";
	}
}
