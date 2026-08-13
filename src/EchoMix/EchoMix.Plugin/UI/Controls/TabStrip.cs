using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.ManagedFontAtlas;

namespace EchoMix.Plugin.UI.Controls;

public sealed class TabStrip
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

	private readonly bool selfContained;

	public int Selected => selected;

	public int? JustClicked { get; private set; }

	public float ContentAlpha => contentAlpha;

	public TabStrip(bool selfContained = true)
	{
		this.selfContained = selfContained;
	}

	public void SetImmediate(int index)
	{
		selected = index;
		pending = null;
		contentAlpha = 1f;
		underlinePlaced = false;
	}

	public void Sync(int index)
	{
		if (!pending.HasValue && index != selected)
		{
			SetImmediate(index);
		}
	}

	public int Draw(string id, IReadOnlyList<string> labels, IFontHandle? font = null, float badgeOn = -1f, string? badgeText = null)
	{
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_018e: Unknown result type (might be due to invalid IL or missing references)
		//IL_023f: Unknown result type (might be due to invalid IL or missing references)
		JustClicked = null;
		ImGuiIOPtr iO = ImGui.GetIO();
		float deltaTime = ((ImGuiIOPtr)(ref iO)).DeltaTime;
		AdvanceFade(deltaTime);
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		Vector2 origin = ImGui.GetCursorScreenPos();
		float stripWidth = ImGui.GetContentRegionAvail().X;
		using (font?.PushSafe())
		{
			float lineHeight = ImGui.GetTextLineHeight();
			float stripHeight = lineHeight + 14f + 2.5f;
			float x = origin.X;
			float targetX = underlineX;
			float targetWidth = underlineWidth;
			for (int i = 0; i < labels.Count; i++)
			{
				string label = labels[i];
				float textWidth = ImGui.CalcTextSize(ImU8String.op_Implicit(label), false, -1f).X;
				float itemWidth = textWidth + 22f;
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
				Vector4 dimText = new Vector4(Theme.Text.X, Theme.Text.Y, Theme.Text.Z, 0.55f);
				Vector4 color = (isActive ? Theme.NeutralAccent : (hovered ? Vector4.Lerp(dimText, Theme.Text, 0.85f) : dimText));
				Vector2 textPos = new Vector2(x + 11f, origin.Y + 7f);
				((ImDrawListPtr)(ref drawList)).AddText(textPos, ImGui.GetColorU32(color), ImU8String.op_Implicit(label));
				if (hovered && !isActive)
				{
					float stubY = origin.Y + 7f + lineHeight + 3f;
					((ImDrawListPtr)(ref drawList)).AddRectFilled(new Vector2(x + 11f, stubY), new Vector2(x + 11f + textWidth, stubY + 1.5f), ImGui.GetColorU32(new Vector4(Theme.NeutralAccent.X, Theme.NeutralAccent.Y, Theme.NeutralAccent.Z, 0.3f)), 1f);
				}
				if (isActive)
				{
					targetX = x + 11f;
					targetWidth = textWidth;
				}
				if (badgeText != null && MathF.Abs(badgeOn - (float)i) < 0.5f)
				{
					DrawBadge(drawList, new Vector2(x + itemWidth - 4f, origin.Y + 7f), badgeText);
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
			float baselineY = origin.Y + 7f + lineHeight + 3f;
			((ImDrawListPtr)(ref drawList)).AddRectFilled(new Vector2(origin.X, baselineY), new Vector2(origin.X + stripWidth, baselineY + 1f), ImGui.GetColorU32(new Vector4(Theme.Border.X, Theme.Border.Y, Theme.Border.Z, 0.5f)));
			Vector4 glow = new Vector4(Theme.NeutralAccent.X, Theme.NeutralAccent.Y, Theme.NeutralAccent.Z, 0.28f);
			((ImDrawListPtr)(ref drawList)).AddRectFilled(new Vector2(underlineX - 1.5f, baselineY - 1f), new Vector2(underlineX + underlineWidth + 1.5f, baselineY + 2.5f + 1.5f), ImGui.GetColorU32(glow), 3f);
			((ImDrawListPtr)(ref drawList)).AddRectFilled(new Vector2(underlineX, baselineY), new Vector2(underlineX + underlineWidth, baselineY + 2.5f), ImGui.GetColorU32(Theme.NeutralAccent), 2f);
			ImGui.SetCursorScreenPos(new Vector2(origin.X, origin.Y + stripHeight));
		}
		return selected;
	}

	private void Select(int index)
	{
		if (index != selected && pending != index)
		{
			JustClicked = index;
			if (selfContained)
			{
				pending = index;
			}
			else
			{
				selected = index;
			}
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
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		Vector2 textSize = ImGui.CalcTextSize(ImU8String.op_Implicit(text), false, -1f);
		float radius = MathF.Max(8f, textSize.X / 2f + 3f);
		Vector2 centre = new Vector2(anchor.X, anchor.Y + 2f);
		((ImDrawListPtr)(ref drawList)).AddCircleFilled(centre, radius, ImGui.GetColorU32(Theme.NeutralAccent));
		((ImDrawListPtr)(ref drawList)).AddText(centre - textSize / 2f, ImGui.GetColorU32(Theme.Background), ImU8String.op_Implicit(text));
	}
}
