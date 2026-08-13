using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace EchoMix.Plugin.UI.Controls;

public static class Fader
{
	private const float CapHeight = 18f;

	private static readonly Dictionary<string, float> PendingByKey = new Dictionary<string, float>();

	public static bool Draw(string id, ref float value, float min, float max, float defaultValue, Vector2 size, out bool activated, Vector4? accent = null, float? midValue = null)
	{
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0640: Unknown result type (might be due to invalid IL or missing references)
		float mid = midValue ?? ((min + max) / 2f);
		Vector4 accentColor = accent ?? Theme.CyanAccent;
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
			float mouseY = ((ImGuiIOPtr)(ref iO)).MousePos.Y;
			float travelTop = origin.Y + 9f;
			float travelBottom = origin.Y + size.Y - 9f;
			float t = Math.Clamp((travelBottom - mouseY) / MathF.Max(1f, travelBottom - travelTop), 0f, 1f);
			value = PositionToValue(t, min, mid, max);
			changed = true;
		}
		if (changed)
		{
			PendingByKey[id] = value;
		}
		((ImDrawListPtr)(ref drawList)).AddRectFilled(origin, origin + size, ImGui.GetColorU32(new Vector4(0.16f, 0.16f, 0.2f, 1f)), 5f);
		((ImDrawListPtr)(ref drawList)).AddRect(origin, origin + size, ImGui.GetColorU32(new Vector4(accentColor.X, accentColor.Y, accentColor.Z, 0.4f)), 5f, (ImDrawFlags)0, 1.2f);
		float trackX = origin.X + size.X / 2f;
		((ImDrawListPtr)(ref drawList)).AddRectFilled(new Vector2(trackX - 2.5f, origin.Y + 6f), new Vector2(trackX + 2.5f, origin.Y + size.Y - 6f), ImGui.GetColorU32(new Vector4(0.02f, 0.02f, 0.03f, 1f)), 2f);
		((ImDrawListPtr)(ref drawList)).AddRectFilled(new Vector2(trackX - 1f, origin.Y + 6f), new Vector2(trackX + 1f, origin.Y + size.Y - 6f), ImGui.GetColorU32(new Vector4(accentColor.X, accentColor.Y, accentColor.Z, 0.3f)), 1f);
		for (int i = 0; i <= 10; i++)
		{
			float ty = origin.Y + 6f + (size.Y - 12f) * (float)i / 10f;
			bool num = i % 5 == 0;
			float tickWidth = (num ? (size.X * 0.55f) : (size.X * 0.32f));
			float tickAlpha = (num ? 0.35f : 0.18f);
			((ImDrawListPtr)(ref drawList)).AddLine(new Vector2(trackX - tickWidth / 2f, ty), new Vector2(trackX + tickWidth / 2f, ty), ImGui.GetColorU32(new Vector4(1f, 1f, 1f, tickAlpha)), 1f);
		}
		float midTravelTop = origin.Y + 9f;
		float midTravelBottom = origin.Y + size.Y - 9f;
		float midY = midTravelBottom - 0.5f * (midTravelBottom - midTravelTop);
		((ImDrawListPtr)(ref drawList)).AddLine(new Vector2(trackX - size.X * 0.7f / 2f, midY), new Vector2(trackX + size.X * 0.7f / 2f, midY), ImGui.GetColorU32(new Vector4(accentColor.X, accentColor.Y, accentColor.Z, 0.8f)), 1.5f);
		float travel = size.Y - 18f;
		float capY = origin.Y + (1f - ValueToPosition(value, min, mid, max)) * travel;
		Vector2 capMin = new Vector2(origin.X + 2f, capY);
		Vector2 capMax = new Vector2(origin.X + size.X - 2f, capY + 18f);
		((ImDrawListPtr)(ref drawList)).AddRectFilled(capMin + new Vector2(0f, 2f), capMax + new Vector2(0f, 2f), ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.4f)), 3f);
		float mixAmount = (active ? 0.05f : (hovered ? 0.35f : 0.55f));
		Vector4 capTop = Vector4.Lerp(accentColor, Vector4.One, active ? 0.35f : 0.15f);
		Vector4 capBottom = Vector4.Lerp(accentColor, new Vector4(0.12f, 0.12f, 0.15f, 1f), mixAmount);
		((ImDrawListPtr)(ref drawList)).AddRectFilledMultiColor(capMin, capMax, ImGui.GetColorU32(capTop), ImGui.GetColorU32(capTop), ImGui.GetColorU32(capBottom), ImGui.GetColorU32(capBottom));
		((ImDrawListPtr)(ref drawList)).AddRect(capMin, capMax, ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.6f)), 3f, (ImDrawFlags)0, 1f);
		float grooveY = capY + 9f;
		((ImDrawListPtr)(ref drawList)).AddLine(new Vector2(capMin.X + 4f, grooveY + 1f), new Vector2(capMax.X - 4f, grooveY + 1f), ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.6f)), 1.5f);
		((ImDrawListPtr)(ref drawList)).AddLine(new Vector2(capMin.X + 4f, grooveY - 1f), new Vector2(capMax.X - 4f, grooveY - 1f), ImGui.GetColorU32(new Vector4(1f, 1f, 1f, 0.35f)), 1f);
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
