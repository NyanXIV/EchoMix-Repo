using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Textures.TextureWraps;
using EchoSim.Game;

namespace EchoSim.UI.Controls;

public static class EchoCombo
{
	private const float Rounding = 6f;

	private static int pushedStyles;

	private static int pushedColours;

	public static bool Begin(string id, string preview, float width = 0f, string? tooltip = null)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0202: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_023d: Unknown result type (might be due to invalid IL or missing references)
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		float height = ImGui.GetFrameHeight();
		Vector2 size = new Vector2((width > 0f) ? width : ImGui.GetContentRegionAvail().X, height);
		string popupId = id + "_popup";
		bool wasOpen = ImGui.IsPopupOpen(ImU8String.op_Implicit(popupId), (ImGuiPopupFlags)0);
		bool clicked = ImGui.InvisibleButton(ImU8String.op_Implicit(id), size, (ImGuiButtonFlags)0);
		bool hovered = ImGui.IsItemHovered();
		if (hovered && !string.IsNullOrEmpty(tooltip))
		{
			ImGui.SetTooltip(ImU8String.op_Implicit(tooltip));
		}
		Vector2 min = cursorScreenPos;
		Vector2 max = cursorScreenPos + size;
		Vector4 body = (wasOpen ? Theme.Tinted(0.16f) : (hovered ? Theme.Tinted(0.11f) : Theme.Tinted(0.05f)));
		((ImDrawListPtr)(ref drawList)).AddRectFilled(min, max, ImGui.GetColorU32(body), 6f);
		float ringAlpha = (wasOpen ? 1f : (hovered ? 0.8f : 0.45f));
		Vector2 vector = min;
		Vector2 vector2 = max;
		Vector4 accent = Theme.Accent;
		accent.W = ringAlpha;
		((ImDrawListPtr)(ref drawList)).AddRect(vector, vector2, ImGui.GetColorU32(accent), 6f, (ImDrawFlags)0, 1.3f);
		float padX = UiHelpers.S(10f);
		float chevronBox = UiHelpers.S(22f);
		Vector4 textClip = new Vector4(min.X + padX, min.Y, max.X - chevronBox, max.Y);
		((ImDrawListPtr)(ref drawList)).PushClipRect(new Vector2(textClip.X, textClip.Y), new Vector2(textClip.Z, textClip.W), true);
		((ImDrawListPtr)(ref drawList)).AddText(new Vector2(min.X + padX, min.Y + (height - ImGui.GetTextLineHeight()) / 2f), ImGui.GetColorU32(string.IsNullOrEmpty(preview) ? Theme.TextDisabled : Theme.Text), ImU8String.op_Implicit(string.IsNullOrEmpty(preview) ? "-" : preview));
		((ImDrawListPtr)(ref drawList)).PopClipRect();
		UiHelpers.DrawTrendArrow(centre: new Vector2(max.X - chevronBox / 2f, min.Y + height / 2f), drawList: drawList, width: UiHelpers.S(9f), height: UiHelpers.S(6f), up: wasOpen, colour: (hovered || wasOpen) ? Theme.Accent : Theme.TextDim);
		if (clicked)
		{
			ImGui.OpenPopup(ImU8String.op_Implicit(popupId), (ImGuiPopupFlags)0);
		}
		ImGui.SetNextWindowPos(new Vector2(min.X, max.Y + 4f));
		ImGui.SetNextWindowSizeConstraints(new Vector2(size.X, 0f), new Vector2(MathF.Max(size.X, UiHelpers.S(560f)), UiHelpers.S(420f)));
		ImGui.PushStyleVar((ImGuiStyleVar)1, new Vector2(4f, 6f));
		ImGui.PushStyleVar((ImGuiStyleVar)2, 6f);
		ImGui.PushStyleVar((ImGuiStyleVar)9, 1.3f);
		ImGui.PushStyleColor((ImGuiCol)4, Theme.Background);
		accent = Theme.Accent;
		accent.W = 0.7f;
		ImGui.PushStyleColor((ImGuiCol)5, accent);
		if (ImGui.BeginPopup(ImU8String.op_Implicit(popupId), (ImGuiWindowFlags)0))
		{
			pushedStyles = 3;
			pushedColours = 2;
			return true;
		}
		ImGui.PopStyleColor(2);
		ImGui.PopStyleVar(3);
		return false;
	}

	public static void End()
	{
		ImGui.EndPopup();
		ImGui.PopStyleColor(pushedColours);
		ImGui.PopStyleVar(pushedStyles);
		pushedStyles = 0;
		pushedColours = 0;
	}

	public static bool Item(string label, bool selected, uint iconId = 0u)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_0177: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fd: Unknown result type (might be due to invalid IL or missing references)
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		Vector2 pos = ImGui.GetCursorScreenPos();
		IDalamudTextureWrap icon = ((iconId != 0) ? GameData.Icon(iconId) : null);
		float iconSize = ((icon != null) ? (ImGui.GetTextLineHeight() + 4f) : 0f);
		float height = MathF.Max(ImGui.GetTextLineHeight() + 8f, iconSize + 4f);
		float needed = 10f + ((icon != null) ? (iconSize + 7f) : 0f) + ImGui.CalcTextSize(ImU8String.op_Implicit(label), false, -1f).X + 10f;
		float width = MathF.Max(ImGui.GetContentRegionAvail().X, needed);
		ImU8String val = default(ImU8String);
		((ImU8String)(ref val))._002Ector(7, 1);
		((ImU8String)(ref val)).AppendLiteral("##item_");
		((ImU8String)(ref val)).AppendFormatted<string>(label);
		bool num = ImGui.InvisibleButton(val, new Vector2(width, height), (ImGuiButtonFlags)0);
		bool hovered = ImGui.IsItemHovered();
		if (hovered || selected)
		{
			Vector2 vector = pos;
			Vector2 vector2 = pos + new Vector2(width, height);
			Vector4 accent = Theme.Accent;
			accent.W = (hovered ? 0.18f : 0.1f);
			((ImDrawListPtr)(ref drawList)).AddRectFilled(vector, vector2, ImGui.GetColorU32(accent), 4f);
		}
		if (selected)
		{
			((ImDrawListPtr)(ref drawList)).AddRectFilled(new Vector2(pos.X + 1f, pos.Y + 3f), new Vector2(pos.X + 3.5f, pos.Y + height - 3f), ImGui.GetColorU32(Theme.Accent), 2f);
		}
		float textX = pos.X + 10f;
		if (icon != null)
		{
			((ImDrawListPtr)(ref drawList)).AddImage(icon.Handle, new Vector2(textX, pos.Y + (height - iconSize) / 2f), new Vector2(textX + iconSize, pos.Y + (height + iconSize) / 2f));
			textX += iconSize + 7f;
		}
		((ImDrawListPtr)(ref drawList)).AddText(new Vector2(textX, pos.Y + (height - ImGui.GetTextLineHeight()) / 2f), ImGui.GetColorU32(selected ? Theme.Accent : (hovered ? Theme.Text : Theme.TextDim)), ImU8String.op_Implicit(label));
		if (num)
		{
			ImGui.CloseCurrentPopup();
		}
		return num;
	}
}
