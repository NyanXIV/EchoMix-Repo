using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.ManagedFontAtlas;

namespace EchoSim.UI.Controls;

public static class EchoButton
{
	private const float Rounding = 7f;

	public static Vector2 Measure(string? label, FontAwesomeIcon? icon, Vector2 desired)
	{
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		if (string.IsNullOrEmpty(label) && !icon.HasValue)
		{
			return desired;
		}
		float num = (string.IsNullOrEmpty(label) ? 0f : ImGui.CalcTextSize(ImU8String.op_Implicit(label), false, -1f).X);
		float iconWidth = (icon.HasValue ? (ImGui.GetFontSize() * 0.82f + UiHelpers.S(7f)) : 0f);
		ImGuiStylePtr style = ImGui.GetStyle();
		float padding = MathF.Max(((ImGuiStylePtr)(ref style)).FramePadding.X * 2f, UiHelpers.S(22f));
		float needed = num + iconWidth + padding;
		float iconRoom = (icon.HasValue ? (ImGui.GetFontSize() * 0.82f / 0.5f) : 0f);
		return new Vector2(MathF.Max(desired.X, needed), MathF.Max(desired.Y, MathF.Max(ImGui.GetFrameHeight(), iconRoom)));
	}

	public static bool Draw(string id, string? label, Vector2 size, Vector4? accentOverride = null, IFontHandle? iconFont = null, FontAwesomeIcon? icon = null, bool selected = false, bool enabled = true, string? tooltip = null)
	{
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f2: Unknown result type (might be due to invalid IL or missing references)
		size = Measure(label, icon, size);
		Vector4 accent = accentOverride ?? Theme.Accent;
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		Vector2 pos = ImGui.GetCursorScreenPos();
		bool clicked = ImGui.InvisibleButton(ImU8String.op_Implicit(id), size, (ImGuiButtonFlags)0) && enabled;
		bool active = enabled && ImGui.IsItemActive();
		bool hovered = enabled && ImGui.IsItemHovered();
		if (hovered && !string.IsNullOrEmpty(tooltip))
		{
			UiHelpers.WrappedTooltip(tooltip);
		}
		float pressOffset = (active ? 1.5f : 0f);
		Vector2 faceMin = pos + new Vector2(0f, pressOffset);
		Vector2 faceMax = faceMin + size;
		Vector2 faceCenter = faceMin + size / 2f;
		float shadowScale = (active ? 0.4f : 1f);
		for (int i = 2; i >= 1; i--)
		{
			Vector2 offset = new Vector2(0f, (float)i * 1.2f * shadowScale);
			((ImDrawListPtr)(ref drawList)).AddRectFilled(pos + offset, pos + size + offset, ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.06f * (float)i)), 7f);
		}
		bool filled = active || selected;
		Vector4 body = (filled ? accent : (hovered ? Vector4.Lerp(Theme.Panel, accent, 0.18f) : Theme.Panel));
		if (!enabled)
		{
			body = Theme.Panel;
		}
		((ImDrawListPtr)(ref drawList)).AddRectFilled(faceMin, faceMax, ImGui.GetColorU32(body), 7f);
		float ringAlpha = ((!enabled) ? 0.25f : ((active || hovered || selected) ? 1f : 0.7f));
		((ImDrawListPtr)(ref drawList)).AddRect(faceMin, faceMax, ImGui.GetColorU32(new Vector4(accent.X, accent.Y, accent.Z, ringAlpha)), 7f, (ImDrawFlags)0, 1.5f);
		Vector4 contentColor = ((!enabled) ? Theme.TextDisabled : (filled ? Theme.Background : accent));
		DrawContent(drawList, faceCenter, label, iconFont, icon, ImGui.GetColorU32(contentColor));
		return clicked;
	}

	private static void DrawContent(ImDrawListPtr drawList, Vector2 center, string? label, IFontHandle? iconFont, FontAwesomeIcon? icon, uint color)
	{
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0139: Unknown result type (might be due to invalid IL or missing references)
		//IL_015b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0114: Unknown result type (might be due to invalid IL or missing references)
		//IL_0117: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fe: Unknown result type (might be due to invalid IL or missing references)
		bool hasIcon = iconFont != null && icon.HasValue;
		bool hasText = !string.IsNullOrEmpty(label);
		if (hasIcon && hasText)
		{
			float gap = UiHelpers.S(7f);
			string glyph = FontAwesomeExtensions.ToIconString(icon.Value);
			Vector2 glyphSize;
			using (iconFont.PushSafe())
			{
				glyphSize = ImGui.CalcTextSize(ImU8String.op_Implicit(glyph), false, -1f);
			}
			float glyphWidth = glyphSize.X * 0.82f;
			Vector2 textSize = ImGui.CalcTextSize(ImU8String.op_Implicit(label), false, -1f);
			float startX = center.X - (glyphWidth + gap + textSize.X) / 2f;
			using (iconFont.PushSafe())
			{
				UiHelpers.DrawScaledIcon(drawList, icon.Value, new Vector2(startX + glyphWidth / 2f, center.Y), color);
			}
			((ImDrawListPtr)(ref drawList)).AddText(new Vector2(startX + glyphWidth + gap, center.Y - textSize.Y / 2f), color, ImU8String.op_Implicit(label));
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

	public static bool Icon(string id, IFontHandle iconFont, FontAwesomeIcon icon, float size, string? tooltip = null, bool selected = false, Vector4? accent = null)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		return Draw(id, null, new Vector2(size, size), accent, iconFont, icon, selected, enabled: true, tooltip);
	}

	public static bool BareIcon(string id, IFontHandle iconFont, FontAwesomeIcon icon, float size, string? tooltip = null, bool selected = false)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		Vector2 pos = ImGui.GetCursorScreenPos();
		bool clicked = ImGui.InvisibleButton(ImU8String.op_Implicit(id), new Vector2(size, size), (ImGuiButtonFlags)0);
		bool hovered = ImGui.IsItemHovered();
		bool num = ImGui.IsItemActive();
		if (hovered && !string.IsNullOrEmpty(tooltip))
		{
			UiHelpers.WrappedTooltip(tooltip);
		}
		Vector4 color = ((num || selected) ? Theme.Accent : (hovered ? Theme.AccentHover : Theme.TextDim));
		using (iconFont.PushSafe())
		{
			UiHelpers.DrawScaledIcon(drawList, icon, pos + new Vector2(size / 2f, size / 2f), ImGui.GetColorU32(color));
			return clicked;
		}
	}
}
