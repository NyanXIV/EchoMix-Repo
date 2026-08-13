using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;

namespace EchoSim.UI;

public static class UiHelpers
{
	public const float DesignFontSize = 17f;

	private static float scale = 1f;

	public const float IconDrawScale = 0.82f;

	private const float TooltipWidthInChars = 52f;

	public static float Scale => scale;

	public static float WindowSizeCompensation
	{
		get
		{
			//IL_0000: Unknown result type (might be due to invalid IL or missing references)
			//IL_0005: Unknown result type (might be due to invalid IL or missing references)
			try
			{
				ImGuiIOPtr iO = ImGui.GetIO();
				float globalScale = ((ImGuiIOPtr)(ref iO)).FontGlobalScale;
				return (globalScale > 0f) ? (1f / globalScale) : 1f;
			}
			catch
			{
				return 1f;
			}
		}
	}

	public static void SampleScale()
	{
		try
		{
			float size = ImGui.GetFontSize();
			scale = ((size > 0f) ? Math.Clamp(size / 17f, 1f, 3f) : 1f);
		}
		catch
		{
			scale = 1f;
		}
	}

	public static float S(float px)
	{
		return px * scale;
	}

	public static Vector2 S(Vector2 size)
	{
		return size * scale;
	}

	public static float Lerp(float current, float target, float speed, float deltaTime)
	{
		float t = 1f - MathF.Exp((0f - speed) * deltaTime);
		return current + (target - current) * t;
	}

	public static float EaseOutCubic(float t)
	{
		float clamped = Math.Clamp(t, 0f, 1f);
		float inverse = 1f - clamped;
		return 1f - inverse * inverse * inverse;
	}

	public static void DrawScaledIcon(ImDrawListPtr drawList, FontAwesomeIcon icon, Vector2 center, uint color)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		string glyph = FontAwesomeExtensions.ToIconString(icon);
		ImFontPtr font = ImGui.GetFont();
		float drawFontSize = ImGui.GetFontSize() * 0.82f;
		ImFontGlyphPtr glyphInfo = ImGui.FindGlyph(font, (ushort)glyph[0]);
		if (!((ImFontGlyphPtr)(ref glyphInfo)).IsNull && ((ImFontPtr)(ref font)).FontSize > 0f)
		{
			float inkScale = drawFontSize / ((ImFontPtr)(ref font)).FontSize;
			Vector2 inkMin = new Vector2(((ImFontGlyphPtr)(ref glyphInfo)).X0, ((ImFontGlyphPtr)(ref glyphInfo)).Y0) * inkScale;
			Vector2 inkMax = new Vector2(((ImFontGlyphPtr)(ref glyphInfo)).X1, ((ImFontGlyphPtr)(ref glyphInfo)).Y1) * inkScale;
			((ImDrawListPtr)(ref drawList)).AddText(font, drawFontSize, center - (inkMin + inkMax) / 2f, color, ImU8String.op_Implicit(glyph), 0f);
		}
		else
		{
			Vector2 scaledSize = ImGui.CalcTextSize(ImU8String.op_Implicit(glyph), false, -1f) * 0.82f;
			((ImDrawListPtr)(ref drawList)).AddText(font, drawFontSize, center - scaledSize / 2f, color, ImU8String.op_Implicit(glyph), 0f);
		}
	}

	public static void AddRoundedTriangle(ImDrawListPtr drawList, Vector2 a, Vector2 b, Vector2 c, float rounding, uint colour)
	{
		Vector2[] points = new Vector2[3] { a, b, c };
		for (int i = 0; i < 3; i++)
		{
			Vector2 current = points[i];
			Vector2 previous = points[(i + 2) % 3];
			Vector2 next = points[(i + 1) % 3];
			Vector2 toPrevious = Vector2.Normalize(previous - current);
			Vector2 toNext = Vector2.Normalize(next - current);
			float limit = MathF.Min(Vector2.Distance(current, previous), Vector2.Distance(current, next)) * 0.5f;
			float radius = MathF.Min(rounding, limit);
			((ImDrawListPtr)(ref drawList)).PathLineTo(current + toPrevious * radius);
			((ImDrawListPtr)(ref drawList)).PathBezierQuadraticCurveTo(current, current + toNext * radius, 0);
		}
		((ImDrawListPtr)(ref drawList)).PathFillConvex(colour);
	}

	public static void DrawTrendArrow(ImDrawListPtr drawList, Vector2 centre, float width, float height, bool up, Vector4 colour, float appear = 1f)
	{
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_013c: Unknown result type (might be due to invalid IL or missing references)
		float eased = EaseOutCubic(appear);
		float travel = (1f - eased) * 5f;
		Vector2 origin = centre + new Vector2(0f, up ? travel : (0f - travel));
		float apexY = (up ? (origin.Y - height / 2f) : (origin.Y + height / 2f));
		float baseY = (up ? (origin.Y + height / 2f) : (origin.Y - height / 2f));
		Vector2 apex = new Vector2(origin.X, apexY);
		Vector2 left = new Vector2(origin.X - width / 2f, baseY);
		Vector2 right = new Vector2(origin.X + width / 2f, baseY);
		float rounding = MathF.Max(1.2f, width * 0.22f);
		float alpha = colour.W * eased;
		AddRoundedTriangle(drawList, apex + new Vector2(0f, 1f), left + new Vector2(0f, 1f), right + new Vector2(0f, 1f), rounding, ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.28f * alpha)));
		Vector4 vector = colour;
		vector.W = alpha;
		AddRoundedTriangle(drawList, apex, left, right, rounding, ImGui.GetColorU32(vector));
	}

	public static void CenterCursorX(float contentWidth)
	{
		float avail = ImGui.GetContentRegionAvail().X;
		ImGui.SetCursorPosX(ImGui.GetCursorPosX() + MathF.Max(0f, (avail - contentWidth) / 2f));
	}

	public static void WrappedTooltip(string text)
	{
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		ImGui.BeginTooltip();
		ImGui.PushTextWrapPos(ImGui.GetFontSize() * 52f);
		ImGui.TextUnformatted(ImU8String.op_Implicit(text));
		ImGui.PopTextWrapPos();
		ImGui.EndTooltip();
	}
}
