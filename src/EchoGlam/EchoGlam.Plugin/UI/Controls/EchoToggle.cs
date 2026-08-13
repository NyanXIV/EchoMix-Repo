using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace EchoGlam.UI.Controls;

public static class EchoToggle
{
	private const float WidthDesign = 38f;

	private const float HeightDesign = 20f;

	private const float GapDesign = 10f;

	private const float SlideSpeed = 18f;

	private static readonly Dictionary<string, float> Slide = new Dictionary<string, float>();

	private static readonly Vector4 Off = new Vector4(0.24f, 0.24f, 0.29f, 1f);

	private static readonly Vector4 Knob = new Vector4(0.96f, 0.96f, 0.98f, 1f);

	public static float Height => MathF.Max(20f * UiHelpers.Scale, ImGui.GetTextLineHeight());

	public static bool Draw(string id, string label, ref bool value, string? tooltip = null)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_0224: Unknown result type (might be due to invalid IL or missing references)
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		Vector2 origin = ImGui.GetCursorScreenPos();
		float scale = UiHelpers.Scale;
		float width = 38f * scale;
		float height = 20f * scale;
		float gap = 10f * scale;
		Vector2 labelSize = ImGui.CalcTextSize(ImU8String.op_Implicit(label), false, -1f);
		float rowHeight = MathF.Max(height, labelSize.Y);
		bool num = ImGui.InvisibleButton(ImU8String.op_Implicit(id), new Vector2(width + gap + labelSize.X, rowHeight), (ImGuiButtonFlags)1);
		bool hovered = ImGui.IsItemHovered();
		if (num)
		{
			value = !value;
		}
		if (hovered && !string.IsNullOrEmpty(tooltip))
		{
			UiHelpers.WrappedTooltip(tooltip);
		}
		Slide.TryGetValue(id, out var slide);
		float target = (value ? 1f : 0f);
		float current = slide;
		ImGuiIOPtr iO = ImGui.GetIO();
		slide = UiHelpers.Lerp(current, target, 18f, ((ImGuiIOPtr)(ref iO)).DeltaTime);
		if (MathF.Abs(slide - target) < 0.01f)
		{
			slide = target;
		}
		Slide[id] = slide;
		Vector2 pillMin = new Vector2(origin.X, origin.Y + (rowHeight - height) / 2f);
		Vector2 pillMax = pillMin + new Vector2(width, height);
		float radius = height / 2f;
		Vector4 body = Vector4.Lerp(Off, Theme.Accent, slide);
		if (hovered)
		{
			body = Vector4.Lerp(body, Vector4.One, 0.1f);
		}
		((ImDrawListPtr)(ref drawList)).AddRectFilled(pillMin, pillMax, ImGui.GetColorU32(body), radius);
		if (slide < 0.99f)
		{
			((ImDrawListPtr)(ref drawList)).AddRect(pillMin, pillMax, ImGui.GetColorU32(new Vector4(1f, 1f, 1f, 0.12f * (1f - slide))), radius, (ImDrawFlags)0, 1f * scale);
		}
		Vector2 knobCentre = new Vector2(pillMin.X + radius + slide * (width - height), pillMin.Y + radius);
		((ImDrawListPtr)(ref drawList)).AddCircleFilled(knobCentre, radius - 3f * scale, ImGui.GetColorU32(Knob), 24);
		((ImDrawListPtr)(ref drawList)).AddText(new Vector2(pillMax.X + gap, origin.Y + (rowHeight - labelSize.Y) / 2f), ImGui.GetColorU32(Theme.Text), ImU8String.op_Implicit(label));
		return num;
	}
}
