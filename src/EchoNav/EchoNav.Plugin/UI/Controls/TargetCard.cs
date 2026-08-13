using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.ManagedFontAtlas;
using Dalamud.Interface.Textures.TextureWraps;
using EchoNav.Game;

namespace EchoNav.UI.Controls;

public static class TargetCard
{
	private const float HeightDesign = 62f;

	private const float IconSizeDesign = 34f;

	private const float PaddingDesign = 10f;

	private static float Height
	{
		get
		{
			float scale = UiHelpers.Scale;
			float text = ImGui.GetTextLineHeight() * 2f + 20f * scale;
			return MathF.Max(62f * scale, text);
		}
	}

	public static bool Draw(string id, NavTarget target, float distance, EncounterArt art, bool isCurrentDestination)
	{
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_007b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0109: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		float padding = 10f * scale;
		float iconSize = 34f * scale;
		float height = Height;
		float width = ImGui.GetContentRegionAvail().X;
		Vector2 size = new Vector2(width, height);
		Vector2 origin = ImGui.GetCursorScreenPos();
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		bool result = ImGui.InvisibleButton(ImU8String.op_Implicit(id), size, (ImGuiButtonFlags)0);
		bool hovered = ImGui.IsItemHovered();
		Vector4 hue = ((target.Kind == NavTargetKind.CriticalEncounter) ? Theme.EncounterHue : Theme.FateHue);
		Vector4 accent = (isCurrentDestination ? Theme.Accent : hue);
		DrawBackground(drawList, origin, size, accent, hovered, isCurrentDestination);
		IDalamudTextureWrap iconTexture = art.Icon(target);
		Vector2 iconCentre = new Vector2(origin.X + padding + iconSize / 2f, origin.Y + height / 2f);
		if (iconTexture != null)
		{
			Vector2 half = new Vector2(iconSize / 2f);
			((ImDrawListPtr)(ref drawList)).AddImage(iconTexture.Handle, iconCentre - half, iconCentre + half);
		}
		else
		{
			((ImDrawListPtr)(ref drawList)).AddCircleFilled(iconCentre, iconSize * 0.28f, ImGui.GetColorU32(hue), 24);
		}
		DrawText(drawList, target.Name, Detail(target), $"{distance:F0}y", target.Progress, origin, height, origin.X + size.X - padding, accent, target.IsEngageable ? accent : Theme.TextDim);
		return result;
	}

	public static bool DrawAction(string id, string title, string detail, string trailing, FontAwesomeIcon glyph, IFontHandle iconFont, Vector4 accent, bool isCurrentDestination)
	{
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		float padding = 10f * scale;
		float iconSize = 34f * scale;
		float height = Height;
		float width = ImGui.GetContentRegionAvail().X;
		Vector2 size = new Vector2(width, height);
		Vector2 origin = ImGui.GetCursorScreenPos();
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		bool clicked = ImGui.InvisibleButton(ImU8String.op_Implicit(id), size, (ImGuiButtonFlags)0);
		bool hovered = ImGui.IsItemHovered();
		DrawBackground(drawList, origin, size, accent, hovered, isCurrentDestination);
		Vector2 iconCentre = new Vector2(origin.X + padding + iconSize / 2f, origin.Y + height / 2f);
		using (iconFont.PushSafe())
		{
			UiHelpers.DrawScaledIcon(drawList, glyph, iconCentre, ImGui.GetColorU32(accent));
		}
		DrawText(drawList, title, detail, trailing, 0, origin, height, origin.X + size.X - padding, accent, Theme.TextDim);
		return clicked;
	}

	private static void DrawBackground(ImDrawListPtr drawList, Vector2 origin, Vector2 size, Vector4 accent, bool hovered, bool current)
	{
		float scale = UiHelpers.Scale;
		Vector4 body = (current ? Vector4.Lerp(Theme.Panel, accent, 0.14f) : (hovered ? Vector4.Lerp(Theme.Panel, accent, 0.09f) : Theme.Panel));
		((ImDrawListPtr)(ref drawList)).AddRectFilled(origin, origin + size, ImGui.GetColorU32(body), Theme.CardRounding);
		Vector2 stripe = new Vector2(origin.X + 3.5f * scale, origin.Y + 8f * scale);
		((ImDrawListPtr)(ref drawList)).AddRectFilled(stripe, new Vector2(stripe.X + 3f * scale, origin.Y + size.Y - 8f * scale), ImGui.GetColorU32(accent), 2f * scale);
		float edge = (current ? 0.75f : (hovered ? 0.45f : 0.22f));
		((ImDrawListPtr)(ref drawList)).AddRect(origin, origin + size, ImGui.GetColorU32(new Vector4(accent.X, accent.Y, accent.Z, edge)), Theme.CardRounding, (ImDrawFlags)0, (current ? 1.6f : 1.1f) * scale);
	}

