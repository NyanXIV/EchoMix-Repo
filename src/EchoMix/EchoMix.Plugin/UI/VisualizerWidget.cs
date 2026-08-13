using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace EchoMix.Plugin.UI;

public static class VisualizerWidget
{
	public enum Style
	{
		Bars,
		SmoothLine,
		FilledArea,
		MirroredBars,
		MirroredFilledArea,
		Dots,
		Blocks
	}

	private static readonly Dictionary<string, float[]> SmoothedByKey = new Dictionary<string, float[]>();

	public static bool Draw(string id, float[] spectrum, Vector2 size, Vector4? accent = null, Style style = Style.Bars, float reactivity = 1f, float mirrorCenterOffset = 0f)
	{
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_017a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0187: Unknown result type (might be due to invalid IL or missing references)
		//IL_0194: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bf: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cc: Unknown result type (might be due to invalid IL or missing references)
		Vector4 accentColor = accent ?? Theme.CyanAccent;
		ImGuiIOPtr iO = ImGui.GetIO();
		float dt = ((ImGuiIOPtr)(ref iO)).DeltaTime;
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		Vector2 origin = ImGui.GetCursorScreenPos();
		bool clicked = ImGui.InvisibleButton(ImU8String.op_Implicit("##visualizer" + id), size, (ImGuiButtonFlags)0);
		((ImDrawListPtr)(ref drawList)).AddRectFilled(origin, origin + size, ImGui.GetColorU32(Theme.Panel), 8f);
		int bands = spectrum.Length;
		if (bands == 0)
		{
			return clicked;
		}
		if (!SmoothedByKey.TryGetValue(id, out float[] smoothed) || smoothed.Length != bands)
		{
			smoothed = new float[bands];
			SmoothedByKey[id] = smoothed;
		}
		for (int i = 0; i < bands; i++)
		{
			float bandT = ((bands > 1) ? ((float)i / (float)(bands - 1)) : 0f);
			float baseSensitivity = 6f * (1f + bandT * bandT * 9f);
			float target = Math.Clamp(spectrum[i] * baseSensitivity, 0f, 1f);
			if (reactivity != 1f)
			{
				target = MathF.Pow(target, 1f / MathF.Max(0.05f, reactivity));
			}
			float speed = ((smoothed[i] > target) ? 8f : 24f);
			smoothed[i] = UiHelpers.Lerp(smoothed[i], target, speed, dt);
		}
		switch (style)
		{
		case Style.Bars:
			DrawBars(drawList, origin, size, smoothed, accentColor);
			break;
		case Style.SmoothLine:
			DrawSmoothLine(drawList, origin, size, smoothed, accentColor);
			break;
		case Style.FilledArea:
			DrawFilledArea(drawList, origin, size, smoothed, accentColor);
			break;
		case Style.MirroredBars:
			DrawMirroredBars(drawList, origin, size, smoothed, accentColor, mirrorCenterOffset);
			break;
		case Style.MirroredFilledArea:
			DrawMirroredFilledArea(drawList, origin, size, smoothed, accentColor, mirrorCenterOffset);
			break;
		case Style.Dots:
			DrawDots(drawList, origin, size, smoothed, accentColor);
			break;
		case Style.Blocks:
			DrawBlocks(drawList, origin, size, smoothed, accentColor);
			break;
		}
		return clicked;
	}

