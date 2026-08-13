using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace EchoGlam.UI.Controls;

public static class EchoSlider
{
	private readonly record struct DragState(float TravelMin, float Travel, float GrabOffset);

	private const float TrackHeightDesign = 6f;

	private const float GrabRadiusDesign = 8f;

	private const float ActiveGrabRadiusDesign = 10f;

	private const float RowHeightDesign = 24f;

	private static readonly Dictionary<string, DragState> Drags = new Dictionary<string, DragState>();

	public static bool Draw(string id, ref float value, float min, float max, float width = 0f, string? format = null, float? resetTo = null, IReadOnlyList<float>? ticks = null)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0142: Unknown result type (might be due to invalid IL or missing references)
		//IL_0147: Unknown result type (might be due to invalid IL or missing references)
		//IL_0189: Unknown result type (might be due to invalid IL or missing references)
		//IL_018e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0566: Unknown result type (might be due to invalid IL or missing references)
		if (max <= min)
		{
			return false;
		}
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		Vector2 origin = ImGui.GetCursorScreenPos();
		float scale = UiHelpers.Scale;
		float trackHeight = 6f * scale;
		float grabRadius = 8f * scale;
		float rowHeight = 24f * scale;
		float trackWidth = ((width > 0f) ? width : ImGui.GetContentRegionAvail().X);
		ImGui.InvisibleButton(ImU8String.op_Implicit(id), new Vector2(trackWidth, rowHeight), (ImGuiButtonFlags)1);
		bool hovered = ImGui.IsItemHovered();
		bool active = ImGui.IsItemActive();
		bool changed = false;
		float centreY = origin.Y + rowHeight / 2f;
		float travelMin = origin.X + grabRadius;
		float travelMax = origin.X + trackWidth - grabRadius;
		float travel = MathF.Max(1f, travelMax - travelMin);
		ImGuiIOPtr iO;
		if (ImGui.IsItemActivated())
		{
			float grabAt = travelMin + (value - min) / (max - min) * travel;
			iO = ImGui.GetIO();
			float pressX = ((ImGuiIOPtr)(ref iO)).MousePos.X;
			bool onGrab = MathF.Abs(pressX - grabAt) <= grabRadius + 3f * scale;
			Drags[id] = new DragState(travelMin, travel, onGrab ? (pressX - grabAt) : 0f);
		}
		if (active)
		{
			DragState stored;
			DragState drag = (Drags.TryGetValue(id, out stored) ? stored : new DragState(travelMin, travel, 0f));
			iO = ImGui.GetIO();
			float t = Math.Clamp((((ImGuiIOPtr)(ref iO)).MousePos.X - drag.GrabOffset - drag.TravelMin) / drag.Travel, 0f, 1f);
			float target = min + t * (max - min);
			iO = ImGui.GetIO();
			value = (((ImGuiIOPtr)(ref iO)).KeyCtrl ? (value + (target - value) * 0.12f) : target);
			changed = true;
		}
		if (ImGui.IsItemDeactivated())
		{
			Drags.Remove(id);
		}
		if (resetTo.HasValue)
		{
			float reset = resetTo.GetValueOrDefault();
			if (ImGui.IsItemHovered() && ImGui.IsMouseDoubleClicked((ImGuiMouseButton)0))
			{
				value = reset;
				changed = true;
			}
		}
		value = Math.Clamp(value, min, max);
		float fraction = (value - min) / (max - min);
		float grabX = travelMin + fraction * travel;
		Vector2 trackMin = new Vector2(origin.X, centreY - trackHeight / 2f);
		Vector2 trackMax = new Vector2(origin.X + trackWidth, centreY + trackHeight / 2f);
		float rounding = trackHeight / 2f;
		((ImDrawListPtr)(ref drawList)).AddRectFilled(trackMin, trackMax, ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.32f)), rounding);
		((ImDrawListPtr)(ref drawList)).AddRectFilled(trackMin, new Vector2(trackMax.X, trackMin.Y + 1.5f * scale), ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.22f)), rounding);
		if (ticks != null && ticks.Count > 0)
		{
			foreach (float tick in ticks)
			{
				if (!(tick <= min) && !(tick >= max))
				{
					float tx = travelMin + (tick - min) / (max - min) * travel;
					bool lit = tick <= value;
					((ImDrawListPtr)(ref drawList)).AddRectFilled(new Vector2(tx - 0.75f * scale, centreY + rounding + 2f * scale), new Vector2(tx + 0.75f * scale, centreY + rounding + 6f * scale), ImGui.GetColorU32(lit ? new Vector4(Theme.Accent.X, Theme.Accent.Y, Theme.Accent.Z, 0.55f) : new Vector4(Theme.TextDisabled.X, Theme.TextDisabled.Y, Theme.TextDisabled.Z, 0.5f)));
				}
			}
		}
		if (fraction > 0.001f)
		{
			Vector2 fillMax = new Vector2(grabX, trackMax.Y);
			((ImDrawListPtr)(ref drawList)).AddRectFilled(trackMin, fillMax, ImGui.GetColorU32(Theme.AccentActive), rounding);
			((ImDrawListPtr)(ref drawList)).AddRectFilledMultiColor(new Vector2(trackMin.X + rounding, trackMin.Y), fillMax, ImGui.GetColorU32(Theme.AccentActive), ImGui.GetColorU32(Theme.Accent), ImGui.GetColorU32(Theme.Accent), ImGui.GetColorU32(Theme.AccentActive));
		}
		float radius = (active ? (10f * scale) : (hovered ? (grabRadius + 1f * scale) : grabRadius));
		Vector2 centre = new Vector2(grabX, centreY);
		if (hovered || active)
		{
			((ImDrawListPtr)(ref drawList)).AddCircleFilled(centre, radius + (active ? 7f : 4f) * scale, ImGui.GetColorU32(new Vector4(Theme.Accent.X, Theme.Accent.Y, Theme.Accent.Z, active ? 0.22f : 0.14f)));
		}
		((ImDrawListPtr)(ref drawList)).AddCircleFilled(centre, radius, ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.35f)));
		((ImDrawListPtr)(ref drawList)).AddCircleFilled(centre, radius - 1f * scale, ImGui.GetColorU32(Theme.Panel));
		((ImDrawListPtr)(ref drawList)).AddCircle(centre, radius - 1f * scale, ImGui.GetColorU32(Theme.Accent), 0, (active ? 2.4f : 1.8f) * scale);
		((ImDrawListPtr)(ref drawList)).AddCircleFilled(centre, radius - 4f * scale, ImGui.GetColorU32((active || hovered) ? Theme.AccentHover : Theme.Accent));
		if (active && format != null)
		{
			DrawBubble(drawList, centre, radius, string.Format(format, value), scale);
		}
		return changed;
	}

	private static void DrawBubble(ImDrawListPtr drawList, Vector2 grabCentre, float radius, string text, float scale)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0123: Unknown result type (might be due to invalid IL or missing references)
		Vector2 vector = ImGui.CalcTextSize(ImU8String.op_Implicit(text), false, -1f);
		Vector2 padding = new Vector2(7f, 3f) * scale;
		Vector2 size = vector + padding * 2f;
		Vector2 min = new Vector2(grabCentre.X - size.X / 2f, grabCentre.Y - radius - size.Y - 7f * scale);
		Vector2 max = min + size;
		((ImDrawListPtr)(ref drawList)).AddRectFilled(min + new Vector2(0f, 1.5f * scale), max + new Vector2(0f, 1.5f * scale), ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.35f)), 5f * scale);
		((ImDrawListPtr)(ref drawList)).AddRectFilled(min, max, ImGui.GetColorU32(Theme.Background), 5f * scale);
		((ImDrawListPtr)(ref drawList)).AddRect(min, max, ImGui.GetColorU32(Theme.Accent), 5f * scale, (ImDrawFlags)0, 1.2f * scale);
		((ImDrawListPtr)(ref drawList)).AddText(min + padding, ImGui.GetColorU32(Theme.Text), ImU8String.op_Implicit(text));
	}

	public static bool DrawInt(string id, ref int value, int min, int max, float width = 0f, string? format = null, int? resetTo = null, IReadOnlyList<float>? ticks = null)
	{
		float asFloat = value;
		if (!Draw(id, ref asFloat, min, max, width, format, resetTo, ticks))
		{
			return false;
		}
		int rounded = (int)MathF.Round(asFloat);
		if (rounded == value)
		{
			return false;
		}
		value = rounded;
		return true;
	}
}
