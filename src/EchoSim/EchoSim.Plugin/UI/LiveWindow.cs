using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading.Tasks;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Interface.Windowing;
using EchoSim.Game;
using EchoSim.Shared;
using EchoSim.Sim;
using EchoSim.Sim.Analysis;
using EchoSim.Sim.Engine;
using EchoSim.Sim.Jobs;

namespace EchoSim.UI;

public sealed class LiveWindow : Window
{
	private readonly Plugin plugin;

	private Execution.CeilingCurve? ceiling;

	private IJobSim? ceilingJob;

	private uint ceilingFor;

	private int ceilingWindows = -1;

	private volatile bool ceilingRebuilding;

	private float shown;

	private bool rolling;

	private ExecutionScore? held;

	private bool wasInCombat;

	private int themeColors;

	private const float RestingSize = 44f;

	private const string WidestWhole = "100";

	private const string WidestFraction = ".00";

	private const int Decimals = 2;

	private const float FractionScale = 0.52f;

	private const float SettleThreshold = 0.005f;

	private const float RollSpeed = 7f;

	private const float BackgroundAlpha = 0.88f;

	private const float BorderAlpha = 0.75f;

	private const float BorderThickness = 2f;

	private const float FrameRounding = 10f;

	private const float FramePadX = 15f;

	private const float FramePadY = 11f;

	private const float PreviewFloor = 35f;

	private const float PreviewSweepSpeed = 0.22f;

	private const float RestingSpeed = 1.1f;

	private const float SpeedRange = 1.3f;

	private const float ColourLift = 0.16f;

	private const float GlowRadius = 2.5f;

	private const float GlowFloor = 0.05f;

	private const float GlowSwell = 0.07f;

	private static readonly Vector2[] GlowRing = BuildGlowRing();

	public bool Preview { get; set; }

	public LiveWindow(Plugin plugin)
		: base("EchoSim Live###EchoSimLive", (ImGuiWindowFlags)1, false)
	{
		this.plugin = plugin;
	}

	public override bool DrawConditions()
	{
		bool inCombat = plugin.Combat.Available && plugin.Combat.InCombat;
		if (inCombat && !wasInCombat)
		{
			rolling = false;
			held = null;
			Preview = false;
		}
		wasInCombat = inCombat;
		if (Preview)
		{
			return true;
		}
		if (!plugin.Configuration.ShowLiveScore || !plugin.Combat.Available)
		{
			return false;
		}
		if (!inCombat)
		{
			return plugin.Configuration.LiveScoreAlwaysOn;
		}
		return true;
	}

	public override void PreDraw()
	{
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		((Window)this).Flags = (ImGuiWindowFlags)4425;
		if (!Preview)
		{
			((Window)this).Flags = (ImGuiWindowFlags)(((Window)this).Flags | 0xC0204);
		}
		ApplySavedPosition();
		themeColors = Theme.Push();
		Vector4 background = Theme.Background;
		background.W = 0.88f;
		ImGui.PushStyleColor((ImGuiCol)2, background);
		ImGui.PushStyleColor((ImGuiCol)5, new Vector4(Theme.Accent.X, Theme.Accent.Y, Theme.Accent.Z, 0.75f));
		ImGui.PushStyleVar((ImGuiStyleVar)3, 2f);
		ImGui.PushStyleVar((ImGuiStyleVar)2, 10f);
		ImGui.PushStyleVar((ImGuiStyleVar)1, new Vector2(15f, 11f));
	}

	public override void PostDraw()
	{
		ImGui.PopStyleVar(3);
		ImGui.PopStyleColor(2);
		Theme.Pop(themeColors);
	}