	private static void DrawBars(ImDrawListPtr drawList, Vector2 origin, Vector2 size, float[] smoothed, Vector4 accentColor)
	{
		int bands = smoothed.Length;
		float barWidth = (size.X - 3f * (float)(bands - 1)) / (float)bands;
		float barRounding = Math.Min(4f, barWidth / 2f);
		for (int i = 0; i < bands; i++)
		{
			float barHeight = Math.Max(2f, smoothed[i] * size.Y);
			float x = origin.X + (float)i * (barWidth + 3f);
			Vector2 top = new Vector2(x, origin.Y + size.Y - barHeight);
			Vector2 bottom = new Vector2(x + barWidth, origin.Y + size.Y);
			Vector4 color = Vector4.Lerp(accentColor, Theme.Accent, (float)i / (float)bands);
			((ImDrawListPtr)(ref drawList)).AddRectFilled(top, bottom, ImGui.GetColorU32(color), barRounding);
			Vector2 capTop = top;
			Vector2 capBottom = new Vector2(bottom.X, top.Y + Math.Min(3f, barHeight));
			((ImDrawListPtr)(ref drawList)).AddRectFilled(capTop, capBottom, ImGui.GetColorU32(Vector4.Lerp(color, Vector4.One, 0.5f)), barRounding);
		}
	}

	private static void DrawSmoothLine(ImDrawListPtr drawList, Vector2 origin, Vector2 size, float[] smoothed, Vector4 accentColor)
	{
		int bands = smoothed.Length;
		Vector2[] points = new Vector2[bands];
		for (int i = 0; i < bands; i++)
		{
			float x = origin.X + ((float)i + 0.5f) / (float)bands * size.X;
			float y = origin.Y + size.Y - smoothed[i] * size.Y;
			points[i] = new Vector2(x, y);
		}
		uint lineColor = ImGui.GetColorU32(accentColor);
		for (int j = 0; j < bands - 1; j++)
		{
			((ImDrawListPtr)(ref drawList)).AddLine(points[j], points[j + 1], lineColor, 2.5f);
		}
		uint dotColor = ImGui.GetColorU32(Vector4.Lerp(accentColor, Vector4.One, 0.5f));
		for (int k = 0; k < bands; k++)
		{
			((ImDrawListPtr)(ref drawList)).AddCircleFilled(points[k], 2.5f, dotColor);
		}
	}

	private static void DrawFilledArea(ImDrawListPtr drawList, Vector2 origin, Vector2 size, float[] smoothed, Vector4 accentColor)
	{
		int bands = smoothed.Length;
		Vector2[] points = new Vector2[bands];
		for (int i = 0; i < bands; i++)
		{
			float x = origin.X + ((float)i + 0.5f) / (float)bands * size.X;
			float y = origin.Y + size.Y - smoothed[i] * size.Y;
			points[i] = new Vector2(x, y);
		}
		float baseline = origin.Y + size.Y;
		uint fillColor = ImGui.GetColorU32(new Vector4(accentColor.X, accentColor.Y, accentColor.Z, 0.35f));
		for (int j = 0; j < bands - 1; j++)
		{
			((ImDrawListPtr)(ref drawList)).AddQuadFilled(points[j], points[j + 1], new Vector2(points[j + 1].X, baseline), new Vector2(points[j].X, baseline), fillColor);
		}
		uint lineColor = ImGui.GetColorU32(accentColor);
		for (int k = 0; k < bands - 1; k++)
		{
			((ImDrawListPtr)(ref drawList)).AddLine(points[k], points[k + 1], lineColor, 2.5f);
		}
	}

	private static void DrawMirroredBars(ImDrawListPtr drawList, Vector2 origin, Vector2 size, float[] smoothed, Vector4 accentColor, float mirrorCenterOffset)
	{
		int bands = smoothed.Length;
		float barWidth = (size.X - 3f * (float)(bands - 1)) / (float)bands;
		float barRounding = Math.Min(4f, barWidth / 2f);
		float centerY = origin.Y + size.Y / 2f + mirrorCenterOffset;
		for (int i = 0; i < bands; i++)
		{
			float halfHeight = Math.Max(1f, smoothed[i] * size.Y / 2f);
			float x = origin.X + (float)i * (barWidth + 3f);
			Vector2 top = new Vector2(x, centerY - halfHeight);
			Vector2 bottom = new Vector2(x + barWidth, centerY + halfHeight);
			Vector4 color = Vector4.Lerp(accentColor, Theme.Accent, (float)i / (float)bands);
			((ImDrawListPtr)(ref drawList)).AddRectFilled(top, bottom, ImGui.GetColorU32(color), barRounding);
		}
	}

