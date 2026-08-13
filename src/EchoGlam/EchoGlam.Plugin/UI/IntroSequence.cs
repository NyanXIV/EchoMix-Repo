using System;
using System.Numerics;
using Dalamud.Bindings.ImGui;

namespace EchoGlam.UI;

public sealed class IntroSequence
{
	private const float RevealSeconds = 1.15f;

	private const float HoldSeconds = 1.35f;

	private const float FadeSeconds = 0.55f;

	private const float TotalSeconds = 3.05f;

	private const float LetterStagger = 0.07f;

	private const float LetterDuration = 0.42f;

	private const string Wordmark = "ECHOGLAM";

	private static readonly (float X, float Y, float Size, float Phase, float Delay)[] Sparkles = new(float, float, float, float, float)[12]
	{
		(-0.46f, -0.34f, 1f, 0f, 0.45f),
		(0.41f, -0.42f, 0.72f, 1.7f, 0.6f),
		(0.52f, 0.3f, 0.95f, 3.1f, 0.72f),
		(-0.55f, 0.26f, 0.66f, 2.2f, 0.85f),
		(0.14f, -0.52f, 0.58f, 4.4f, 0.95f),
		(-0.18f, 0.5f, 0.8f, 5f, 1.05f),
		(0.66f, -0.1f, 0.52f, 0.9f, 1.15f),
		(-0.68f, -0.04f, 0.62f, 2.7f, 1.25f),
		(0.29f, 0.46f, 0.48f, 3.8f, 1.35f),
		(-0.3f, -0.5f, 0.55f, 1.2f, 1.45f),
		(0.02f, 0.6f, 0.42f, 4.9f, 1.55f),
		(-0.62f, 0.44f, 0.45f, 0.4f, 1.65f)
	};

	private const float MaximumFrameStep = 1f / 30f;

	private const float SkippableAfter = 0.4f;

	private float elapsed;

	private bool skipped;

	public bool Finished
	{
		get
		{
			if (!skipped)
			{
				return elapsed >= 3.05f;
			}
			return true;
		}
	}

	public float Alpha
	{
		get
		{
			if (!Finished)
			{
				return 1f - Eased(Math.Clamp((elapsed - 1.15f - 1.35f) / 0.55f, 0f, 1f));
			}
			return 0f;
		}
	}

