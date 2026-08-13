using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.ManagedFontAtlas;

namespace EchoMix.Plugin.UI.Controls;

public static class PanelButton
{
	private const float Rounding = 6f;

	public static bool Draw(string id, IFontHandle? iconFont, FontAwesomeIcon? icon, string? text, Vector2 size, Vector4 accent)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_01aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0306: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0224: Unknown result type (might be due to invalid IL or missing references)
		//IL_0227: Unknown result type (might be due to invalid IL or missing references)
		//IL_0296: Unknown result type (might be due to invalid IL or missing references)
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		Vector2 pos = ImGui.GetCursorScreenPos();
		Vector2 center = pos + size / 2f;
		bool clicked = ImGui.InvisibleButton(ImU8String.op_Implicit(id), size, (ImGuiButtonFlags)0);
		bool active = ImGui.IsItemActive();
		bool hovered = ImGui.IsItemHovered();
		float pressOffset = (active ? 1.5f : 0f);
		Vector2 faceMin = pos + new Vector2(0f, pressOffset);
		Vector2 faceMax = faceMin + size;
		Vector2 faceCenter = center + new Vector2(0f, pressOffset);
		float shadowScale = (active ? 0.4f : 1f);
		for (int i = 2; i >= 1; i--)
		{
			Vector2 offset = new Vector2(0f, (float)i * 1.2f * shadowScale);
			float shadowAlpha = 0.06f * (float)i;
			((ImDrawListPtr)(ref drawList)).AddRectFilled(pos + offset, pos + size + offset, ImGui.GetColorU32(new Vector4(0f, 0f, 0f, shadowAlpha)), 6f);
		}
		Vector4 bodyColor = (active ? Theme.AccentActive : (hovered ? Theme.AccentHover : Theme.Panel));
		((ImDrawListPtr)(ref drawList)).AddRectFilled(faceMin, faceMax, ImGui.GetColorU32(bodyColor), 6f);
		float ringAlpha = ((active || hovered) ? 1f : 0.7f);
		((ImDrawListPtr)(ref drawList)).AddRect(faceMin, faceMax, ImGui.GetColorU32(new Vector4(accent.X, accent.Y, accent.Z, ringAlpha)), 6f, (ImDrawFlags)0, 1.5f);
		bool hasIcon = iconFont != null && icon.HasValue;
		bool hasText = !string.IsNullOrEmpty(text);
		if (hasIcon && hasText)
		{
			string glyph = FontAwesomeExtensions.ToIconString(icon.Value);
			Vector2 glyphSize;
			using (iconFont.PushSafe())
			{
				glyphSize = ImGui.CalcTextSize(ImU8String.op_Implicit(glyph), false, -1f);
			}
			Vector2 textSize = ImGui.CalcTextSize(ImU8String.op_Implicit(text), false, -1f);
			float totalWidth = glyphSize.X + 6f + textSize.X;
			float startX = faceCenter.X - totalWidth / 2f;
			using (iconFont.PushSafe())
			{
				UiHelpers.DrawScaledIcon(drawList, icon.Value, new Vector2(startX + glyphSize.X / 2f, faceCenter.Y), ImGui.GetColorU32(accent));
			}
			((ImDrawListPtr)(ref drawList)).AddText(new Vector2(startX + glyphSize.X + 6f, faceCenter.Y - textSize.Y / 2f), ImGui.GetColorU32(accent), ImU8String.op_Implicit(text));
		}
		else if (hasIcon)
		{
			using (iconFont.PushSafe())
			{
				UiHelpers.DrawScaledIcon(drawList, icon.Value, faceCenter, ImGui.GetColorU32(accent));
			}
		}
		else if (hasText)
		{
			Vector2 textPos = faceCenter - ImGui.CalcTextSize(ImU8String.op_Implicit(text), false, -1f) / 2f;
			((ImDrawListPtr)(ref drawList)).AddText(textPos, ImGui.GetColorU32(accent), ImU8String.op_Implicit(text));
		}
		return clicked;
	}
}
