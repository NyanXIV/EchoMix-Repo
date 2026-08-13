using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace EchoMix.Plugin.UI.Controls;

public static class Knob
{
	private const float StartAngle = (float)Math.PI * 3f / 4f;

	private const float SweepAngle = 4.712389f;

	private static readonly Dictionary<string, float> PendingByKey = new Dictionary<string, float>();

	private static readonly Dictionary<string, float> SnapBackValueByKey = new Dictionary<string, float>();

	public static bool Draw(string id, ref float value, float min, float max, float defaultValue, float radius = 20f, Vector4? accent = null, Vector4? accent2 = null)
	{
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0308: Unknown result type (might be due to invalid IL or missing references)
		Vector4 accentColor = accent ?? Theme.CyanAccent;
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		float diameter = radius * 2f;
		Vector2 center = cursorScreenPos + new Vector2(radius, radius);
		float tolerance = MathF.Max(0.0005f, (max - min) * 0.01f);
		if (PendingByKey.TryGetValue(id, out var pending))
		{
			if (MathF.Abs(value - pending) < tolerance)
			{
				PendingByKey.Remove(id);
			}
			else
			{
				value = pending;
			}
		}
		ImGui.InvisibleButton(ImU8String.op_Implicit(id), new Vector2(diameter, diameter), (ImGuiButtonFlags)0);
		bool num = ImGui.IsItemActivated();
		bool deactivated = ImGui.IsItemDeactivated();
		bool active = ImGui.IsItemActive();
		bool hovered = ImGui.IsItemHovered();
		ImGuiIOPtr iO;
		if (num)
		{
			iO = ImGui.GetIO();
			if (((ImGuiIOPtr)(ref iO)).KeyShift)
			{
				SnapBackValueByKey[id] = value;
			}
		}
		bool changed = false;
		if (hovered && ImGui.IsMouseClicked((ImGuiMouseButton)1))
		{
			value = defaultValue;
			changed = true;
		}
		else if (active)
		{
			iO = ImGui.GetIO();
			float dragDeltaX = ((ImGuiIOPtr)(ref iO)).MouseDelta.X;
			if (dragDeltaX != 0f)
			{
				float sensitivity = (max - min) / 200f;
				value = Math.Clamp(value + dragDeltaX * sensitivity, min, max);
				changed = true;
			}
		}
		if (deactivated && SnapBackValueByKey.Remove(id, out var snapBackValue))
		{
			value = snapBackValue;
			changed = true;
		}
		if (changed)
		{
			PendingByKey[id] = value;
		}
		float t = Math.Clamp((value - min) / (max - min), 0f, 1f);
		float valueAngle = (float)Math.PI * 3f / 4f + t * 4.712389f;
		Vector4 bodyColor = (active ? Theme.AccentActive : (hovered ? Theme.AccentHover : Theme.Panel));
		((ImDrawListPtr)(ref drawList)).AddCircleFilled(center, radius, ImGui.GetColorU32(bodyColor));
		Vector4 pointerColor;
		if (accent2.HasValue)
		{
			float ringAlpha = ((active || hovered) ? 1f : 0.6f);
			((ImDrawListPtr)(ref drawList)).PathArcTo(center, radius, (float)Math.PI / 2f, 4.712389f, 24);
			((ImDrawListPtr)(ref drawList)).PathStroke(ImGui.GetColorU32(new Vector4(accentColor.X, accentColor.Y, accentColor.Z, ringAlpha)), (ImDrawFlags)0, 1.5f);
			((ImDrawListPtr)(ref drawList)).PathArcTo(center, radius, -(float)Math.PI / 2f, (float)Math.PI / 2f, 24);
			((ImDrawListPtr)(ref drawList)).PathStroke(ImGui.GetColorU32(new Vector4(accent2.Value.X, accent2.Value.Y, accent2.Value.Z, ringAlpha)), (ImDrawFlags)0, 1.5f);
			pointerColor = Vector4.Lerp(accentColor, accent2.Value, t);
		}
		else
		{
			Vector4 ringColor = ((active || hovered) ? accentColor : Theme.Border);
			((ImDrawListPtr)(ref drawList)).AddCircle(center, radius, ImGui.GetColorU32(ringColor), 0, 1.5f);
			pointerColor = accentColor;
		}
		Vector2 dir = new Vector2(MathF.Cos(valueAngle), MathF.Sin(valueAngle));
		((ImDrawListPtr)(ref drawList)).AddLine(center + dir * radius * 0.3f, center + dir * radius * 0.85f, ImGui.GetColorU32(pointerColor), 2f);
		if (hovered)
		{
			ImGui.SetTooltip(ImU8String.op_Implicit(value.ToString("0.00")));
		}
		return changed;
	}
}