	private static void DrawText(ImDrawListPtr drawList, string title, string detail, string trailing, byte progress, Vector2 origin, float height, float textRight, Vector4 accent, Vector4 detailColour)
	{
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		//IL_0104: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0115: Unknown result type (might be due to invalid IL or missing references)
		//IL_0147: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		float padding = 10f * scale;
		float left = origin.X + padding + 34f * scale + padding;
		float lineHeight = ImGui.GetTextLineHeight();
		float trailingWidth = ((trailing.Length > 0) ? ImGui.CalcTextSize(ImU8String.op_Implicit(trailing), false, -1f).X : 0f);
		float nameLimit = textRight - trailingWidth - 12f * scale - left;
		float nameTop = origin.Y + height / 2f - lineHeight - 2f * scale;
		((ImDrawListPtr)(ref drawList)).AddText(new Vector2(left, nameTop), ImGui.GetColorU32(Theme.Text), ImU8String.op_Implicit(Truncate(title, nameLimit)));
		if (trailing.Length > 0)
		{
			((ImDrawListPtr)(ref drawList)).AddText(new Vector2(textRight - trailingWidth, nameTop), ImGui.GetColorU32(Theme.TextDim), ImU8String.op_Implicit(trailing));
		}
		float detailTop = origin.Y + height / 2f + 2f * scale;
		((ImDrawListPtr)(ref drawList)).AddText(new Vector2(left, detailTop), ImGui.GetColorU32(detailColour), ImU8String.op_Implicit(Truncate(detail, textRight - left)));
		if (progress > 0)
		{
			float barLeft = left + ImGui.CalcTextSize(ImU8String.op_Implicit(detail), false, -1f).X + 10f * scale;
			if (textRight > barLeft + 24f * scale)
			{
				DrawProgress(drawList, (float)(int)progress / 100f, barLeft, textRight, detailTop, accent);
			}
		}
	}

	private static string Detail(NavTarget target)
	{
		List<string> parts = new List<string> { target.TypeLabel };
		if (!string.IsNullOrEmpty(target.StateLabel))
		{
			parts.Add(target.StateLabel);
		}
		if (target.SecondsRemaining > 0)
		{
			string clock = $"{target.SecondsRemaining / 60}:{target.SecondsRemaining % 60:D2}";
			parts.Add(target.IsStaging ? ("starts in " + clock) : (clock + " left"));
		}
		if (target.MaxParticipants > 0)
		{
			parts.Add($"{target.Participants}/{target.MaxParticipants}");
		}
		return string.Join("  -  ", parts);
	}

	private static void DrawProgress(ImDrawListPtr drawList, float fraction, float left, float right, float top, Vector4 accent)
	{
		float barHeight = 5f * UiHelpers.Scale;
		float centre = top + ImGui.GetTextLineHeight() / 2f - barHeight / 2f;
		Vector2 trackMin = new Vector2(left, centre);
		Vector2 trackMax = new Vector2(right, centre + barHeight);
		float rounding = barHeight / 2f;
		((ImDrawListPtr)(ref drawList)).AddRectFilled(trackMin, trackMax, ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.32f)), rounding);
		float clamped = Math.Clamp(fraction, 0f, 1f);
		if (clamped > 0.001f)
		{
			Vector2 fillMax = new Vector2(left + (right - left) * clamped, trackMax.Y);
			((ImDrawListPtr)(ref drawList)).AddRectFilled(trackMin, fillMax, ImGui.GetColorU32(accent), rounding);
		}
	}

	private static string Truncate(string text, float maxWidth)
	{
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		if (maxWidth <= 0f || ImGui.CalcTextSize(ImU8String.op_Implicit(text), false, -1f).X <= maxWidth)
		{
			return text;
		}
		string trimmed = text;
		ImU8String val = default(ImU8String);
		while (trimmed.Length > 1)
		{
			((ImU8String)(ref val))._002Ector(3, 1);
			((ImU8String)(ref val)).AppendFormatted<string>(trimmed);
			((ImU8String)(ref val)).AppendLiteral("...");
			if (!(ImGui.CalcTextSize(val, false, -1f).X > maxWidth))
			{
				break;
			}
			string text2 = trimmed;
			trimmed = text2.Substring(0, text2.Length - 1);
		}
		return trimmed + "...";
	}
}
