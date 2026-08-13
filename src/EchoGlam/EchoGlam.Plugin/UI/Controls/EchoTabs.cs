using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace EchoGlam.UI.Controls;

public sealed class EchoTabs
{
	private const float SlideSpeed = 22f;

	private const float FadeSeconds = 0.11f;

	private const float UnderlineHeightDesign = 2.5f;

	private const float LabelPadXDesign = 11f;

	private const float StripPadYDesign = 7f;

	private float underlineX;

	private float underlineWidth;

	private bool underlinePlaced;

	private int selected;

	private int? pending;

	private float contentAlpha = 1f;

	public int Selected => selected;

	public float ContentAlpha => contentAlpha;

	public bool ClickedThisFrame { get; private set; }

	public void SetImmediate(int index)
	{
		selected = index;
		pending = null;
		underlinePlaced = false;
		contentAlpha = 1f;
	}

	public static float MeasureHeight()
	{
		float scale = UiHelpers.Scale;
		return ImGui.GetTextLineHeight() + 7f * scale * 2f + 2.5f * scale;
	}

	public static float MeasureWidth(IReadOnlyList<string> labels)
	{
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		float labelPadX = 11f * UiHelpers.Scale;
		float width = 0f;
		foreach (string label in labels)
		{
			width += ImGui.CalcTextSize(ImU8String.op_Implicit(label), false, -1f).X + labelPadX * 2f;
		}
		return width;
	}

	public int Draw(string id, IReadOnlyList<string> labels, Vector2 screenOrigin, float stripWidth, int dotOn = -1)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0165: Unknown result type (might be due to invalid IL or missing references)
		ImGuiIOPtr iO = ImGui.GetIO();
		float deltaTime = ((ImGuiIOPtr)(ref iO)).DeltaTime;
		AdvanceFade(deltaTime);
		ClickedThisFrame = false;
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		Vector2 origin = screenOrigin;
		float scale = UiHelpers.Scale;
		float labelPadX = 11f * scale;
		float stripPadY = 7f * scale;
		float underlineHeight = 2.5f * scale;
		float lineHeight = ImGui.GetTextLineHeight();
		float stripHeight = lineHeight + stripPadY * 2f + underlineHeight;
		float x = origin.X;
		float targetX = underlineX;
		float targetWidth = underlineWidth;
		ImU8String val = default(ImU8String);
		for (int i = 0; i < labels.Count; i++)
		{
			string label = labels[i];
			float textWidth = ImGui.CalcTextSize(ImU8String.op_Implicit(label), false, -1f).X;
			float itemWidth = textWidth + labelPadX * 2f;
			ImGui.SetCursorScreenPos(new Vector2(x, origin.Y));
			((ImU8String)(ref val))._002Ector(5, 2);
			((ImU8String)(ref val)).AppendFormatted<string>(id);
			((ImU8String)(ref val)).AppendLiteral("##tab");
			((ImU8String)(ref val)).AppendFormatted<int>(i);
			bool num = ImGui.InvisibleButton(val, new Vector2(itemWidth, stripHeight), (ImGuiButtonFlags)1);
			bool hovered = ImGui.IsItemHovered();
			if (num)
			{
				ClickedThisFrame = true;
				Select(i);
			}
			bool isActive = i == selected;
			Vector4 colour = (isActive ? Theme.Accent : (hovered ? Vector4.Lerp(Theme.TextDim, Theme.Text, 0.85f) : Theme.TextDim));
			((ImDrawListPtr)(ref drawList)).AddText(new Vector2(x + labelPadX, origin.Y + stripPadY), ImGui.GetColorU32(colour), ImU8String.op_Implicit(label));
			if (hovered && !isActive)
			{
				float stubY = origin.Y + stripPadY + lineHeight + 3f * scale;
				((ImDrawListPtr)(ref drawList)).AddRectFilled(new Vector2(x + labelPadX, stubY), new Vector2(x + labelPadX + textWidth, stubY + 1.5f * scale), ImGui.GetColorU32(new Vector4(Theme.Accent.X, Theme.Accent.Y, Theme.Accent.Z, 0.3f)), 1f * scale);
			}
			if (isActive)
			{
				targetX = x + labelPadX;
				targetWidth = textWidth;
			}
			if (i == dotOn)
			{
				((ImDrawListPtr)(ref drawList)).AddCircleFilled(new Vector2(x + itemWidth - 4f * scale, origin.Y + stripPadY + 2f * scale), 3.5f * scale, ImGui.GetColorU32(Theme.Accent));
			}
			x += itemWidth;
		}
		if (!underlinePlaced)
		{
			underlineX = targetX;
			underlineWidth = targetWidth;
			underlinePlaced = true;
		}
		else
		{
			underlineX = UiHelpers.Lerp(underlineX, targetX, 22f, deltaTime);
			underlineWidth = UiHelpers.Lerp(underlineWidth, targetWidth, 22f, deltaTime);
		}
		float baselineY = origin.Y + stripPadY + lineHeight + 3f * scale;
		((ImDrawListPtr)(ref drawList)).AddRectFilled(new Vector2(origin.X, baselineY), new Vector2(origin.X + stripWidth, baselineY + 1f * scale), ImGui.GetColorU32(new Vector4(Theme.Border.X, Theme.Border.Y, Theme.Border.Z, 0.5f)));
		((ImDrawListPtr)(ref drawList)).AddRectFilled(new Vector2(underlineX - 1.5f * scale, baselineY - 1f * scale), new Vector2(underlineX + underlineWidth + 1.5f * scale, baselineY + underlineHeight + 1.5f * scale), ImGui.GetColorU32(new Vector4(Theme.Accent.X, Theme.Accent.Y, Theme.Accent.Z, 0.28f)), 3f * scale);
		((ImDrawListPtr)(ref drawList)).AddRectFilled(new Vector2(underlineX, baselineY), new Vector2(underlineX + underlineWidth, baselineY + underlineHeight), ImGui.GetColorU32(Theme.Accent), 2f * scale);
		return selected;
	}

	private void Select(int index)
	{
		if (index != selected && pending != index)
		{
			pending = index;
		}
	}

	private void AdvanceFade(float deltaTime)
	{
		float step = deltaTime / 0.11f;
		int? num = pending;
		if (num.HasValue)
		{
			int target = num.GetValueOrDefault();
			contentAlpha = MathF.Max(0f, contentAlpha - step);
			if (contentAlpha <= 0f)
			{
				selected = target;
				pending = null;
			}
		}
		else
		{
			contentAlpha = MathF.Min(1f, contentAlpha + step);
		}
	}
}
