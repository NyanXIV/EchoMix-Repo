using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace EchoGlam.UI;

public static class Theme
{
	public static readonly Vector4 Background = new Vector4(0.07f, 0.07f, 0.09f, 1f);

	public static readonly Vector4 Panel = new Vector4(0.11f, 0.11f, 0.14f, 1f);

	public static readonly Vector4 Text = new Vector4(0.92f, 0.92f, 0.95f, 1f);

	public static readonly Vector4 Border = new Vector4(0.25f, 0.25f, 0.3f, 0.5f);

	public static readonly Vector4 TextDim = new Vector4(0.62f, 0.62f, 0.7f, 1f);

	public static readonly Vector4 TextDisabled = new Vector4(0.4f, 0.4f, 0.46f, 1f);

	public static readonly Vector4 DefaultAccent = new Vector4(0.9f, 0.44f, 0.76f, 1f);

	public static readonly (string Name, Vector4 Colour)[] Presets = new(string, Vector4)[6]
	{
		("Orchid", DefaultAccent),
		("Rose", new Vector4(0.98f, 0.46f, 0.52f, 1f)),
		("Violet", new Vector4(0.72f, 0.48f, 0.98f, 1f)),
		("Champagne", new Vector4(0.96f, 0.84f, 0.58f, 1f)),
		("Jade", new Vector4(0.34f, 0.86f, 0.68f, 1f)),
		("Ice", new Vector4(0.52f, 0.76f, 0.98f, 1f))
	};

	public static readonly Vector4 Warning = new Vector4(0.98f, 0.74f, 0.28f, 1f);

	public static readonly Vector4 Bad = new Vector4(0.95f, 0.42f, 0.42f, 1f);

	public static readonly Vector4 Good = new Vector4(0.44f, 0.88f, 0.52f, 1f);

	public static readonly Vector4 Favourite = new Vector4(0.98f, 0.78f, 0.32f, 1f);

	public static readonly Vector4 Vote = new Vector4(0.96f, 0.4f, 0.48f, 1f);

	private const int StyleVarCount = 7;

	public static Vector4 Accent { get; private set; } = DefaultAccent;

	public static Vector4 AccentHover { get; private set; } = Vector4.Lerp(DefaultAccent, Vector4.One, 0.3f);

	public static Vector4 AccentActive { get; private set; } = new Vector4(DefaultAccent.X * 0.7f, DefaultAccent.Y * 0.7f, DefaultAccent.Z * 0.7f, 1f);

	public static Vector4 AccentSoft { get; private set; } = new Vector4(DefaultAccent.X, DefaultAccent.Y, DefaultAccent.Z, 0.35f);

	public static float CardRounding => 12f * UiHelpers.Scale;

	public static void ApplyAccent(Vector4 accent)
	{
		Accent = new Vector4(accent.X, accent.Y, accent.Z, 1f);
		AccentHover = Vector4.Lerp(Accent, Vector4.One, 0.3f);
		AccentActive = new Vector4(Accent.X * 0.7f, Accent.Y * 0.7f, Accent.Z * 0.7f, 1f);
		AccentSoft = new Vector4(Accent.X, Accent.Y, Accent.Z, 0.35f);
	}

	public static Vector4 Tinted(float amount)
	{
		return Vector4.Lerp(Panel, Accent, amount);
	}

