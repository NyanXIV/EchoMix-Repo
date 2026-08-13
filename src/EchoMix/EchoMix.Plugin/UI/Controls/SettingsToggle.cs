using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace EchoMix.Plugin.UI.Controls;

public static class SettingsToggle
{
	private const float Width = 34f;

	private const float Height = 18f;

	private const float LabelGap = 9f;

	private const float Speed = 20f;

	private static readonly Dictionary<string, float> Positions = new Dictionary<string, float>();

	public static bool Draw(string id, string label, ref bool value, string? tooltip = null)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_016a: Unknown result type (might be due to invalid IL or missing references)
		//IL_016f: Unknown result type (might be due to invalid IL or missing references)
		//IL_038b: Unknown result type (might be due to invalid IL or missing references)
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		Vector2 origin = ImGui.GetCursorScreenPos();
		Vector2 labelSize = ImGui.CalcTextSize(ImU8String.op_Implicit(label), false, -1f);
		float rowHeight = MathF.Max(18f, labelSize.Y);
		float totalWidth = 43f + labelSize.X;
		bool num = ImGui.InvisibleButton(ImU8String.op_Implicit(id), new Vector2(totalWidth, rowHeight), (ImGuiButtonFlags)0);
		bool hovered = ImGui.IsItemHovered();
		if (num)
		{
			value = !value;
		}
		if (hovered && !string.IsNullOrEmpty(tooltip))
		{
			ImGui.BeginTooltip();
			ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + 280f);
			ImGui.TextUnformatted(ImU8String.op_Implicit(tooltip));
			ImGui.PopTextWrapPos();
			Vector2 tooltipMin = ImGui.GetWindowPos();
			Vector2 tooltipMax = tooltipMin + ImGui.GetWindowSize();
			ImDrawListPtr tooltipDrawList = ImGui.GetWindowDrawList();
			((ImDrawListPtr)(ref tooltipDrawList)).PushClipRect(tooltipMin - new Vector2(1.5f, 1.5f), tooltipMax + new Vector2(1.5f, 1.5f), false);
			((ImDrawListPtr)(ref tooltipDrawList)).AddRect(tooltipMin, tooltipMax, ImGui.GetColorU32(new Vector4(Theme.NeutralAccent.X, Theme.NeutralAccent.Y, Theme.NeutralAccent.Z, 0.9f)), 6f, (ImDrawFlags)0, 1.5f);
			((ImDrawListPtr)(ref tooltipDrawList)).PopClipRect();
			ImGui.EndTooltip();
		}
		float target = (value ? 1f : 0f);
		float position = (Positions.TryGetValue(id, out var stored) ? stored : target);
		float current = position;
		ImGuiIOPtr iO = ImGui.GetIO();
		position = UiHelpers.Lerp(current, target, 20f, ((ImGuiIOPtr)(ref iO)).DeltaTime);
		Positions[id] = position;
		Vector2 trackMin = new Vector2(origin.X, origin.Y + (rowHeight - 18f) / 2f);
		Vector2 trackMax = trackMin + new Vector2(34f, 18f);
		float rounding = 9f;
		Vector4 value2 = new Vector4(0f, 0f, 0f, 0.34f);
		Vector4 on = Theme.NeutralAccent;
		Vector4 track = Vector4.Lerp(value2, on, position);
		if (hovered)
		{
			track = Vector4.Lerp(track, Vector4.One, 0.08f);
		}
		((ImDrawListPtr)(ref drawList)).AddRectFilled(trackMin, trackMax, ImGui.GetColorU32(track), rounding);
		Vector4 ring = Vector4.Lerp(new Vector4(Theme.Border.X, Theme.Border.Y, Theme.Border.Z, 0.7f), on, position);
		((ImDrawListPtr)(ref drawList)).AddRect(trackMin, trackMax, ImGui.GetColorU32(ring), rounding, (ImDrawFlags)0, 1.2f);
		float knobRadius = 6.5f;
		float knobX = trackMin.X + knobRadius + 2.5f + position * (34f - 2f * (knobRadius + 2.5f));
		Vector2 knobCentre = new Vector2(knobX, trackMin.Y + 9f);
		((ImDrawListPtr)(ref drawList)).AddCircleFilled(knobCentre + new Vector2(0f, 1f), knobRadius, ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.3f)));
		Vector4 textDim = new Vector4(Theme.Text.X, Theme.Text.Y, Theme.Text.Z, 0.5f);
		Vector4 knob = Vector4.Lerp(textDim, Theme.Background, position);
		((ImDrawListPtr)(ref drawList)).AddCircleFilled(knobCentre, knobRadius, ImGui.GetColorU32(knob));
		Vector4 labelColour = (value ? Theme.Text : textDim);
		((ImDrawListPtr)(ref drawList)).AddText(new Vector2(trackMax.X + 9f, origin.Y + (rowHeight - labelSize.Y) / 2f), ImGui.GetColorU32(hovered ? Theme.Text : labelColour), ImU8String.op_Implicit(label));
		return num;
	}
}
