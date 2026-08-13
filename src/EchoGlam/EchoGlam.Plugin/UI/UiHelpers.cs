using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.ManagedFontAtlas;

namespace EchoGlam.UI;

public static class UiHelpers
{
	public const float IconDrawScale = 0.82f;

	private const float BaseFontSize = 17f;

	public static float Scale { get; private set; } = 1f;

	public static float WordmarkTracking => 6f * Scale;

	public static float Lerp(float current, float target, float speed, float deltaTime)
	{
		float t = 1f - MathF.Exp((0f - speed) * deltaTime);
		return current + (target - current) * t;
	}

	public static void DrawScaledIcon(ImDrawListPtr drawList, FontAwesomeIcon icon, Vector2 center, uint color)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		string glyph = FontAwesomeExtensions.ToIconString(icon);
		ImFontPtr font = ImGui.GetFont();
		float drawFontSize = ImGui.GetFontSize() * 0.82f;
		ImFontGlyphPtr glyphInfo = ImGui.FindGlyph(font, (ushort)glyph[0]);
		if (!((ImFontGlyphPtr)(ref glyphInfo)).IsNull && ((ImFontPtr)(ref font)).FontSize > 0f)
		{
			float inkScale = drawFontSize / ((ImFontPtr)(ref font)).FontSize;
			Vector2 inkMin = new Vector2(((ImFontGlyphPtr)(ref glyphInfo)).X0, ((ImFontGlyphPtr)(ref glyphInfo)).Y0) * inkScale;
			Vector2 inkMax = new Vector2(((ImFontGlyphPtr)(ref glyphInfo)).X1, ((ImFontGlyphPtr)(ref glyphInfo)).Y1) * inkScale;
			((ImDrawListPtr)(ref drawList)).AddText(font, drawFontSize, center - (inkMin + inkMax) / 2f, color, ImU8String.op_Implicit(glyph), 0f);
		}
		else
		{
			Vector2 scaledSize = ImGui.CalcTextSize(ImU8String.op_Implicit(glyph), false, -1f) * 0.82f;
			((ImDrawListPtr)(ref drawList)).AddText(font, drawFontSize, center - scaledSize / 2f, color, ImU8String.op_Implicit(glyph), 0f);
		}
	}

	public static void SampleScale()
	{
		float fontSize = ImGui.GetFontSize();
		Scale = ((fontSize > 0f) ? Math.Clamp(fontSize / 17f, 1f, 3f) : 1f);
	}

	public static string Truncate(string text, float maxWidth)
	{
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		if (maxWidth <= 0f || ImGui.CalcTextSize(ImU8String.op_Implicit(text), false, -1f).X <= maxWidth)
		{
			return text;
		}
		string trimmed = text;
		ImU8String val = default(ImU8String);
		while (trimmed.Length > 1)
		{
			((ImU8String)(ref val))._002Ector(3, 1);
			((ImU8String)(ref val)).AppendFormatted<string>(trimmed);
			((ImU8String)(ref val)).AppendLiteral("...");
			if (!(ImGui.CalcTextSize(val, false, -1f).X > maxWidth))
			{
				break;
			}
			string text2 = trimmed;
			trimmed = text2.Substring(0, text2.Length - 1);
		}
		return trimmed + "...";
	}

	public static void DrawSwatch(ImDrawListPtr drawList, Vector2 min, float size, Vector4 colour, Vector4? ring = null)
	{
		float scale = Scale;
		Vector2 max = min + new Vector2(size, size);
		float rounding = size * 0.3f;
		float inset = MathF.Max(1.5f, size * 0.14f);
		((ImDrawListPtr)(ref drawList)).AddRectFilled(min, max, ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.55f)), rounding);
		((ImDrawListPtr)(ref drawList)).AddRectFilled(min + new Vector2(inset, inset), max - new Vector2(inset, inset), ImGui.GetColorU32(colour), rounding * 0.6f);
		((ImDrawListPtr)(ref drawList)).AddRect(min, max, ImGui.GetColorU32(ring ?? new Vector4(1f, 1f, 1f, 0.55f)), rounding, (ImDrawFlags)0, ((!ring.HasValue) ? 1.2f : 1.8f) * scale);
	}

	public static float DrawGlamourCounts(ImDrawListPtr drawList, IFontHandle iconFont, Vector2 origin, float width, int votes, bool voted, int favourites, bool favourited)
	{
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0102: Unknown result type (might be due to invalid IL or missing references)
		//IL_0124: Unknown result type (might be due to invalid IL or missing references)
		//IL_0183: Unknown result type (might be due to invalid IL or missing references)
		float lineHeight = ImGui.GetTextLineHeight();
		float centre = origin.Y + lineHeight / 2f;
		string voteText = votes.ToString();
		string favouriteText = favourites.ToString();
		float voteWidth = ImGui.CalcTextSize(ImU8String.op_Implicit(voteText), false, -1f).X;
		float favouriteWidth = ImGui.CalcTextSize(ImU8String.op_Implicit(favouriteText), false, -1f).X;
		float markWidth = lineHeight * 0.9f;
		float markGap = 4f * Scale;
		float pairGap = 10f * Scale;
		float used = markWidth + markGap + voteWidth + pairGap + markWidth + markGap + favouriteWidth;
		float x = origin.X + width - used;
		using (iconFont.PushSafe())
		{
			DrawScaledIcon(drawList, (FontAwesomeIcon)61444, new Vector2(x + markWidth / 2f, centre), ImGui.GetColorU32(voted ? Theme.Vote : Theme.TextDisabled));
		}
		((ImDrawListPtr)(ref drawList)).AddText(new Vector2(x + markWidth + markGap, origin.Y), ImGui.GetColorU32(Theme.TextDim), ImU8String.op_Implicit(voteText));
		float favouriteX = x + markWidth + markGap + voteWidth + pairGap;
		using (iconFont.PushSafe())
		{
			DrawScaledIcon(drawList, (FontAwesomeIcon)61445, new Vector2(favouriteX + markWidth / 2f, centre), ImGui.GetColorU32(favourited ? Theme.Favourite : Theme.TextDisabled));
		}
		((ImDrawListPtr)(ref drawList)).AddText(new Vector2(favouriteX + markWidth + markGap, origin.Y), ImGui.GetColorU32(Theme.TextDim), ImU8String.op_Implicit(favouriteText));
		return used;
	}

	public static void WrappedTooltip(string text)
	{
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		ImGui.BeginTooltip();
		ImGui.PushTextWrapPos(ImGui.GetFontSize() * 20f);
		ImGui.TextUnformatted(ImU8String.op_Implicit(text));
		ImGui.PopTextWrapPos();
		ImGui.EndTooltip();
	}

	public static Vector2 MeasureWordmark(string text)
	{
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		float tracking = WordmarkTracking;
		float width = 0f;
		for (int i = 0; i < text.Length; i++)
		{
			width += ImGui.CalcTextSize(ImU8String.op_Implicit(text[i].ToString()), false, -1f).X + tracking;
		}
		width = MathF.Max(0f, width - tracking);
		return new Vector2(width, ImGui.GetFontSize() + 7f * Scale);
	}

	public static void DrawWordmark(string text, Vector2 screenPos)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0076: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		float scale = Scale;
		float tracking = WordmarkTracking;
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		float fontSize = ImGui.GetFontSize();
		float x = screenPos.X;
		for (int i = 0; i < text.Length; i++)
		{
			string glyph = text[i].ToString();
			((ImDrawListPtr)(ref drawList)).AddText(new Vector2(x, screenPos.Y + 2f * scale), ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.45f)), ImU8String.op_Implicit(glyph));
			((ImDrawListPtr)(ref drawList)).AddText(new Vector2(x, screenPos.Y), ImGui.GetColorU32(Theme.Accent), ImU8String.op_Implicit(glyph));
			x += ImGui.CalcTextSize(ImU8String.op_Implicit(glyph), false, -1f).X + tracking;
		}
		float underlineY = screenPos.Y + fontSize + 3f * scale;
		((ImDrawListPtr)(ref drawList)).AddLine(new Vector2(screenPos.X, underlineY), new Vector2(MathF.Max(screenPos.X, x - tracking), underlineY), ImGui.GetColorU32(new Vector4(Theme.Accent.X, Theme.Accent.Y, Theme.Accent.Z, 0.7f)), 2f * scale);
	}
}