	public void Draw(Fonts fonts)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
		float num = elapsed;
		ImGuiIOPtr iO = ImGui.GetIO();
		elapsed = num + MathF.Min(((ImGuiIOPtr)(ref iO)).DeltaTime, 1f / 30f);
		float scale = UiHelpers.Scale;
		Vector2 windowPos = ImGui.GetWindowPos();
		Vector2 size = ImGui.GetWindowSize();
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		Vector2 centre = windowPos + size / 2f;
		float alpha = Alpha;
		((ImDrawListPtr)(ref drawList)).PushClipRectFullScreen();
		float inset = 1.5f * scale;
		Vector2 min = windowPos + new Vector2(inset, inset);
		Vector2 max = windowPos + size - new Vector2(inset, inset);
		((ImDrawListPtr)(ref drawList)).AddRectFilled(min, max, ImGui.GetColorU32(new Vector4(Theme.Background.X, Theme.Background.Y, Theme.Background.Z, alpha)), 10f * scale);
		DrawGlow(drawList, centre, size, alpha);
		DrawWordmark(drawList, fonts, centre, alpha);
		DrawSparkles(drawList, centre, size, alpha);
		DrawBorder(drawList, min, max, scale, alpha);
		((ImDrawListPtr)(ref drawList)).PopClipRect();
		if (elapsed > 0.4f && ImGui.IsWindowHovered((ImGuiHoveredFlags)35) && ImGui.IsMouseClicked((ImGuiMouseButton)0))
		{
			skipped = true;
		}
	}

	private void DrawGlow(ImDrawListPtr drawList, Vector2 centre, Vector2 size, float alpha)
	{
		float progress = Eased(Math.Clamp(elapsed / 1.15f, 0f, 1f));
		float radius = MathF.Min(size.X, size.Y) * (0.28f + 0.22f * progress);
		for (int i = 8; i >= 1; i--)
		{
			float t = (float)i / 8f;
			((ImDrawListPtr)(ref drawList)).AddCircleFilled(centre, radius * t, ImGui.GetColorU32(new Vector4(Theme.Accent.X, Theme.Accent.Y, Theme.Accent.Z, 0.03f * progress * alpha)), 48);
		}
	}

	private void DrawWordmark(ImDrawListPtr drawList, Fonts fonts, Vector2 centre, float alpha)
	{
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_016a: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ae: Unknown result type (might be due to invalid IL or missing references)
		using (fonts.Header.PushSafe())
		{
			float scale = UiHelpers.Scale;
			float tracking = UiHelpers.WordmarkTracking;
			float fontSize = ImGui.GetFontSize();
			float total = 0f;
			string text = "ECHOGLAM";
			for (int i = 0; i < text.Length; i++)
			{
				total += ImGui.CalcTextSize(ImU8String.op_Implicit(text[i].ToString()), false, -1f).X + tracking;
			}
			total = MathF.Max(0f, total - tracking);
			float x = centre.X - total / 2f;
			float baseline = centre.Y - fontSize / 2f;
			for (int j = 0; j < "ECHOGLAM".Length; j++)
			{
				string glyph = "ECHOGLAM"[j].ToString();
				float width = ImGui.CalcTextSize(ImU8String.op_Implicit(glyph), false, -1f).X;
				float num = Math.Clamp((elapsed - (float)j * 0.07f) / 0.42f, 0f, 1f);
				float eased = Eased(num);
				if (num > 0f)
				{
					float drop = (1f - eased) * 14f * scale;
					float letterAlpha = eased * alpha;
					((ImDrawListPtr)(ref drawList)).AddText(new Vector2(x + 1.5f * scale, baseline + drop + 1.5f * scale), ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.55f * letterAlpha)), ImU8String.op_Implicit(glyph));
					((ImDrawListPtr)(ref drawList)).AddText(new Vector2(x, baseline + drop), ImGui.GetColorU32(new Vector4(Theme.Accent.X, Theme.Accent.Y, Theme.Accent.Z, letterAlpha)), ImU8String.op_Implicit(glyph));
				}
				x += width + tracking;
			}
			float ruleProgress = Eased(Math.Clamp((elapsed - 0.07f * (float)"ECHOGLAM".Length) / 0.5f, 0f, 1f));
			if (!(ruleProgress <= 0f))
			{
				float half = total / 2f * ruleProgress;
				float ruleY = baseline + fontSize + 7f * scale;
				((ImDrawListPtr)(ref drawList)).AddRectFilledMultiColor(new Vector2(centre.X - half, ruleY), new Vector2(centre.X, ruleY + 2f * scale), ImGui.GetColorU32(new Vector4(Theme.Accent.X, Theme.Accent.Y, Theme.Accent.Z, 0f)), ImGui.GetColorU32(new Vector4(Theme.Accent.X, Theme.Accent.Y, Theme.Accent.Z, alpha)), ImGui.GetColorU32(new Vector4(Theme.Accent.X, Theme.Accent.Y, Theme.Accent.Z, alpha)), ImGui.GetColorU32(new Vector4(Theme.Accent.X, Theme.Accent.Y, Theme.Accent.Z, 0f)));
				((ImDrawListPtr)(ref drawList)).AddRectFilledMultiColor(new Vector2(centre.X, ruleY), new Vector2(centre.X + half, ruleY + 2f * scale), ImGui.GetColorU32(new Vector4(Theme.Accent.X, Theme.Accent.Y, Theme.Accent.Z, alpha)), ImGui.GetColorU32(new Vector4(Theme.Accent.X, Theme.Accent.Y, Theme.Accent.Z, 0f)), ImGui.GetColorU32(new Vector4(Theme.Accent.X, Theme.Accent.Y, Theme.Accent.Z, 0f)), ImGui.GetColorU32(new Vector4(Theme.Accent.X, Theme.Accent.Y, Theme.Accent.Z, alpha)));
			}
		}
	}

	private void DrawSparkles(ImDrawListPtr drawList, Vector2 centre, Vector2 size, float alpha)
	{
		//IL_00f0: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		Vector2 spread = new Vector2(size.X * 0.44f, size.Y * 0.4f);
		(float, float, float, float, float)[] sparkles = Sparkles;
		for (int i = 0; i < sparkles.Length; i++)
		{
			var (x, y, sparkleSize, phase, delay) = sparkles[i];
			if (!(elapsed < delay))
			{
				float age = elapsed - delay;
				float arrival = Eased(Math.Clamp(age / 0.35f, 0f, 1f));
				float twinkle = 0.55f + 0.45f * MathF.Sin(age * 2.4f + phase);
				float drift = MathF.Sin(age * 1.1f + phase) * 3f * scale;
				Vector2 position = centre + new Vector2(x * spread.X, y * spread.Y + drift);
				DrawSparkle(drawList, position, sparkleSize * 9f * scale, arrival * twinkle * alpha);
			}
		}
	}

	private static void DrawSparkle(ImDrawListPtr drawList, Vector2 centre, float size, float alpha)
	{
		if (!(alpha <= 0.01f))
		{
			float waist = size * 0.2f;
			uint colour = ImGui.GetColorU32(new Vector4(Theme.Accent.X, Theme.Accent.Y, Theme.Accent.Z, alpha));
			((ImDrawListPtr)(ref drawList)).AddQuadFilled(new Vector2(centre.X, centre.Y - size), new Vector2(centre.X + waist, centre.Y), new Vector2(centre.X, centre.Y + size), new Vector2(centre.X - waist, centre.Y), colour);
			((ImDrawListPtr)(ref drawList)).AddQuadFilled(new Vector2(centre.X - size, centre.Y), new Vector2(centre.X, centre.Y - waist), new Vector2(centre.X + size, centre.Y), new Vector2(centre.X, centre.Y + waist), colour);
			((ImDrawListPtr)(ref drawList)).AddCircleFilled(centre, size * 0.17f, ImGui.GetColorU32(new Vector4(1f, 1f, 1f, alpha * 0.85f)));
		}
	}

	private void DrawBorder(ImDrawListPtr drawList, Vector2 min, Vector2 max, float scale, float alpha)
	{
		float progress = Eased(Math.Clamp(elapsed / 0.7f, 0f, 1f));
		((ImDrawListPtr)(ref drawList)).AddRect(min, max, ImGui.GetColorU32(new Vector4(Theme.Accent.X, Theme.Accent.Y, Theme.Accent.Z, 0.8f * progress * alpha)), 10f * scale, (ImDrawFlags)0, 2f * scale);
	}

	private static float Eased(float t)
	{
		return 1f - MathF.Pow(1f - t, 3f);
	}
}
