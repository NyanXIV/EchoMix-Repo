using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.ManagedFontAtlas;

namespace EchoGlam.UI.Controls;

public static class EchoButton
{
	private const float RoundingDesign = 7f;

	private static Vector2 Padding => new Vector2(14f, 4f) * UiHelpers.Scale;

	private static float IconGap => 7f * UiHelpers.Scale;

	public static Vector2 ContentSize(string? label, IFontHandle? iconFont = null, FontAwesomeIcon? icon = null)
	{
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		Vector2 content = Vector2.Zero;
		if (iconFont != null && icon.HasValue)
		{
			using (iconFont.PushSafe())
			{
				content = ImGui.CalcTextSize(ImU8String.op_Implicit(FontAwesomeExtensions.ToIconString(icon.Value)), false, -1f) * 0.82f;
			}
		}
		if (!string.IsNullOrEmpty(label))
		{
			Vector2 text = ImGui.CalcTextSize(ImU8String.op_Implicit(label), false, -1f);
			content = new Vector2(content.X + text.X + ((content.X > 0f) ? IconGap : 0f), MathF.Max(content.Y, text.Y));
		}
		return content + Padding * 2f;
	}

	public static bool Draw(string id, string? label, Vector2 size, Vector4? accentOverride = null, IFontHandle? iconFont = null, FontAwesomeIcon? icon = null, bool selected = false, bool enabled = true, string? tooltip = null)
	{
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_0206: Unknown result type (might be due to invalid IL or missing references)
		Vector4 accent = accentOverride ?? Theme.Accent;
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		Vector2 pos = ImGui.GetCursorScreenPos();
		float scale = UiHelpers.Scale;
		float rounding = 7f * scale;
		size = Vector2.Max(size, ContentSize(label, iconFont, icon));
		bool clicked = ImGui.InvisibleButton(ImU8String.op_Implicit(id), size, (ImGuiButtonFlags)1) && enabled;
		bool active = enabled && ImGui.IsItemActive();
		bool hovered = enabled && ImGui.IsItemHovered();
		if (hovered && !string.IsNullOrEmpty(tooltip))
		{
			UiHelpers.WrappedTooltip(tooltip);
		}
		float pressOffset = (active ? (1.5f * scale) : 0f);
		Vector2 faceMin = pos + new Vector2(0f, pressOffset);
		Vector2 faceMax = faceMin + size;
		Vector2 faceCenter = faceMin + size / 2f;
		float shadowScale = (active ? 0.4f : 1f);
		for (int i = 2; i >= 1; i--)
		{
			Vector2 offset = new Vector2(0f, (float)i * 1.2f * scale * shadowScale);
			((ImDrawListPtr)(ref drawList)).AddRectFilled(pos + offset, pos + size + offset, ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.06f * (float)i)), rounding);
		}
		bool filled = active || selected;
		Vector4 body = (filled ? accent : (hovered ? Vector4.Lerp(Theme.Panel, accent, 0.18f) : Theme.Panel));
		if (!enabled)
		{
			body = Theme.Panel;
		}
		((ImDrawListPtr)(ref drawList)).AddRectFilled(faceMin, faceMax, ImGui.GetColorU32(body), rounding);
		float ringAlpha = ((!enabled) ? 0.25f : ((active || hovered || selected) ? 1f : 0.7f));
		((ImDrawListPtr)(ref drawList)).AddRect(faceMin, faceMax, ImGui.GetColorU32(new Vector4(accent.X, accent.Y, accent.Z, ringAlpha)), rounding, (ImDrawFlags)0, 1.5f * scale);
		Vector4 contentColor = ((!enabled) ? Theme.TextDisabled : (filled ? Theme.Background : accent));
		DrawContent(drawList, faceCenter, label, iconFont, icon, ImGui.GetColorU32(contentColor));
		return clicked;
	}

	public static bool RightClicked()
	{
		return ImGui.IsItemClicked((ImGuiMouseButton)1);
	}

	private static void DrawContent(ImDrawListPtr drawList, Vector2 center, string? label, IFontHandle? iconFont, FontAwesomeIcon? icon, uint color)
	{
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0134: Unknown result type (might be due to invalid IL or missing references)
		//IL_0156: Unknown result type (might be due to invalid IL or missing references)
		//IL_010f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0112: Unknown result type (might be due to invalid IL or missing references)
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f9: Unknown result type (might be due to invalid IL or missing references)
		bool hasIcon = iconFont != null && icon.HasValue;
		bool hasText = !string.IsNullOrEmpty(label);
		if (hasIcon && hasText)
		{
			float gap = IconGap;
			string glyph = FontAwesomeExtensions.ToIconString(icon.Value);
			Vector2 glyphSize;
			using (iconFont.PushSafe())
			{
				glyphSize = ImGui.CalcTextSize(ImU8String.op_Implicit(glyph), false, -1f);
			}
			float drawnWidth = glyphSize.X * 0.82f;
			Vector2 textSize = ImGui.CalcTextSize(ImU8String.op_Implicit(label), false, -1f);
			float startX = center.X - (drawnWidth + gap + textSize.X) / 2f;
			using (iconFont.PushSafe())
			{
				UiHelpers.DrawScaledIcon(drawList, icon.Value, new Vector2(startX + drawnWidth / 2f, center.Y), color);
			}
			((ImDrawListPtr)(ref drawList)).AddText(new Vector2(startX + drawnWidth + gap, center.Y - textSize.Y / 2f), color, ImU8String.op_Implicit(label));
			return;
		}
		if (hasIcon)
		{
			using (iconFont.PushSafe())
			{
				UiHelpers.DrawScaledIcon(drawList, icon.Value, center, color);
				return;
			}
		}
		if (hasText)
		{
			((ImDrawListPtr)(ref drawList)).AddText(center - ImGui.CalcTextSize(ImU8String.op_Implicit(label), false, -1f) / 2f, color, ImU8String.op_Implicit(label));
		}
	}

	public static bool BareIcon(string id, IFontHandle iconFont, FontAwesomeIcon icon, float size, string? tooltip = null, bool selected = false, Vector4? colourOverride = null)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		Vector2 pos = ImGui.GetCursorScreenPos();
		bool clicked = ImGui.InvisibleButton(ImU8String.op_Implicit(id), new Vector2(size, size), (ImGuiButtonFlags)1);
		bool hovered = ImGui.IsItemHovered();
		bool active = ImGui.IsItemActive();
		if (hovered && !string.IsNullOrEmpty(tooltip))
		{
			UiHelpers.WrappedTooltip(tooltip);
		}
		Vector4 obj;
		if (!colourOverride.HasValue)
		{
			obj = ((active || selected) ? Theme.Accent : (hovered ? Theme.AccentHover : Theme.TextDim));
		}
		else
		{
			Vector4 fixedColour = colourOverride.GetValueOrDefault();
			obj = ((hovered || active) ? Vector4.Lerp(fixedColour, Vector4.One, 0.25f) : fixedColour);
		}
		Vector4 color = obj;
		using (iconFont.PushSafe())
		{
			UiHelpers.DrawScaledIcon(drawList, icon, pos + new Vector2(size / 2f, size / 2f), ImGui.GetColorU32(color));
			return clicked;
		}
	}
}