	public static int Push()
	{
		//IL_02ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b0: Unknown result type (might be due to invalid IL or missing references)
		int count = 0;
		Color((ImGuiCol)2, Background, ref count);
		Color((ImGuiCol)3, Panel, ref count);
		Color((ImGuiCol)4, Background, ref count);
		Color((ImGuiCol)0, Text, ref count);
		Color((ImGuiCol)21, Tinted(0.1f), ref count);
		Color((ImGuiCol)22, Tinted(0.2f), ref count);
		Color((ImGuiCol)23, Tinted(0.32f), ref count);
		Color((ImGuiCol)7, Tinted(0.05f), ref count);
		Color((ImGuiCol)8, Tinted(0.14f), ref count);
		Color((ImGuiCol)9, Tinted(0.22f), ref count);
		Color((ImGuiCol)19, Accent, ref count);
		Color((ImGuiCol)20, AccentHover, ref count);
		Color((ImGuiCol)18, Accent, ref count);
		Color((ImGuiCol)24, Tinted(0.18f), ref count);
		Color((ImGuiCol)25, Tinted(0.26f), ref count);
		Color((ImGuiCol)26, Tinted(0.34f), ref count);
		Color((ImGuiCol)33, Tinted(0.04f), ref count);
		Color((ImGuiCol)34, Tinted(0.18f), ref count);
		Color((ImGuiCol)35, Tinted(0.3f), ref count);
		Color((ImGuiCol)1, TextDisabled, ref count);
		Color((ImGuiCol)10, Background, ref count);
		Color((ImGuiCol)11, Panel, ref count);
		Color((ImGuiCol)5, new Vector4(Accent.X, Accent.Y, Accent.Z, 0.55f), ref count);
		Color((ImGuiCol)44, Panel, ref count);
		Color((ImGuiCol)46, Border, ref count);
		Color((ImGuiCol)45, Border, ref count);
		Color((ImGuiCol)14, new Vector4(0f, 0f, 0f, 0.2f), ref count);
		Color((ImGuiCol)15, Tinted(0.22f), ref count);
		Color((ImGuiCol)16, Tinted(0.32f), ref count);
		Color((ImGuiCol)17, Tinted(0.42f), ref count);
		Color((ImGuiCol)30, new Vector4(0f, 0f, 0f, 0f), ref count);
		Color((ImGuiCol)31, new Vector4(Accent.X, Accent.Y, Accent.Z, 0.45f), ref count);
		Color((ImGuiCol)32, new Vector4(Accent.X, Accent.Y, Accent.Z, 0.8f), ref count);
		float scale = UiHelpers.Scale;
		ImGuiStylePtr style = ImGui.GetStyle();
		ImGui.PushStyleVar((ImGuiStyleVar)1, Vector2.Max(((ImGuiStylePtr)(ref style)).WindowPadding, new Vector2(8f, 8f) * scale));
		ImGui.PushStyleVar((ImGuiStyleVar)2, 8f * scale);
		ImGui.PushStyleVar((ImGuiStyleVar)11, 6f * scale);
		ImGui.PushStyleVar((ImGuiStyleVar)20, 6f * scale);
		ImGui.PushStyleVar((ImGuiStyleVar)6, 6f * scale);
		ImGui.PushStyleVar((ImGuiStyleVar)8, 6f * scale);
		ImGui.PushStyleVar((ImGuiStyleVar)9, 1.5f * scale);
		return count;
	}

	public static void Pop(int colorCount)
	{
		ImGui.PopStyleVar(7);
		ImGui.PopStyleColor(colorCount);
	}

