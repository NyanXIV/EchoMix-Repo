using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace EchoMix.Plugin.UI.Controls;

public static class SettingsSegmented
{
	private const float Height = 26f;

	private const float Speed = 20f;

	private static readonly Dictionary<string, float> Positions = new Dictionary<string, float>();

	public static bool Draw(string id, IReadOnlyList<string> labels, ref int selected, float width = 0f)
	{
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0219: Unknown result type (might be due to invalid IL or missing references)
		//IL_029e: Unknown result type (might be due to invalid IL or missing references)
		if (labels.Count == 0)
		{
			return false;
		}
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		Vector2 origin = ImGui.GetCursorScreenPos();
		float totalWidth = ((width > 0f) ? width : ImGui.GetContentRegionAvail().X);
		float segmentWidth = totalWidth / (float)labels.Count;
		bool changed = false;
		ImGui.InvisibleButton(ImU8String.op_Implicit(id), new Vector2(totalWidth, 26f), (ImGuiButtonFlags)0);
		bool num = ImGui.IsItemHovered();
		ImGuiIOPtr iO;
		if (num && ImGui.IsItemClicked())
		{
			iO = ImGui.GetIO();
			int clickedIndex = Math.Clamp((int)((((ImGuiIOPtr)(ref iO)).MousePos.X - origin.X) / segmentWidth), 0, labels.Count - 1);
			if (clickedIndex != selected)
			{
				selected = clickedIndex;
				changed = true;
			}
		}
		float target = selected;
		float position = (Positions.TryGetValue(id, out var stored) ? stored : target);
		float current = position;
		iO = ImGui.GetIO();
		position = UiHelpers.Lerp(current, target, 20f, ((ImGuiIOPtr)(ref iO)).DeltaTime);
		Positions[id] = position;
		Vector2 trackMin = origin;
		Vector2 trackMax = origin + new Vector2(totalWidth, 26f);
		float rounding = 13f;
		((ImDrawListPtr)(ref drawList)).AddRectFilled(trackMin, trackMax, ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.34f)), rounding);
		((ImDrawListPtr)(ref drawList)).AddRect(trackMin, trackMax, ImGui.GetColorU32(new Vector4(Theme.Border.X, Theme.Border.Y, Theme.Border.Z, 0.7f)), rounding, (ImDrawFlags)0, 1.2f);
		float inset = 2.5f;
		Vector2 highlightMin = origin + new Vector2(position * segmentWidth + inset, inset);
		Vector2 highlightMax = origin + new Vector2((position + 1f) * segmentWidth - inset, 26f - inset);
		Vector4 highlightColor = (num ? Vector4.Lerp(Theme.NeutralAccent, Vector4.One, 0.08f) : Theme.NeutralAccent);
		((ImDrawListPtr)(ref drawList)).AddRectFilled(highlightMin, highlightMax, ImGui.GetColorU32(highlightColor), rounding - inset);
		Vector4 textDim = new Vector4(Theme.Text.X, Theme.Text.Y, Theme.Text.Z, 0.5f);
		for (int i = 0; i < labels.Count; i++)
		{
			Vector2 labelSize = ImGui.CalcTextSize(ImU8String.op_Implicit(labels[i]), false, -1f);
			Vector2 textPos = origin + new Vector2(((float)i + 0.5f) * segmentWidth, 13f) - labelSize / 2f;
			float lit = Math.Clamp(1f - MathF.Abs((float)i - position), 0f, 1f);
			Vector4 color = Vector4.Lerp(textDim, Theme.Background, lit);
			((ImDrawListPtr)(ref drawList)).AddText(textPos, ImGui.GetColorU32(color), ImU8String.op_Implicit(labels[i]));
		}
		return changed;
	}
}
