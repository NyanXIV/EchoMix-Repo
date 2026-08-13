using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace EchoMix.Plugin.UI.Controls;

public static class SeekBar
{
	public static bool Draw(string id, ref float value, float min, float max, Vector2 size, Vector4? accent = null, float? cueValue = null, bool interactive = true)
	{
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0211: Unknown result type (might be due to invalid IL or missing references)
		Vector4 accentColor = accent ?? Theme.CyanAccent;
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		Vector2 origin = ImGui.GetCursorScreenPos();
		ImGui.InvisibleButton(ImU8String.op_Implicit(id), size, (ImGuiButtonFlags)0);
		bool active = interactive && ImGui.IsItemActive();
		bool hovered = interactive && ImGui.IsItemHovered();
		bool released = interactive && ImGui.IsItemDeactivated();
		if (active || released)
		{
			ImGuiIOPtr iO = ImGui.GetIO();
			float t = Math.Clamp((((ImGuiIOPtr)(ref iO)).MousePos.X - origin.X) / size.X, 0f, 1f);
			value = min + t * (max - min);
		}
		float range = MathF.Max(max - min, 0.0001f);
		float fillT = Math.Clamp((value - min) / range, 0f, 1f);
		float rounding = size.Y / 2f;
		((ImDrawListPtr)(ref drawList)).AddRectFilled(origin, origin + size, ImGui.GetColorU32(new Vector4(0.03f, 0.03f, 0.045f, 1f)), rounding);
		((ImDrawListPtr)(ref drawList)).AddRect(origin, origin + size, ImGui.GetColorU32(Theme.Border), rounding, (ImDrawFlags)0, 1f);
		for (int i = 1; i < 10; i++)
		{
			float x = origin.X + size.X * (float)i / 10f;
			((ImDrawListPtr)(ref drawList)).AddLine(new Vector2(x, origin.Y + 2f), new Vector2(x, origin.Y + size.Y - 2f), ImGui.GetColorU32(new Vector4(1f, 1f, 1f, 0.07f)), 1f);
		}
		float fillWidth = size.X * fillT;
		if (fillWidth > 1f)
		{
			ImDrawFlags fillFlags = (ImDrawFlags)((fillT >= 0.995f) ? 240 : 80);
			((ImDrawListPtr)(ref drawList)).AddRectFilled(origin, origin + new Vector2(fillWidth, size.Y), ImGui.GetColorU32(new Vector4(accentColor.X, accentColor.Y, accentColor.Z, 0.9f)), rounding, fillFlags);
		}
		Vector2 headCenter = new Vector2(origin.X + fillWidth, origin.Y + size.Y / 2f);
		Vector4 headColor = ((active || hovered) ? Theme.Text : accentColor);
		((ImDrawListPtr)(ref drawList)).AddCircleFilled(headCenter, size.Y * 1.1f, ImGui.GetColorU32(new Vector4(accentColor.X, accentColor.Y, accentColor.Z, 0.3f)));
		((ImDrawListPtr)(ref drawList)).AddCircleFilled(headCenter, size.Y * 0.55f, ImGui.GetColorU32(headColor));
		if (cueValue.HasValue)
		{
			float cueT = Math.Clamp((cueValue.Value - min) / range, 0f, 1f);
			float cueX = origin.X + cueT * size.X;
			uint flagColor = ImGui.GetColorU32(Theme.Text);
			float flagTop = origin.Y - 7f;
			Vector2 flagPoint = new Vector2(cueX, origin.Y);
			((ImDrawListPtr)(ref drawList)).AddTriangleFilled(new Vector2(cueX - 4f, flagTop), new Vector2(cueX + 4f, flagTop), flagPoint, flagColor);
		}
		return released;
	}
}