	private static void Color(ImGuiCol slot, Vector4 value, ref int count)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		ImGui.PushStyleColor(slot, value);
		count++;
	}

	public static void BeginCard(string id, Vector2 size, Vector4? accent = null, Vector4? gradientTint = null)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ff: Unknown result type (might be due to invalid IL or missing references)
		Vector2 pos = ImGui.GetCursorScreenPos();
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		float scale = UiHelpers.Scale;
		for (int i = 3; i >= 1; i--)
		{
			Vector2 offset = new Vector2(0f, (float)i * 2f * scale);
			((ImDrawListPtr)(ref drawList)).AddRectFilled(pos + offset, pos + size + offset, ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.05f * (float)i)), CardRounding);
		}
		((ImDrawListPtr)(ref drawList)).AddRectFilled(pos, pos + size, ImGui.GetColorU32(Panel), CardRounding);
		if (gradientTint.HasValue)
		{
			Vector4 tint = gradientTint.GetValueOrDefault();
			uint topColor = ImGui.GetColorU32(Vector4.Lerp(Panel, tint, 0.24f));
			uint panelU32 = ImGui.GetColorU32(Panel);
			float fadeBottom = pos.Y + MathF.Min(size.Y * 0.55f, size.Y);
			((ImDrawListPtr)(ref drawList)).AddRectFilled(pos, pos + new Vector2(size.X, CardRounding), topColor, CardRounding, (ImDrawFlags)48);
			((ImDrawListPtr)(ref drawList)).AddRectFilledMultiColor(pos + new Vector2(0f, CardRounding), new Vector2(pos.X + size.X, fadeBottom), topColor, topColor, panelU32, panelU32);
		}
		Vector4 vector;
		if (accent.HasValue)
		{
			Vector4 a = accent.GetValueOrDefault();
			vector = new Vector4(a.X, a.Y, a.Z, 0.55f);
		}
		else
		{
			vector = Border;
		}
		Vector4 borderColor = vector;
		((ImDrawListPtr)(ref drawList)).AddRect(pos, pos + size, ImGui.GetColorU32(borderColor), CardRounding, (ImDrawFlags)0, ((!accent.HasValue) ? 1.2f : 1.6f) * scale);
		ImGui.PushStyleColor((ImGuiCol)3, new Vector4(0f, 0f, 0f, 0f));
		ImGui.PushStyleColor((ImGuiCol)5, new Vector4(0f, 0f, 0f, 0f));
		ImGui.BeginChild(ImU8String.op_Implicit(id), size, false, (ImGuiWindowFlags)8);
		ImGui.SetCursorPos(ImGui.GetCursorPos() + new Vector2(14f, 12f) * scale);
		ImGui.BeginGroup();
	}

	public static void EndCard()
	{
		ImGui.EndGroup();
		ImGui.EndChild();
		ImGui.PopStyleColor(2);
	}

	public static void SectionHeader(string label, float tracking = 1.6f, float? ruleWidth = null)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d4: Unknown result type (might be due to invalid IL or missing references)
		string text = label.ToUpperInvariant();
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		Vector2 origin = ImGui.GetCursorScreenPos();
		float lineHeight = ImGui.GetTextLineHeight();
		float scale = UiHelpers.Scale;
		float tickWidth = 3f * scale;
		tracking *= scale;
		float tickTop = origin.Y + lineHeight * 0.18f;
		((ImDrawListPtr)(ref drawList)).AddRectFilled(new Vector2(origin.X, tickTop), new Vector2(origin.X + tickWidth, tickTop + lineHeight * 0.64f), ImGui.GetColorU32(Accent), 1.5f * scale);
		float x = origin.X + tickWidth + 8f * scale;
		uint colour = ImGui.GetColorU32(TextDim);
		string text2 = text;
		for (int i = 0; i < text2.Length; i++)
		{
			string glyph = text2[i].ToString();
			((ImDrawListPtr)(ref drawList)).AddText(new Vector2(x, origin.Y), colour, ImU8String.op_Implicit(glyph));
			x += ImGui.CalcTextSize(ImU8String.op_Implicit(glyph), false, -1f).X + tracking;
		}
		float ruleStart = x + 10f * scale;
		float ruleEnd = origin.X + (ruleWidth ?? ImGui.GetContentRegionAvail().X);
		if (ruleEnd > ruleStart + 12f * scale)
		{
			float y = origin.Y + lineHeight / 2f;
			((ImDrawListPtr)(ref drawList)).AddRectFilledMultiColor(new Vector2(ruleStart, y), new Vector2(ruleEnd, y + 1f * scale), ImGui.GetColorU32(new Vector4(Border.X, Border.Y, Border.Z, 0.75f)), ImGui.GetColorU32(new Vector4(Border.X, Border.Y, Border.Z, 0f)), ImGui.GetColorU32(new Vector4(Border.X, Border.Y, Border.Z, 0f)), ImGui.GetColorU32(new Vector4(Border.X, Border.Y, Border.Z, 0.75f)));
		}
		ImGui.Dummy(new Vector2(0f, lineHeight));
	}

	public static void Stat(string label, string value, Vector4? valueColor = null)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		ImGui.TextColored(ref TextDim, ImU8String.op_Implicit(label));
		Vector4 vector = valueColor ?? Text;
		ImGui.TextColored(ref vector, ImU8String.op_Implicit(value));
	}

	public static int PushTableStyle()
	{
		int count = 0;
		Color((ImGuiCol)47, new Vector4(0f, 0f, 0f, 0f), ref count);
		Color((ImGuiCol)48, new Vector4(1f, 1f, 1f, 0.022f), ref count);
		Color((ImGuiCol)44, new Vector4(0f, 0f, 0f, 0.22f), ref count);
		Color((ImGuiCol)46, new Vector4(Border.X, Border.Y, Border.Z, 0.28f), ref count);
		Color((ImGuiCol)45, new Vector4(Accent.X, Accent.Y, Accent.Z, 0.35f), ref count);
		ImGui.PushStyleVar((ImGuiStyleVar)16, new Vector2(8f, 5f) * UiHelpers.Scale);
		return count;
	}

	public static void PopTableStyle(int colorCount)
	{
		ImGui.PopStyleVar();
		ImGui.PopStyleColor(colorCount);
	}
}
