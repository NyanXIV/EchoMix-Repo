using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace EchoMix.Plugin.UI;

public static class Theme
{
	public static readonly Vector4 Background = new Vector4(0.07f, 0.07f, 0.09f, 1f);

	public static readonly Vector4 Panel = new Vector4(0.11f, 0.11f, 0.14f, 1f);

	public static readonly Vector4 Accent = new Vector4(0.55f, 0.35f, 0.95f, 1f);

	public static readonly Vector4 AccentHover = new Vector4(0.65f, 0.45f, 1f, 1f);

	public static readonly Vector4 AccentActive = new Vector4(0.45f, 0.25f, 0.85f, 1f);

	public static readonly Vector4 Text = new Vector4(0.92f, 0.92f, 0.95f, 1f);

	public static readonly Vector4 FieldBg = new Vector4(0.045f, 0.045f, 0.055f, 1f);

	public static Vector4 CyanAccent = new Vector4(0.25f, 0.85f, 0.95f, 1f);

	public static Vector4 OrangeAccent = new Vector4(1f, 0.6f, 0.15f, 1f);

	public static readonly Vector4 Border = new Vector4(0.25f, 0.25f, 0.3f, 0.5f);

	public static readonly Vector4 FixedCyan = new Vector4(0.25f, 0.85f, 0.95f, 1f);

	public static readonly Vector4 FixedOrange = new Vector4(1f, 0.6f, 0.15f, 1f);

	public static Vector4 NeutralAccent = Vector4.Lerp(CyanAccent, OrangeAccent, 0.5f);

	public static Vector4 NeutralAccentHover = Vector4.Lerp(NeutralAccent, Vector4.One, 0.3f);

	public static Vector4 NeutralAccentActive = new Vector4(NeutralAccent.X * 0.7f, NeutralAccent.Y * 0.7f, NeutralAccent.Z * 0.7f, 1f);

	private const float CardRounding = 12f;

	public static void ApplyCustomColors(Vector4 deckA, Vector4 deckB, Vector4 blend)
	{
		CyanAccent = deckA;
		OrangeAccent = deckB;
		NeutralAccent = blend;
		NeutralAccentHover = Vector4.Lerp(NeutralAccent, Vector4.One, 0.3f);
		NeutralAccentActive = new Vector4(NeutralAccent.X * 0.7f, NeutralAccent.Y * 0.7f, NeutralAccent.Z * 0.7f, 1f);
	}

	public static int Push()
	{
		int count = 0;
		Color((ImGuiCol)2, Background, ref count);
		Color((ImGuiCol)3, Panel, ref count);
		Color((ImGuiCol)4, Panel, ref count);
		Color((ImGuiCol)0, Text, ref count);
		Color((ImGuiCol)21, NeutralAccent, ref count);
		Color((ImGuiCol)22, NeutralAccentHover, ref count);
		Color((ImGuiCol)23, NeutralAccentActive, ref count);
		Color((ImGuiCol)7, FieldBg, ref count);
		Color((ImGuiCol)8, NeutralAccentHover, ref count);
		Color((ImGuiCol)9, NeutralAccentActive, ref count);
		Color((ImGuiCol)19, CyanAccent, ref count);
		Color((ImGuiCol)20, NeutralAccentHover, ref count);
		Color((ImGuiCol)18, CyanAccent, ref count);
		Color((ImGuiCol)24, NeutralAccent, ref count);
		Color((ImGuiCol)25, NeutralAccentHover, ref count);
		Color((ImGuiCol)26, NeutralAccentActive, ref count);
		Color((ImGuiCol)33, Panel, ref count);
		Color((ImGuiCol)34, NeutralAccentHover, ref count);
		Color((ImGuiCol)35, NeutralAccent, ref count);
		Color((ImGuiCol)10, Background, ref count);
		Color((ImGuiCol)11, Panel, ref count);
		Color((ImGuiCol)5, Border, ref count);
		ImGui.PushStyleVar((ImGuiStyleVar)2, 8f);
		ImGui.PushStyleVar((ImGuiStyleVar)11, 6f);
		ImGui.PushStyleVar((ImGuiStyleVar)20, 6f);
		ImGui.PushStyleVar((ImGuiStyleVar)6, 6f);
		ImGui.PushStyleVar((ImGuiStyleVar)8, 6f);
		ImGui.PushStyleVar((ImGuiStyleVar)12, 1f);
		return count;
	}

	public static void Pop(int colorCount)
	{
		ImGui.PopStyleVar(6);
		ImGui.PopStyleColor(colorCount);
	}

