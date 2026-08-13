using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace EchoMix.Plugin.UI.Controls;

public static class SettingsSlider
{
	private readonly record struct DragState(float TravelMin, float Travel, float GrabOffset);

	private const float TrackHeight = 6f;

	private const float GrabRadius = 8f;

	private const float ActiveGrabRadius = 10f;

	private const float RowHeight = 24f;

	private static readonly Dictionary<string, DragState> Drags = new Dictionary<string, DragState>();

	public static bool Draw(string id, ref float value, float min, float max, float width = 0f, string? format = null, float? resetTo = null, IReadOnlyList<float>? ticks = null)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_011f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0124: Unknown result type (might be due to invalid IL or missing references)
		//IL_0166: Unknown result type (might be due to invalid IL or missing references)
		//IL_016b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0525: Unknown result type (might be due to invalid IL or missing references)
		if (max <= min)
		{
			return false;
		}
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		Vector2 origin = ImGui.GetCursorScreenPos();
		float trackWidth = ((width > 0f) ? width : ImGui.GetContentRegionAvail().X);
		ImGui.InvisibleButton(ImU8String.op_Implicit(id), new Vector2(trackWidth, 24f), (ImGuiButtonFlags)0);
		bool hovered = ImGui.IsItemHovered();
		bool active = ImGui.IsItemActive();
		bool changed = false;
		float centreY = origin.Y + 12f;
		float travelMin = origin.X + 8f;
		float travelMax = origin.X + trackWidth - 8f;
		float travel = MathF.Max(1f, travelMax - travelMin);
		ImGuiIOPtr iO;
		if (ImGui.IsItemActivated())
		{
			float grabAt = travelMin + (value - min) / (max - min) * travel;
			iO = ImGui.GetIO();
			float pressX = ((ImGuiIOPtr)(ref iO)).MousePos.X;
			bool onGrab = MathF.Abs(pressX - grabAt) <= 11f;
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
		Vector2 trackMin = new Vector2(origin.X, centreY - 3f);
		Vector2 trackMax = new Vector2(origin.X + trackWidth, centreY + 3f);
		float rounding = 3f;
		((ImDrawListPtr)(ref drawList)).AddRectFilled(trackMin, trackMax, ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.32f)), rounding);
		((ImDrawListPtr)(ref drawList)).AddRectFilled(trackMin, new Vector2(trackMax.X, trackMin.Y + 1.5f), ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.22f)), rounding);
		if (ticks != null && ticks.Count > 0)
		{
			Vector4 unlitTick = new Vector4(Theme.Text.X, Theme.Text.Y, Theme.Text.Z, 0.35f);
			foreach (float tick in ticks)
			{
				if (!(tick <= min) && !(tick >= max))
				{
					float tx = travelMin + (tick - min) / (max - min) * travel;
					bool lit = tick <= value;
					((ImDrawListPtr)(ref drawList)).AddRectFilled(new Vector2(tx - 0.75f, centreY + rounding + 2f), new Vector2(tx + 0.75f, centreY + rounding + 6f), ImGui.GetColorU32(lit ? new Vector4(Theme.NeutralAccent.X, Theme.NeutralAccent.Y, Theme.NeutralAccent.Z, 0.55f) : unlitTick));
				}
			}
		}
		if (fraction > 0.001f)
		{
			Vector2 fillMax = new Vector2(grabX, trackMax.Y);
			((ImDrawListPtr)(ref drawList)).AddRectFilled(trackMin, fillMax, ImGui.GetColorU32(Theme.NeutralAccentActive), rounding);
			((ImDrawListPtr)(ref drawList)).AddRectFilledMultiColor(new Vector2(trackMin.X + rounding, trackMin.Y), fillMax, ImGui.GetColorU32(Theme.NeutralAccentActive), ImGui.GetColorU32(Theme.NeutralAccent), ImGui.GetColorU32(Theme.NeutralAccent), ImGui.GetColorU32(Theme.NeutralAccentActive));
		}
		float radius = (active ? 10f : (hovered ? 9f : 8f));
		Vector2 centre = new Vector2(grabX, centreY);
		if (hovered || active)
		{
			((ImDrawListPtr)(ref drawList)).AddCircleFilled(centre, radius + (active ? 7f : 4f), ImGui.GetColorU32(new Vector4(Theme.NeutralAccent.X, Theme.NeutralAccent.Y, Theme.NeutralAccent.Z, active ? 0.22f : 0.14f)));
		}
		((ImDrawListPtr)(ref drawList)).AddCircleFilled(centre, radius, ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.35f)));
		((ImDrawListPtr)(ref drawList)).AddCircleFilled(centre, radius - 1f, ImGui.GetColorU32(Theme.Panel));
		((ImDrawListPtr)(ref drawList)).AddCircle(centre, radius - 1f, ImGui.GetColorU32(Theme.NeutralAccent), 0, active ? 2.4f : 1.8f);
		((ImDrawListPtr)(ref drawList)).AddCircleFilled(centre, radius - 4f, ImGui.GetColorU32((active || hovered) ? Theme.NeutralAccentHover : Theme.NeutralAccent));
		if (active && format != null)
		{
			DrawBubble(drawList, centre, radius, string.Format(format, value));
		}
		return changed;
	}

	private static void DrawBubble(ImDrawListPtr drawList, Vector2 grabCentre, float radius, string text)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0108: Unknown result type (might be due to invalid IL or missing references)
		Vector2 vector = ImGui.CalcTextSize(ImU8String.op_Implicit(text), false, -1f);
		Vector2 padding = new Vector2(7f, 3f);
		Vector2 size = vector + padding * 2f;
		Vector2 min = new Vector2(grabCentre.X - size.X / 2f, grabCentre.Y - radius - size.Y - 7f);
		Vector2 max = min + size;
		((ImDrawListPtr)(ref drawList)).AddRectFilled(min + new Vector2(0f, 1.5f), max + new Vector2(0f, 1.5f), ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.35f)), 5f);
		((ImDrawListPtr)(ref drawList)).AddRectFilled(min, max, ImGui.GetColorU32(Theme.Background), 5f);
		((ImDrawListPtr)(ref drawList)).AddRect(min, max, ImGui.GetColorU32(Theme.NeutralAccent), 5f, (ImDrawFlags)0, 1.2f);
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

	public static void ResetOnRightClick(Action reset)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		if (ImGui.IsItemHovered())
		{
			ImGui.SetTooltip(ImU8String.op_Implicit("Right-click to reset to default."));
			if (ImGui.IsMouseClicked((ImGuiMouseButton)1))
			{
				reset();
			}
		}
	}
}
