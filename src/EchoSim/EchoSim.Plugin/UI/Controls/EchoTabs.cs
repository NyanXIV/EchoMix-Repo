using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.ManagedFontAtlas;

namespace EchoSim.UI.Controls;

public sealed class EchoTabs
{
	private const float SlideSpeed = 22f;

	private const float FadeSeconds = 0.11f;

	private const float UnderlineHeight = 2.5f;

	private const float LabelPadX = 11f;

	private const float StripPadY = 7f;

	private float underlineX;

	private float underlineWidth;

	private bool underlinePlaced;

	private int selected;

	private int? pending;

	private float contentAlpha = 1f;

	public int Selected => selected;

	public float ContentAlpha => contentAlpha;

	public void SetImmediate(int index)
	{
		selected = index;
		pending = null;
		contentAlpha = 1f;
		underlinePlaced = false;
	}

	public int Draw(string id, IReadOnlyList<string> labels, IFontHandle? font = null, float badgeOn = -1f, string? badgeText = null, bool fill = false)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0127: Unknown result type (might be due to invalid IL or missing references)
		//IL_016f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0174: Unknown result type (might be due to invalid IL or missing references)
		//IL_0193: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_020f: Unknown result type (might be due to invalid IL or missing references)
		//IL_02be: Unknown result type (might be due to invalid IL or missing references)
		ImGuiIOPtr iO = ImGui.GetIO();
		float deltaTime = ((ImGuiIOPtr)(ref iO)).DeltaTime;
		AdvanceFade(deltaTime);
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		Vector2 origin = ImGui.GetCursorScreenPos();
		float stripWidth = ImGui.GetContentRegionAvail().X;
		float labelPadX = UiHelpers.S(11f);
		float stripPadY = UiHelpers.S(7f);
		float underlineHeight = UiHelpers.S(2.5f);
		using (font?.PushSafe())
		{
			float lineHeight = ImGui.GetTextLineHeight();
			float stripHeight = lineHeight + stripPadY * 2f + underlineHeight;
			float slack = 0f;
			if (fill && labels.Count > 0)
			{
				float natural = labelPadX * 2f * (float)labels.Count;
				foreach (string label in labels)
				{
					natural += ImGui.CalcTextSize(ImU8String.op_Implicit(label), false, -1f).X;
				}
				slack = Math.Max(0f, stripWidth - natural) / (float)labels.Count;
			}
			float x = origin.X;
			float targetX = underlineX;
			float targetWidth = underlineWidth;
			for (int i = 0; i < labels.Count; i++)
			{
				string label2 = labels[i];
				float textWidth = ImGui.CalcTextSize(ImU8String.op_Implicit(label2), false, -1f).X;
				float itemWidth = textWidth + labelPadX * 2f + slack;
				float textOffset = (itemWidth - textWidth) * 0.5f;
				ImGui.SetCursorScreenPos(new Vector2(x, origin.Y));
				ImU8String val = new ImU8String(5, 2);
				((ImU8String)(ref val)).AppendFormatted<string>(id);
				((ImU8String)(ref val)).AppendLiteral("##tab");
				((ImU8String)(ref val)).AppendFormatted<int>(i);
				bool num = ImGui.InvisibleButton(val, new Vector2(itemWidth, stripHeight), (ImGuiButtonFlags)0);
				bool hovered = ImGui.IsItemHovered();
				if (num)
				{
					Select(i);
				}
				bool isActive = i == selected;
				Vector4 colour = (isActive ? Theme.Accent : (hovered ? Vector4.Lerp(Theme.TextDim, Theme.Text, 0.85f) : Theme.TextDim));
				Vector2 textPos = new Vector2(x + textOffset, origin.Y + stripPadY);
				((ImDrawListPtr)(ref drawList)).AddText(textPos, ImGui.GetColorU32(colour), ImU8String.op_Implicit(label2));
				if (hovered && !isActive)
				{
					float stubY = origin.Y + stripPadY + lineHeight + UiHelpers.S(3f);
					((ImDrawListPtr)(ref drawList)).AddRectFilled(new Vector2(x + textOffset, stubY), new Vector2(x + textOffset + textWidth, stubY + UiHelpers.S(1.5f)), ImGui.GetColorU32(new Vector4(Theme.Accent.X, Theme.Accent.Y, Theme.Accent.Z, 0.3f)), 1f);
				}
				if (isActive)
				{
					targetX = x + textOffset;
					targetWidth = textWidth;
				}
				if (badgeText != null && Math.Abs(badgeOn - (float)i) < 0.5f)
				{
					DrawBadge(drawList, new Vector2(x + itemWidth - 4f, origin.Y + stripPadY), badgeText);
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
			float baselineY = origin.Y + stripPadY + lineHeight + UiHelpers.S(3f);
			((ImDrawListPtr)(ref drawList)).AddRectFilled(new Vector2(origin.X, baselineY), new Vector2(origin.X + stripWidth, baselineY + 1f), ImGui.GetColorU32(new Vector4(Theme.Border.X, Theme.Border.Y, Theme.Border.Z, 0.5f)));
			Vector4 glow = new Vector4(Theme.Accent.X, Theme.Accent.Y, Theme.Accent.Z, 0.28f);
			((ImDrawListPtr)(ref drawList)).AddRectFilled(new Vector2(underlineX - 1.5f, baselineY - 1f), new Vector2(underlineX + underlineWidth + 1.5f, baselineY + underlineHeight + UiHelpers.S(1.5f)), ImGui.GetColorU32(glow), 3f);
			((ImDrawListPtr)(ref drawList)).AddRectFilled(new Vector2(underlineX, baselineY), new Vector2(underlineX + underlineWidth, baselineY + underlineHeight), ImGui.GetColorU32(Theme.Accent), 2f);
			ImGui.SetCursorScreenPos(new Vector2(origin.X, origin.Y + stripHeight));
		}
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

	private static void DrawBadge(ImDrawListPtr drawList, Vector2 anchor, string text)
	{
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		Vector2 centre = new Vector2(anchor.X, anchor.Y + 2f);
		if (string.IsNullOrEmpty(text))
		{
			((ImDrawListPtr)(ref drawList)).AddCircleFilled(centre, 4f, ImGui.GetColorU32(Theme.Accent));
			return;
		}
		Vector2 textSize = ImGui.CalcTextSize(ImU8String.op_Implicit(text), false, -1f);
		float radius = MathF.Max(8f, textSize.X / 2f + 3f);
		((ImDrawListPtr)(ref drawList)).AddCircleFilled(centre, radius, ImGui.GetColorU32(Theme.Accent));
		((ImDrawListPtr)(ref drawList)).AddText(centre - textSize / 2f, ImGui.GetColorU32(Theme.Background), ImU8String.op_Implicit(text));
	}
}