	private static void DrawMirroredFilledArea(ImDrawListPtr drawList, Vector2 origin, Vector2 size, float[] smoothed, Vector4 accentColor, float mirrorCenterOffset)
	{
		int bands = smoothed.Length;
		float centerY = origin.Y + size.Y / 2f + mirrorCenterOffset;
		Vector2[] topPoints = new Vector2[bands];
		Vector2[] bottomPoints = new Vector2[bands];
		for (int i = 0; i < bands; i++)
		{
			float x = origin.X + ((float)i + 0.5f) / (float)bands * size.X;
			float halfHeight = smoothed[i] * size.Y / 2f;
			topPoints[i] = new Vector2(x, centerY - halfHeight);
			bottomPoints[i] = new Vector2(x, centerY + halfHeight);
		}
		uint fillColor = ImGui.GetColorU32(new Vector4(accentColor.X, accentColor.Y, accentColor.Z, 0.35f));
		for (int j = 0; j < bands - 1; j++)
		{
			((ImDrawListPtr)(ref drawList)).AddQuadFilled(topPoints[j], topPoints[j + 1], bottomPoints[j + 1], bottomPoints[j], fillColor);
		}
		uint lineColor = ImGui.GetColorU32(accentColor);
		for (int k = 0; k < bands - 1; k++)
		{
			((ImDrawListPtr)(ref drawList)).AddLine(topPoints[k], topPoints[k + 1], lineColor, 2f);
			((ImDrawListPtr)(ref drawList)).AddLine(bottomPoints[k], bottomPoints[k + 1], lineColor, 2f);
		}
	}

	private static void DrawDots(ImDrawListPtr drawList, Vector2 origin, Vector2 size, float[] smoothed, Vector4 accentColor)
	{
		int bands = smoothed.Length;
		uint dotColor = ImGui.GetColorU32(accentColor);
		uint glowColor = ImGui.GetColorU32(new Vector4(accentColor.X, accentColor.Y, accentColor.Z, 0.25f));
		for (int i = 0; i < bands; i++)
		{
			float x = origin.X + ((float)i + 0.5f) / (float)bands * size.X;
			float y = origin.Y + size.Y - smoothed[i] * size.Y;
			float radius = 2f + smoothed[i] * 7f;
			((ImDrawListPtr)(ref drawList)).AddCircleFilled(new Vector2(x, y), radius * 1.8f, glowColor);
			((ImDrawListPtr)(ref drawList)).AddCircleFilled(new Vector2(x, y), radius, dotColor);
		}
	}

	private static void DrawBlocks(ImDrawListPtr drawList, Vector2 origin, Vector2 size, float[] smoothed, Vector4 accentColor)
	{
		int bands = smoothed.Length;
		float barWidth = (size.X - 3f * (float)(bands - 1)) / (float)bands;
		float barRounding = Math.Min(3f, barWidth / 2f);
		float cellHeight = (size.Y - 22f) / 12f;
		for (int i = 0; i < bands; i++)
		{
			float x = origin.X + (float)i * (barWidth + 3f);
			int litCells = Math.Clamp((int)MathF.Ceiling(smoothed[i] * 12f), 0, 12);
			for (int c = 0; c < 12; c++)
			{
				float cellBottom = origin.Y + size.Y - (float)c * (cellHeight + 2f);
				float cellTop = cellBottom - cellHeight;
				Vector4 color = ((c < litCells) ? Vector4.Lerp(accentColor, Theme.Accent, (float)c / 12f) : new Vector4(accentColor.X, accentColor.Y, accentColor.Z, 0.08f));
				((ImDrawListPtr)(ref drawList)).AddRectFilled(new Vector2(x, cellTop), new Vector2(x + barWidth, cellBottom), ImGui.GetColorU32(color), barRounding);
			}
		}
	}
}