	public override void Draw()
	{
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		if (Preview)
		{
			DrawScore(PreviewScore());
			CapturePosition();
			return;
		}
		IJobSim job = ResolveJob();
		if (job == null)
		{
			ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("No simulation for this job yet."));
			return;
		}
		CombatTracker tracker = plugin.Combat;
		double at = tracker.DowntimeOpenedAt ?? tracker.Elapsed;
		ExecutionScore live = ((ceiling == null) ? ExecutionScore.None : Execution.Score(job, tracker.Casts, at, ceiling));
		if (live.HasValue)
		{
			held = live;
		}
		if (!live.HasValue)
		{
			ExecutionScore? executionScore = held;
			if (!executionScore.HasValue)
			{
				DrawPlaceholder();
				return;
			}
		}
		ExecutionScore score = (live.HasValue ? live : held.Value);
		DrawScore(score);
		if (live.HasValue && !tracker.TargetAvailable)
		{
			Caption(Theme.TextDisabled, "Paused");
		}
	}

	private void DrawScore(ExecutionScore score)
	{
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_021c: Unknown result type (might be due to invalid IL or missing references)
		//IL_023d: Unknown result type (might be due to invalid IL or missing references)
		//IL_02bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0365: Unknown result type (might be due to invalid IL or missing references)
		//IL_036a: Unknown result type (might be due to invalid IL or missing references)
		float target = (float)score.Displayed;
		if (!rolling)
		{
			shown = 0f;
			rolling = true;
		}
		float current = shown;
		ImGuiIOPtr iO = ImGui.GetIO();
		shown = UiHelpers.Lerp(current, target, 7f, ((ImGuiIOPtr)(ref iO)).DeltaTime);
		if (MathF.Abs(target - shown) < 0.005f)
		{
			shown = target;
		}
		float normalised = Math.Clamp(shown / 100f, 0f, 1f);
		float intensity = normalised * normalised * normalised;
		float rounded = MathF.Round(shown, 2);
		(double, string, byte, byte, byte) band = ParseBands.For(rounded);
		Vector4 baseColour = new Vector4((float)(int)band.Item3 / 255f, (float)(int)band.Item4 / 255f, (float)(int)band.Item5 / 255f, 1f);
		float pulse = (MathF.Sin((float)ImGui.GetTime() * (1.1f + 1.3f * intensity)) + 1f) * 0.5f;
		float lift = pulse * 0.16f * intensity;
		Vector4 colour = new Vector4(MathF.Min(1f, baseColour.X + lift), MathF.Min(1f, baseColour.Y + lift), MathF.Min(1f, baseColour.Z + lift), 1f);
		string whole = ((int)rounded).ToString();
		string fraction = $"{rounded - (float)(int)rounded:F2}".Substring(1);
		float fractionSize = 22.88f;
		ImFontPtr font = ImGui.GetFont();
		Vector2 wholeSize;
		Vector2 fractionExtent;
		float ascent;
		float fractionAscent;
		float inkTop;
		Vector2 boxSize;
		using (plugin.Fonts.Display.PushSafe())
		{
			font = ImGui.GetFont();
			wholeSize = ImGui.CalcTextSize(ImU8String.op_Implicit(whole), false, -1f) * 0.84615386f;
			fractionExtent = ImGui.CalcTextSize(ImU8String.op_Implicit(".00"), false, -1f) * (fractionSize / 52f);
			Vector2 restingWhole = ImGui.CalcTextSize(ImU8String.op_Implicit("100"), false, -1f) * 0.84615386f;
			Vector2 restingFraction = ImGui.CalcTextSize(ImU8String.op_Implicit(".00"), false, -1f) * 0.44f;
			float scaleToBaked = ((((ImFontPtr)(ref font)).FontSize > 0f) ? (1f / ((ImFontPtr)(ref font)).FontSize) : 0f);
			ascent = ((ImFontPtr)(ref font)).Ascent * scaleToBaked * 44f;
			fractionAscent = ((ImFontPtr)(ref font)).Ascent * scaleToBaked * fractionSize;
			ImFontGlyphPtr digit = ImGui.FindGlyph(font, (ushort)48);
			float inkHeight = restingWhole.Y;
			inkTop = 0f;
			if (!((ImFontGlyphPtr)(ref digit)).IsNull && ((ImFontPtr)(ref font)).FontSize > 0f)
			{
				inkTop = ((ImFontGlyphPtr)(ref digit)).Y0 * scaleToBaked * 44f;
				inkHeight = (((ImFontGlyphPtr)(ref digit)).Y1 - ((ImFontGlyphPtr)(ref digit)).Y0) * scaleToBaked * 44f;
			}
			boxSize = new Vector2(restingWhole.X + restingFraction.X, inkHeight);
		}
		float drawnWidth = wholeSize.X + fractionExtent.X;
		Vector2 origin = ImGui.GetCursorScreenPos();
		ImDrawListPtr draw = ImGui.GetWindowDrawList();
		Vector2 pos = new Vector2(origin.X + (boxSize.X - drawnWidth) * 0.5f, origin.Y - inkTop);
		Vector2 fractionPos = new Vector2(pos.X + wholeSize.X, pos.Y + ascent - fractionAscent);
		if (intensity > 0.01f)
		{
			float radius = 2.5f * intensity;
			float alpha = (0.05f + 0.07f * pulse) * intensity;
			Vector4 vector = colour;
			vector.W = alpha * 0.5f;
			uint outer = ImGui.ColorConvertFloat4ToU32(vector);
			vector = colour;
			vector.W = alpha;
			uint inner = ImGui.ColorConvertFloat4ToU32(vector);
			Vector2[] glowRing = GlowRing;
			for (int i = 0; i < glowRing.Length; i++)
			{
				Paint(glowRing[i] * radius * 2f, outer);
			}
			glowRing = GlowRing;
			for (int i = 0; i < glowRing.Length; i++)
			{
				Paint(glowRing[i] * radius, inner);
			}
		}
		Paint(Vector2.Zero, ImGui.ColorConvertFloat4ToU32(colour));
		ImGui.Dummy(boxSize);
		void Paint(Vector2 offset, uint tint)
		{
			//IL_0007: Unknown result type (might be due to invalid IL or missing references)
			//IL_0024: Unknown result type (might be due to invalid IL or missing references)
			//IL_003a: Unknown result type (might be due to invalid IL or missing references)
			//IL_0058: Unknown result type (might be due to invalid IL or missing references)
			((ImDrawListPtr)(ref draw)).AddText(font, 44f, pos + offset, tint, ImU8String.op_Implicit(whole), 0f);
			((ImDrawListPtr)(ref draw)).AddText(font, fractionSize, fractionPos + offset, tint, ImU8String.op_Implicit(fraction), 0f);
		}
	}

	private void DrawPlaceholder()
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_011c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0121: Unknown result type (might be due to invalid IL or missing references)
		//IL_013f: Unknown result type (might be due to invalid IL or missing references)
		//IL_016c: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a4: Unknown result type (might be due to invalid IL or missing references)
		rolling = false;
		ImFontPtr font = ImGui.GetFont();
		float inkTop;
		Vector2 boxSize;
		using (plugin.Fonts.Display.PushSafe())
		{
			font = ImGui.GetFont();
			Vector2 restingWhole = ImGui.CalcTextSize(ImU8String.op_Implicit("100"), false, -1f) * 0.84615386f;
			Vector2 restingFraction = ImGui.CalcTextSize(ImU8String.op_Implicit(".00"), false, -1f) * 0.44f;
			float scaleToBaked = ((((ImFontPtr)(ref font)).FontSize > 0f) ? (1f / ((ImFontPtr)(ref font)).FontSize) : 0f);
			ImFontGlyphPtr digit = ImGui.FindGlyph(font, (ushort)48);
			float inkHeight = restingWhole.Y;
			inkTop = 0f;
			if (!((ImFontGlyphPtr)(ref digit)).IsNull && ((ImFontPtr)(ref font)).FontSize > 0f)
			{
				inkTop = ((ImFontGlyphPtr)(ref digit)).Y0 * scaleToBaked * 44f;
				inkHeight = (((ImFontGlyphPtr)(ref digit)).Y1 - ((ImFontGlyphPtr)(ref digit)).Y0) * scaleToBaked * 44f;
			}
			boxSize = new Vector2(restingWhole.X + restingFraction.X, inkHeight);
		}
		Vector2 origin = ImGui.GetCursorScreenPos();
		ImDrawListPtr draw = ImGui.GetWindowDrawList();
		float dashWidth;
		using (plugin.Fonts.Display.PushSafe())
		{
			dashWidth = ImGui.CalcTextSize(ImU8String.op_Implicit("-"), false, -1f).X * 0.84615386f;
		}
		((ImDrawListPtr)(ref draw)).AddText(font, 44f, new Vector2(origin.X + (boxSize.X - dashWidth) * 0.5f, origin.Y - inkTop), ImGui.ColorConvertFloat4ToU32(Theme.TextDisabled), ImU8String.op_Implicit("-"), 0f);
		ImGui.Dummy(boxSize);
	}

	private static void Caption(Vector4 colour, string text)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		UiHelpers.CenterCursorX(ImGui.CalcTextSize(ImU8String.op_Implicit(text), false, -1f).X);
		ImGui.TextColored(ref colour, ImU8String.op_Implicit(text));
	}

	private static ExecutionScore PreviewScore()
	{
		float cycle = (float)ImGui.GetTime() * 0.22f % 2f;
		float phase = ((cycle < 1f) ? cycle : (2f - cycle));
		return new ExecutionScore(35f + 65f * phase, 0.0, 0.0);
	}

	private void ApplySavedPosition()
	{
		float x = plugin.Configuration.LiveScoreX;
		float y = plugin.Configuration.LiveScoreY;
		if (Preview || x <= -99999f || y <= -99999f)
		{
			((Window)this).Position = null;
			return;
		}
		((Window)this).Position = new Vector2(x, y);
		((Window)this).PositionCondition = (ImGuiCond)1;
	}

	private void CapturePosition()
	{
		if (!ImGui.IsMouseDown((ImGuiMouseButton)0))
		{
			Vector2 pos = ImGui.GetWindowPos();
			Configuration config = plugin.Configuration;
			if (!(MathF.Abs(pos.X - config.LiveScoreX) < 0.5f) || !(MathF.Abs(pos.Y - config.LiveScoreY) < 0.5f))
			{
				config.LiveScoreX = pos.X;
				config.LiveScoreY = pos.Y;
				plugin.SaveConfig();
			}
		}
	}

	private static Vector2[] BuildGlowRing()
	{
		Vector2[] ring = new Vector2[8];
		for (int i = 0; i < ring.Length; i++)
		{
			float angle = (float)Math.PI * 2f * (float)i / (float)ring.Length;
			ring[i] = new Vector2(MathF.Cos(angle), MathF.Sin(angle));
		}
		return ring;
	}

	private void RebuildForDowntime(uint classJob)
	{
		IReadOnlyList<DowntimeWindow> windows = plugin.Combat.Downtime;
		if (ceilingRebuilding || windows.Count == ceilingWindows)
		{
			return;
		}
		JobDefinition definition = JobRegistry.For(classJob);
		if ((object)definition == null)
		{
			return;
		}
		ceilingRebuilding = true;
		int wanted = windows.Count;
		Task.Run(delegate
		{
			try
			{
				IJobSim job = definition.CreateSim();
				PlayerStats stats = definition.ReferenceGear().ToPlayerStats(job, partyBonus: false, FoodDef.None, PotionDef.Grade4);
				Simulator simulator = new Simulator();
				IRotation rotation = definition.CreateRotation(PotionPlan.ZeroFiveTen.Times);
				IReadOnlyList<DowntimeWindow> downtime = windows;
				SimResult reference = simulator.Run(job, rotation, stats, 600.0, null, 1, null, useAreaRotation: false, downtime);
				ceiling = Execution.CeilingCurve.From(job, reference);
				ceilingWindows = wanted;
			}
			catch (Exception ex)
			{
				Plugin.Log.Error(ex, "EchoSim: could not rebuild the live ceiling for downtime", Array.Empty<object>());
			}
			finally
			{
				ceilingRebuilding = false;
			}
		});
	}

	private IJobSim? ResolveJob()
	{
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		IPlayerCharacter localPlayer = Plugin.ObjectTable.LocalPlayer;
		uint classJob = ((localPlayer != null) ? ((ICharacter)localPlayer).ClassJob.RowId : 0u);
		if (classJob == 0)
		{
			return null;
		}
		if (ceilingJob != null && ceilingFor == classJob)
		{
			RebuildForDowntime(classJob);
			return ceilingJob;
		}
		JobDefinition definition = JobRegistry.For(classJob);
		if ((object)definition == null)
		{
			ceilingJob = null;
			ceilingFor = classJob;
			return null;
		}
		try
		{
			IJobSim job = definition.CreateSim();
			PlayerStats stats = definition.ReferenceGear().ToPlayerStats(job, partyBonus: false, FoodDef.None, PotionDef.Grade4);
			SimResult reference = new Simulator().Run(job, definition.CreateRotation(PotionPlan.ZeroFiveTen.Times), stats, 600.0);
			ceiling = Execution.CeilingCurve.From(job, reference);
			ceilingJob = job;
			ceilingFor = classJob;
			ceilingWindows = 0;
			return job;
		}
		catch (Exception ex)
		{
			Plugin.Log.Error(ex, "EchoSim: could not build the live ceiling", Array.Empty<object>());
			ceilingJob = null;
			ceilingFor = classJob;
			return null;
		}
	}
}
