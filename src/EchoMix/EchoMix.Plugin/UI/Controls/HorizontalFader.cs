using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace EchoMix.Plugin.UI.Controls;

public static class HorizontalFader
{
	private const float CapWidth = 14f;

	private static readonly Dictionary<string, float> PendingByKey = new Dictionary<string, float>();

	public static bool Draw(string id, ref float value, float min, float max, float defaultValue, Vector2 size, Vector4 leftAccent, Vector4 rightAccent, out bool activated, float? midValue = null)
	{
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00af: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0734: Unknown result type (might be due to invalid IL or missing references)
		float mid = midValue ?? ((min + max) / 2f);
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		Vector2 origin = ImGui.GetCursorScreenPos();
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
		ImGui.InvisibleButton(ImU8String.op_Implicit(id), size, (ImGuiButtonFlags)0);
		activated = ImGui.IsItemActivated();
		bool active = ImGui.IsItemActive();
		bool hovered = ImGui.IsItemHovered();
		bool changed = false;
		if (hovered && ImGui.IsMouseClicked((ImGuiMouseButton)1))
		{
			value = defaultValue;
			changed = true;
		}
		else if (active)
		{
			ImGuiIOPtr iO = ImGui.GetIO();
			float x = ((ImGuiIOPtr)(ref iO)).MousePos.X;
			float travelLeft = origin.X + 7f;
			float travelRight = origin.X + size.X - 7f;
			float t = Math.Clamp((x - travelLeft) / MathF.Max(1f, travelRight - travelLeft), 0f, 1f);
			value = PositionToValue(t, min, mid, max);
			changed = true;
		}
		if (changed)
		{
			PendingByKey[id] = value;
		}
		((ImDrawListPtr)(ref drawList)).AddRectFilled(origin, origin + size, ImGui.GetColorU32(new Vector4(0.16f, 0.16f, 0.2f, 1f)), 5f);
		float borderMidX = origin.X + size.X / 2f;
		((ImDrawListPtr)(ref drawList)).PushClipRect(origin, new Vector2(borderMidX, origin.Y + size.Y), true);
		((ImDrawListPtr)(ref drawList)).AddRect(origin, origin + size, ImGui.GetColorU32(new Vector4(leftAccent.X, leftAccent.Y, leftAccent.Z, 0.75f)), 5f, (ImDrawFlags)0, 1.5f);
		((ImDrawListPtr)(ref drawList)).PopClipRect();
		((ImDrawListPtr)(ref drawList)).PushClipRect(new Vector2(borderMidX, origin.Y), origin + size, true);
		((ImDrawListPtr)(ref drawList)).AddRect(origin, origin + size, ImGui.GetColorU32(new Vector4(rightAccent.X, rightAccent.Y, rightAccent.Z, 0.75f)), 5f, (ImDrawFlags)0, 1.5f);
		((ImDrawListPtr)(ref drawList)).PopClipRect();
		float trackY = origin.Y + size.Y / 2f;
		float trackMidX = origin.X + size.X / 2f;
		((ImDrawListPtr)(ref drawList)).AddRectFilled(new Vector2(origin.X + 6f, trackY - 2.5f), new Vector2(origin.X + size.X - 6f, trackY + 2.5f), ImGui.GetColorU32(new Vector4(0.02f, 0.02f, 0.03f, 1f)), 2f);
		((ImDrawListPtr)(ref drawList)).AddRectFilled(new Vector2(origin.X + 6f, trackY - 1f), new Vector2(trackMidX, trackY + 1f), ImGui.GetColorU32(new Vector4(leftAccent.X, leftAccent.Y, leftAccent.Z, 0.4f)), 1f);
		((ImDrawListPtr)(ref drawList)).AddRectFilled(new Vector2(trackMidX, trackY - 1f), new Vector2(origin.X + size.X - 6f, trackY + 1f), ImGui.GetColorU32(new Vector4(rightAccent.X, rightAccent.Y, rightAccent.Z, 0.4f)), 1f);
		for (int i = 0; i <= 10; i++)
		{
			float tx = origin.X + 6f + (size.X - 12f) * (float)i / 10f;
			bool num = i % 5 == 0;
			float tickHeight = (num ? (size.Y * 0.55f) : (size.Y * 0.32f));
			float tickAlpha = (num ? 0.35f : 0.18f);
			((ImDrawListPtr)(ref drawList)).AddLine(new Vector2(tx, trackY - tickHeight / 2f), new Vector2(tx, trackY + tickHeight / 2f), ImGui.GetColorU32(new Vector4(1f, 1f, 1f, tickAlpha)), 1f);
		}
		float travelLeft2 = origin.X + 7f;
		float travelRight2 = origin.X + size.X - 7f;
		float defaultT = ValueToPosition(defaultValue, min, mid, max);
		float defaultX = travelLeft2 + defaultT * (travelRight2 - travelLeft2);
		((ImDrawListPtr)(ref drawList)).AddLine(new Vector2(defaultX, trackY - size.Y * 0.7f / 2f), new Vector2(defaultX, trackY + size.Y * 0.7f / 2f), ImGui.GetColorU32(new Vector4(1f, 1f, 1f, 0.6f)), 1.5f);
		float travel = size.X - 14f;
		float t2 = ValueToPosition(value, min, mid, max);
		float capX = origin.X + t2 * travel;
		Vector2 capMin = new Vector2(capX, origin.Y + 2f);
		Vector2 capMax = new Vector2(capX + 14f, origin.Y + size.Y - 2f);
		Vector4 value2 = Vector4.Lerp(leftAccent, rightAccent, t2);
		((ImDrawListPtr)(ref drawList)).AddRectFilled(capMin + new Vector2(2f, 0f), capMax + new Vector2(2f, 0f), ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.4f)), 3f);
		float mixAmount = (active ? 0.05f : (hovered ? 0.35f : 0.55f));
		Vector4 capLeft = Vector4.Lerp(value2, Vector4.One, active ? 0.35f : 0.15f);
		Vector4 capRight = Vector4.Lerp(value2, new Vector4(0.12f, 0.12f, 0.15f, 1f), mixAmount);
		((ImDrawListPtr)(ref drawList)).AddRectFilledMultiColor(capMin, capMax, ImGui.GetColorU32(capLeft), ImGui.GetColorU32(capRight), ImGui.GetColorU32(capRight), ImGui.GetColorU32(capLeft));
		((ImDrawListPtr)(ref drawList)).AddRect(capMin, capMax, ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.6f)), 3f, (ImDrawFlags)0, 1f);
		float grooveX = capX + 7f;
		((ImDrawListPtr)(ref drawList)).AddLine(new Vector2(grooveX + 1f, capMin.Y + 3f), new Vector2(grooveX + 1f, capMax.Y - 3f), ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.6f)), 1.5f);
		((ImDrawListPtr)(ref drawList)).AddLine(new Vector2(grooveX - 1f, capMin.Y + 3f), new Vector2(grooveX - 1f, capMax.Y - 3f), ImGui.GetColorU32(new Vector4(1f, 1f, 1f, 0.35f)), 1f);
		if (hovered || active)
		{
			ImGui.SetTooltip(ImU8String.op_Implicit(value.ToString("0.00")));
		}
		return changed;
	}

	private static float PositionToValue(float t, float min, float mid, float max)
	{
		if (!(t <= 0.5f))
		{
			return mid + (t - 0.5f) / 0.5f * (max - mid);
		}
		return min + t / 0.5f * (mid - min);
	}

	private static float ValueToPosition(float value, float min, float mid, float max)
	{
		if (value <= mid)
		{
			float range = MathF.Max(1E-05f, mid - min);
			return Math.Clamp((value - min) / range, 0f, 1f) * 0.5f;
		}
		float range2 = MathF.Max(1E-05f, max - mid);
		return 0.5f + Math.Clamp((value - mid) / range2, 0f, 1f) * 0.5f;
	}
}