	private static void Color(ImGuiCol slot, Vector4 value, ref int count)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		ImGui.PushStyleColor(slot, value);
		count++;
	}

	public static void BeginCard(string id, Vector2 size, float glow = 0f, Vector4? glowColor = null, float fontScale = 1f, Vector4? gradientTint = null)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0225: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b7: Unknown result type (might be due to invalid IL or missing references)
		Vector2 pos = ImGui.GetCursorScreenPos();
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		for (int i = 3; i >= 1; i--)
		{
			Vector2 offset = new Vector2(0f, (float)i * 2f);
			float alpha = 0.05f * (float)i;
			((ImDrawListPtr)(ref drawList)).AddRectFilled(pos + offset, pos + size + offset, ImGui.GetColorU32(new Vector4(0f, 0f, 0f, alpha)), 12f);
		}
		((ImDrawListPtr)(ref drawList)).AddRectFilled(pos, pos + size, ImGui.GetColorU32(Panel), 12f);
		if (gradientTint.HasValue)
		{
			Vector4 tint = gradientTint.GetValueOrDefault();
			uint topColorU32 = ImGui.GetColorU32(Vector4.Lerp(Panel, tint, 0.24f));
			uint panelU32 = ImGui.GetColorU32(Panel);
			float fadeBottom = pos.Y + MathF.Min(size.Y * 0.55f, size.Y);
			((ImDrawListPtr)(ref drawList)).AddRectFilled(pos, pos + new Vector2(size.X, 12f), topColorU32, 12f, (ImDrawFlags)48);
			((ImDrawListPtr)(ref drawList)).AddRectFilledMultiColor(pos + new Vector2(0f, 12f), new Vector2(pos.X + size.X, fadeBottom), topColorU32, topColorU32, panelU32, panelU32);
		}
		if (glow > 0.01f)
		{
			Vector4 baseColor = glowColor ?? CyanAccent;
			Vector4 litColor = new Vector4(baseColor.X, baseColor.Y, baseColor.Z, glow * 0.9f);
			((ImDrawListPtr)(ref drawList)).AddRect(pos, pos + size, ImGui.GetColorU32(litColor), 12f, (ImDrawFlags)0, 1.5f + glow * 2f);
			DrawChasingHighlight(drawList, pos, size, glow);
		}
		else
		{
			((ImDrawListPtr)(ref drawList)).AddRect(pos, pos + size, ImGui.GetColorU32(Border), 12f, (ImDrawFlags)0, 1.2f);
		}
		ImGui.PushStyleColor((ImGuiCol)3, new Vector4(0f, 0f, 0f, 0f));
		ImGui.PushStyleColor((ImGuiCol)5, new Vector4(0f, 0f, 0f, 0f));
		ImGui.BeginChild(ImU8String.op_Implicit(id), size, false, (ImGuiWindowFlags)8);
		ImGui.SetWindowFontScale(fontScale);
		ImGui.SetCursorPos(ImGui.GetCursorPos() + new Vector2(14f, 12f));
		ImGui.BeginGroup();
	}

	public static void EndCard()
	{
		ImGui.EndGroup();
		ImGui.EndChild();
		ImGui.PopStyleColor(2);
	}

	private static void DrawChasingHighlight(ImDrawListPtr drawList, Vector2 pos, Vector2 size, float glow)
	{
		float r = MathF.Min(12f, MathF.Min(size.X, size.Y) / 2f);
		float headT = (float)(ImGui.GetTime() * 0.3499999940395355 % 1.0);
		for (int i = 0; i < 7; i++)
		{
			float t = headT - (float)i * 0.018f;
			float trailAlpha = glow * MathF.Pow(1f - (float)i / 7f, 1.5f);
			Vector2 dotPos = RoundedRectPerimeterPoint(pos, size, r, t);
			float dotRadius = MathF.Max(1f, 3.5f - (float)i * 0.3f);
			if (i == 0)
			{
				((ImDrawListPtr)(ref drawList)).AddCircleFilled(dotPos, dotRadius * 2f, ImGui.GetColorU32(new Vector4(1f, 1f, 1f, trailAlpha * 0.35f)));
			}
			((ImDrawListPtr)(ref drawList)).AddCircleFilled(dotPos, dotRadius, ImGui.GetColorU32(new Vector4(1f, 1f, 1f, trailAlpha)));
		}
	}

	internal static Vector2 RoundedRectPerimeterPoint(Vector2 pos, Vector2 size, float r, float t)
	{
		float straightX = size.X - 2f * r;
		float straightY = size.Y - 2f * r;
		float arcLen = r * (float)Math.PI / 2f;
		float perimeter = 2f * straightX + 2f * straightY + 4f * arcLen;
		float d = (t % 1f + 1f) % 1f * perimeter;
		if (d < straightX)
		{
			return new Vector2(pos.X + r + d, pos.Y);
		}
		d -= straightX;
		if (d < arcLen)
		{
			float a = -(float)Math.PI / 2f + d / arcLen * ((float)Math.PI / 2f);
			return new Vector2(pos.X + size.X - r, pos.Y + r) + new Vector2(MathF.Cos(a), MathF.Sin(a)) * r;
		}
		d -= arcLen;
		if (d < straightY)
		{
			return new Vector2(pos.X + size.X, pos.Y + r + d);
		}
		d -= straightY;
		if (d < arcLen)
		{
			float a2 = d / arcLen * ((float)Math.PI / 2f);
			return new Vector2(pos.X + size.X - r, pos.Y + size.Y - r) + new Vector2(MathF.Cos(a2), MathF.Sin(a2)) * r;
		}
		d -= arcLen;
		if (d < straightX)
		{
			return new Vector2(pos.X + size.X - r - d, pos.Y + size.Y);
		}
		d -= straightX;
		if (d < arcLen)
		{
			float a3 = (float)Math.PI / 2f + d / arcLen * ((float)Math.PI / 2f);
			return new Vector2(pos.X + r, pos.Y + size.Y - r) + new Vector2(MathF.Cos(a3), MathF.Sin(a3)) * r;
		}
		d -= arcLen;
		if (d < straightY)
		{
			return new Vector2(pos.X, pos.Y + size.Y - r - d);
		}
		d -= straightY;
		float aLast = (float)Math.PI + d / arcLen * ((float)Math.PI / 2f);
		return new Vector2(pos.X + r, pos.Y + r) + new Vector2(MathF.Cos(aLast), MathF.Sin(aLast)) * r;
	}
}
