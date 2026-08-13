using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace EchoNav.UI;

public static class UiHelpers
{
	public const float IconDrawScale = 0.82f;

	private const float BaseFontSize = 17f;

	public static float Scale { get; private set; } = 1f;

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

	public static void WrappedTooltip(string text)
	{
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		ImGui.BeginTooltip();
		ImGui.PushTextWrapPos(ImGui.GetFontSize() * 20f);
		ImGui.TextUnformatted(ImU8String.op_Implicit(text));
		ImGui.PopTextWrapPos();
		ImGui.EndTooltip();
	}

	public static float DrawWordmark(string text, float startX, float rowTop, float availableWidth, float reservedRight, out float leftScreenX)
	{
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_0149: Unknown result type (might be due to invalid IL or missing references)
		//IL_016f: Unknown result type (might be due to invalid IL or missing references)
		float scale = Scale;
		float letterSpacing = 6f * scale;
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		float fontSize = ImGui.GetFontSize();
		Span<float> widths = stackalloc float[text.Length];
		float totalWidth = 0f;
		for (int i = 0; i < text.Length; i++)
		{
			widths[i] = ImGui.CalcTextSize(ImU8String.op_Implicit(text[i].ToString()), false, -1f).X;
			totalWidth += widths[i];
		}
		totalWidth += letterSpacing * (float)(text.Length - 1);
		float ideal = MathF.Max(0f, (availableWidth - totalWidth) / 2f);
		float limit = MathF.Max(0f, availableWidth - reservedRight - totalWidth);
		ImGui.SetCursorPos(new Vector2(startX + MathF.Min(ideal, limit), rowTop));
		Vector2 origin = ImGui.GetCursorScreenPos();
		float x = origin.X;
		leftScreenX = origin.X;
		for (int j = 0; j < text.Length; j++)
		{
			string ch = text[j].ToString();
			((ImDrawListPtr)(ref drawList)).AddText(new Vector2(x, origin.Y + 2f * scale), ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.45f)), ImU8String.op_Implicit(ch));
			((ImDrawListPtr)(ref drawList)).AddText(new Vector2(x, origin.Y), ImGui.GetColorU32(Theme.Accent), ImU8String.op_Implicit(ch));
			x += widths[j] + letterSpacing;
		}
		float underlineY = origin.Y + fontSize + 3f * scale;
		((ImDrawListPtr)(ref drawList)).AddLine(new Vector2(origin.X, underlineY), new Vector2(origin.X + totalWidth, underlineY), ImGui.GetColorU32(new Vector4(Theme.Accent.X, Theme.Accent.Y, Theme.Accent.Z, 0.7f)), 2f * scale);
		return fontSize + 7f * scale;
	}
}
