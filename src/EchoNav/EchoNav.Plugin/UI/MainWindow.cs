using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.ManagedFontAtlas;
using Dalamud.Interface.Windowing;
using EchoNav.Game;
using EchoNav.Nav;
using EchoNav.UI.Controls;

namespace EchoNav.UI;

public sealed class MainWindow : Window
{
	private enum ViewMode
	{
		Main,
		Settings,
		NorthHorn,
		Changelog
	}

	private readonly Plugin plugin;

	private readonly EncounterArt art;

	private ViewMode currentView;

	private int themeColors;

	private string? activeKey;

	private const string BaseCampKey = "basecamp";

	private const string PotKey = "pots";

	private const float MinimisedSize = 54f;

	private const float ResizeLerpSpeed = 16f;

	private bool minimised;

	private Vector2 animatedSize;

	private Vector2 animatedPos;

	private Vector2 targetPos;

	private bool animatingPosition;

	private Vector2? minimisedPressAt;

	private const float SettingsWidth = 520f;

	private const float SettingsHeight = 660f;

	private Vector2? potPressAt;

	private readonly EchoTabs settingsTabs = new EchoTabs();

	private static readonly string[] SettingsTabLabels = new string[3] { "Settings", "North Horn", "Changelog" };

	private const int ChangelogTab = 2;

	private Vector2 panelPos;

	private float panelWidth;

	private float panelPad;

	private const float PanelPadDesign = 14f;

	private string mountFilter = string.Empty;

	private const string BugReportPopup = "##bugreport";

	private string bugDescription = string.Empty;

	private string bugName = string.Empty;

	private Configuration Config => plugin.Configuration;

	private bool FullyExpanded
	{
		get
		{
			if (!minimised)
			{
				return animatedSize.X >= TargetSize.X * 0.92f;
			}
			return false;
		}
	}

	private Vector2 TargetSize
	{
		get
		{
			if (!minimised)
			{
				if (currentView == ViewMode.Main)
				{
					return new Vector2(Config.WindowWidth, Config.WindowHeight);
				}
				return new Vector2(MathF.Max(Config.WindowWidth, 520f), MathF.Max(Config.WindowHeight, 660f));
			}
			return new Vector2(54f, 54f);
		}
	}

	private bool HasUnreadChangelog
	{
		get
		{
			if (ChangelogData.Entries.Length != 0)
			{
				return Config.LastSeenChangelogVersion != ChangelogData.LatestVersion;
			}
			return false;
		}
	}

	public MainWindow(Plugin plugin, EncounterArt art)
		: base("EchoNav###EchoNavMain", (ImGuiWindowFlags)3, false)
	{
		this.plugin = plugin;
		this.art = art;
		((Window)this).SizeCondition = (ImGuiCond)1;
		minimised = plugin.Configuration.StartMinimised;
	}

	public override void PreDraw()
	{
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		Vector2 target = TargetSize;
		if (animatedSize == Vector2.Zero)
		{
			animatedSize = target;
		}
		ImGuiIOPtr iO = ImGui.GetIO();
		float dt = ((ImGuiIOPtr)(ref iO)).DeltaTime;
		animatedSize = new Vector2(UiHelpers.Lerp(animatedSize.X, target.X, 16f, dt), UiHelpers.Lerp(animatedSize.Y, target.Y, 16f, dt));
		if (Vector2.Distance(animatedSize, target) < 1f)
		{
			animatedSize = target;
		}
		((Window)this).Size = animatedSize;
		((Window)this).Flags = (ImGuiWindowFlags)11;
		if (Config.WindowLocked && !minimised)
		{
			((Window)this).Flags = (ImGuiWindowFlags)(((Window)this).Flags | 4);
		}
		if (!FullyExpanded)
		{
			((Window)this).Flags = (ImGuiWindowFlags)(((Window)this).Flags | 0x80);
		}
		ApplySavedPosition();
		themeColors = Theme.Push();
	}

	private void SetMinimised(bool value)
	{
		if (minimised != value)
		{
			RememberPosition();
			animatedPos = ImGui.GetWindowPos();
			minimised = value;
			Config.StartMinimised = value;
			float savedX = (value ? Config.MinimisedX : Config.FullWindowX);
			float savedY = (value ? Config.MinimisedY : Config.FullWindowY);
			targetPos = ((savedX > -99999f && savedY > -99999f) ? new Vector2(savedX, savedY) : animatedPos);
			animatingPosition = true;
			Config.Save();
		}
	}

	private void ApplySavedPosition()
	{
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		if (!animatingPosition)
		{
			((Window)this).Position = null;
			return;
		}
		ImGuiIOPtr iO = ImGui.GetIO();
		float dt = ((ImGuiIOPtr)(ref iO)).DeltaTime;
		animatedPos = new Vector2(UiHelpers.Lerp(animatedPos.X, targetPos.X, 16f, dt), UiHelpers.Lerp(animatedPos.Y, targetPos.Y, 16f, dt));
		((Window)this).Position = animatedPos;
		((Window)this).PositionCondition = (ImGuiCond)1;
		if (Vector2.Distance(animatedPos, targetPos) < 1f && animatedSize == TargetSize)
		{
			animatedPos = targetPos;
			((Window)this).Position = animatedPos;
			animatingPosition = false;
		}
	}

	private void RememberPosition()
	{
		if (!animatingPosition)
		{
			Vector2 pos = ImGui.GetWindowPos();
			if (minimised)
			{
				Config.MinimisedX = pos.X;
				Config.MinimisedY = pos.Y;
			}
			else
			{
				Config.FullWindowX = pos.X;
				Config.FullWindowY = pos.Y;
			}
		}
	}

	public override void PostDraw()
	{
		Theme.Pop(themeColors);
	}

	public override void Draw()
	{
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		RememberPosition();
		if (!plugin.Journey.IsRunning && !plugin.MovementDriver.IsRunning)
		{
			activeKey = null;
		}
		if (!FullyExpanded)
		{
			DrawMinimised();
			return;
		}
		DrawWindowBorder();
		DrawChrome();
		if (currentView != ViewMode.Main)
		{
			DrawSettingsFrame();
			return;
		}
		NavSnapshot snapshot = plugin.Snapshot;
		if (!SupportedZones.Supports(snapshot.TerritoryType))
		{
			DrawUnsupportedZone();
			return;
		}
		float journeyHeight = ((plugin.Journey.Stage == JourneyStage.Idle && !plugin.MovementDriver.IsRunning) ? 0f : (78f * UiHelpers.Scale));
		if (ImGui.BeginChild(ImU8String.op_Implicit("##targets"), new Vector2(0f, 0f - journeyHeight), false, (ImGuiWindowFlags)0))
		{
			DrawTargets(snapshot);
		}
		ImGui.EndChild();
		if (journeyHeight > 0f)
		{
			DrawJourney();
		}
	}

	private void DrawMinimised()
	{
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0106: Unknown result type (might be due to invalid IL or missing references)
		//IL_0162: Unknown result type (might be due to invalid IL or missing references)
		//IL_0182: Unknown result type (might be due to invalid IL or missing references)
		//IL_0203: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		float inset = 1.5f * scale;
		Vector2 windowPos = ImGui.GetWindowPos();
		Vector2 size = ImGui.GetWindowSize();
		Vector2 min = windowPos + new Vector2(inset, inset);
		Vector2 max = windowPos + size - new Vector2(inset, inset);
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		((ImDrawListPtr)(ref drawList)).PushClipRectFullScreen();
		bool hovered = ImGui.IsWindowHovered() && minimised;
		Vector4 body = Theme.Tinted(hovered ? 0.22f : 0.1f);
		((ImDrawListPtr)(ref drawList)).AddRectFilled(min, max, ImGui.GetColorU32(body), 8f * scale);
		float span = MathF.Max(1f, (Config.WindowWidth - 54f) * scale);
		float collapsed = Math.Clamp(1f - (size.X - 54f * scale) / span, 0f, 1f);
		using (plugin.Fonts.Icon.PushSafe())
		{
			string glyph = FontAwesomeExtensions.ToIconString((FontAwesomeIcon)61476);
			ImFontPtr font = ImGui.GetFont();
			float glyphSize = 26f * scale;
			Vector2 measured = ImGui.CalcTextSize(ImU8String.op_Implicit(glyph), false, -1f) * (glyphSize / ImGui.GetFontSize());
			Vector2 centre = (min + max) / 2f;
			Vector4 colour = new Vector4(Theme.Accent.X, Theme.Accent.Y, Theme.Accent.Z, collapsed);
			((ImDrawListPtr)(ref drawList)).AddText(font, glyphSize, centre - measured / 2f, ImGui.GetColorU32(colour), ImU8String.op_Implicit(glyph), 0f);
		}
		((ImDrawListPtr)(ref drawList)).AddRect(min, max, ImGui.GetColorU32(new Vector4(Theme.Accent.X, Theme.Accent.Y, Theme.Accent.Z, (hovered ? 1f : 0.85f) * collapsed)), 8f * scale, (ImDrawFlags)0, 2f * scale);
		((ImDrawListPtr)(ref drawList)).PopClipRect();
		if (hovered)
		{
			ImGui.SetTooltip(ImU8String.op_Implicit("EchoNav - click to expand, drag to move"));
		}
		if (hovered && ImGui.IsMouseClicked((ImGuiMouseButton)0))
		{
			minimisedPressAt = ImGui.GetMousePos();
		}
		if (ImGui.IsMouseReleased((ImGuiMouseButton)0))
		{
			Vector2? vector = minimisedPressAt;
			int num;
			if (vector.HasValue)
			{
				Vector2 pressed = vector.GetValueOrDefault();
				num = ((Vector2.Distance(pressed, ImGui.GetMousePos()) < 4f) ? 1 : 0);
			}
			else
			{
				num = 0;
			}
			if (((uint)num & (hovered ? 1u : 0u)) != 0)
			{
				SetMinimised(value: false);
			}
			minimisedPressAt = null;
		}
	}

	private static void DrawWindowBorder()
	{
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		float inset = 1.5f * scale;
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		Vector2 min = ImGui.GetWindowPos() + new Vector2(inset, inset);
		Vector2 max = ImGui.GetWindowPos() + ImGui.GetWindowSize() - new Vector2(inset, inset);
		((ImDrawListPtr)(ref drawList)).PushClipRectFullScreen();
		((ImDrawListPtr)(ref drawList)).AddRect(min, max, ImGui.GetColorU32(new Vector4(Theme.Accent.X, Theme.Accent.Y, Theme.Accent.Z, 0.75f)), 8f * scale, (ImDrawFlags)0, 2f * scale);
		((ImDrawListPtr)(ref drawList)).PopClipRect();
	}

	private void DrawChrome()
	{
		//IL_00d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ea: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		float buttonSize = 24f * scale;
		float buttonGap = 6f * scale;
		float rowTop = ImGui.GetCursorPosY();
		float startX = ImGui.GetCursorPosX();
		float width = ImGui.GetContentRegionAvail().X;
		float chromeWidth = buttonSize * 4f + buttonGap * 3f + 12f * scale;
		float titleHeight;
		float wordmarkLeft;
		using (plugin.Fonts.Header.PushSafe())
		{
			titleHeight = UiHelpers.DrawWordmark("ECHONAV", startX, rowTop, width, chromeWidth, out wordmarkLeft);
		}
		DrawPotTimer(startX, rowTop, titleHeight, wordmarkLeft);
		bool inSettings = currentView != ViewMode.Main;
		ImGui.SetCursorPosY(rowTop);
		ImGui.SetCursorPosX(startX + width - buttonSize * 4f - buttonGap * 3f);
		FontAwesomeIcon lockIcon = (FontAwesomeIcon)(Config.WindowLocked ? 61475 : 62401);
		if (EchoButton.BareIcon("##lock", plugin.Fonts.Icon, lockIcon, buttonSize, Config.WindowLocked ? "Unlock window position" : "Lock window position", Config.WindowLocked))
		{
			Config.WindowLocked = !Config.WindowLocked;
			Config.Save();
		}
		ImGui.SameLine(0f, buttonGap);
		ImGui.SetCursorPosY(rowTop);
		if (EchoButton.BareIcon("##settings", plugin.Fonts.Icon, (FontAwesomeIcon)61459, buttonSize, inSettings ? "Back" : "Settings", inSettings))
		{
			currentView = ((!inSettings) ? ViewMode.Settings : ViewMode.Main);
		}
		if (HasUnreadChangelog)
		{
			DrawUnreadDot();
		}
		ImGui.SameLine(0f, buttonGap);
		ImGui.SetCursorPosY(rowTop);
		if (EchoButton.BareIcon("##minimise", plugin.Fonts.Icon, (FontAwesomeIcon)61542, buttonSize, "Minimise"))
		{
			SetMinimised(value: true);
		}
		ImGui.SameLine(0f, buttonGap);
		ImGui.SetCursorPosY(rowTop);
		if (EchoButton.BareIcon("##close", plugin.Fonts.Icon, (FontAwesomeIcon)61453, buttonSize, "Close"))
		{
			((Window)this).IsOpen = false;
		}
		ImGui.SetCursorPosY(rowTop + MathF.Max(buttonSize, titleHeight));
		ImGui.Spacing();
		ImGui.Separator();
		ImGui.Spacing();
	}

	private void DrawPotTimer(float startX, float rowTop, float titleHeight, float wordmarkLeft)
	{
		//IL_0134: Unknown result type (might be due to invalid IL or missing references)
		//IL_0139: Unknown result type (might be due to invalid IL or missing references)
		//IL_0153: Unknown result type (might be due to invalid IL or missing references)
		//IL_0170: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c6: Unknown result type (might be due to invalid IL or missing references)
		if (!SupportedZones.Supports(plugin.Snapshot.TerritoryType))
		{
			return;
		}
		PotForecast pots = plugin.Snapshot.Pots;
		ImGui.SetCursorPos(new Vector2(startX, rowTop));
		Vector2 origin = ImGui.GetCursorScreenPos();
		float scale = UiHelpers.Scale;
		float available = wordmarkLeft - origin.X - 10f * scale;
		if (available < 40f * scale)
		{
			return;
		}
		string label = ((!pots.Known) ? "Pots: not seen yet" : ((!string.IsNullOrEmpty(pots.NextSide)) ? ("Pots: " + pots.NextSide + " in " + Clock(pots.SecondsUntilNext)) : ("Pots: next in " + Clock(pots.SecondsUntilNext))));
		Vector4 colour = ((!pots.Known) ? Theme.TextDisabled : (pots.IsUp ? Theme.Accent : Theme.TextDim));
		float lineHeight = ImGui.GetTextLineHeight();
		float y = origin.Y + (titleHeight - lineHeight) / 2f;
		string text = UiHelpers.Truncate(label, available);
		bool travellable = pots.NextPosition.HasValue;
		if (travellable && activeKey == "pots")
		{
			colour = Theme.Accent;
		}
		ImDrawListPtr windowDrawList = ImGui.GetWindowDrawList();
		((ImDrawListPtr)(ref windowDrawList)).AddText(new Vector2(origin.X, y), ImGui.GetColorU32(colour), ImU8String.op_Implicit(text));
		Vector2 min = new Vector2(origin.X, y);
		Vector2 max = min + new Vector2(ImGui.CalcTextSize(ImU8String.op_Implicit(text), false, -1f).X, lineHeight);
		bool hovered = ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(min, max);
		if (hovered)
		{
			UiHelpers.WrappedTooltip(pots.Detail);
			if (travellable)
			{
				ImGui.SetMouseCursor((ImGuiMouseCursor)7);
				windowDrawList = ImGui.GetWindowDrawList();
				((ImDrawListPtr)(ref windowDrawList)).AddLine(new Vector2(min.X, max.Y), new Vector2(max.X, max.Y), ImGui.GetColorU32(colour), 1f * scale);
			}
		}
		if (!travellable)
		{
			return;
		}
		if (hovered && ImGui.IsMouseClicked((ImGuiMouseButton)0))
		{
			potPressAt = ImGui.GetMousePos();
		}
		if (ImGui.IsMouseReleased((ImGuiMouseButton)0))
		{
			Vector2? vector = potPressAt;
			Vector2 pressed = default(Vector2);
			int num;
			if (vector.HasValue)
			{
				pressed = vector.GetValueOrDefault();
				num = 1;
			}
			else
			{
				num = 0;
			}
			if (((uint)num & (hovered ? 1u : 0u)) != 0 && Vector2.Distance(pressed, ImGui.GetMousePos()) < 4f)
			{
				GoToNextPot(pots);
			}
			potPressAt = null;
		}
	}

	private void GoToNextPot(PotForecast pots)
	{
		Vector3? nextPosition = pots.NextPosition;
		if (nextPosition.HasValue)
		{
			Vector3 destination = nextPosition.GetValueOrDefault();
			activeKey = "pots";
			TravelPlan plan = plugin.PlanTravel(destination);
			plugin.Journey.Start(plan, 20f, string.IsNullOrEmpty(pots.NextSide) ? "the next pots" : (pots.NextSide + " pots"), plugin.PlanRoute);
		}
	}

	private static string Clock(long seconds)
	{
		return $"{seconds / 60}:{seconds % 60:D2}";
	}

	private void DrawUnsupportedZone()
	{
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		VSpace(12f);
		Theme.SectionHeader("not here");
		ImGui.Spacing();
		ImGui.PushTextWrapPos(ImGui.GetContentRegionAvail().X);
		ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("EchoNav works in Occult Crescent: North Horn. Everything it does - the shipped map, the shard network, Occult Return - is built and tested for that zone, so outside it the plugin stays out of the way entirely."));
		ImGui.PopTextWrapPos();
	}

	private void DrawTargets(NavSnapshot snapshot)
	{
		//IL_0119: Unknown result type (might be due to invalid IL or missing references)
		List<NavTarget> source = snapshot.AllTargets.Where((NavTarget navTarget) => !navTarget.IsDormant).ToList();
		NavTarget tower = source.FirstOrDefault((NavTarget navTarget) => navTarget.IsForkedTower);
		List<NavTarget> ordinary = (from target2 in source
			where !target2.IsForkedTower
			orderby plugin.TargetOrder.RankOf(target2)
			select target2).ToList();
		if (tower != null)
		{
			DrawTargetCard(tower, snapshot);
		}
		foreach (NavTarget target in ordinary)
		{
			DrawTargetCard(target, snapshot);
		}
		if (ordinary.Count == 0)
		{
			VSpace(4f);
			ImGui.PushTextWrapPos(0f);
			ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit((snapshot.MeshState != NavMeshState.Ready) ? "Getting the map ready..." : ((tower != null) ? "No other CE/Fates available currently - the tower is entered from its pad." : "No CE/Fates available currently.")));
			ImGui.PopTextWrapPos();
			VSpace(6f);
		}
		if (!ordinary.Any((NavTarget navTarget) => navTarget.Kind == NavTargetKind.Fate))
		{
			if (ordinary.Count > 0)
			{
				VSpace(2f);
			}
			DrawBaseCampCard(snapshot);
		}
	}

	private void DrawTargetCard(NavTarget target, NavSnapshot snapshot)
	{
		if (TargetCard.Draw("##card" + target.Key, target, Distance(snapshot, target), art, activeKey == target.Key))
		{
			Go(target);
		}
		VSpace(5f);
	}

	private void DrawBaseCampCard(NavSnapshot snapshot)
	{
		if (snapshot.MeshState != NavMeshState.Ready)
		{
			return;
		}
		Vector3? baseCamp = snapshot.BaseCamp;
		if (baseCamp.HasValue)
		{
			Vector3 baseCamp2 = baseCamp.GetValueOrDefault();
			float distance = (snapshot.HasPlayer ? Vector3.Distance(snapshot.PlayerPosition, baseCamp2) : 0f);
			string detail = (snapshot.ReturnAvailable ? "Occult Return is up" : "On foot - Return is on cooldown");
			if (TargetCard.DrawAction("##basecamp", "Return to Base Camp", detail, $"{distance:F0}y", (FontAwesomeIcon)63163, plugin.Fonts.Icon, (activeKey == "basecamp") ? Theme.Accent : Theme.UtilityHue, activeKey == "basecamp"))
			{
				activeKey = "basecamp";
				TravelPlan plan = plugin.PlanTravel(baseCamp2);
				plugin.Journey.Start(plan, 20f, string.IsNullOrEmpty(snapshot.BaseCampName) ? "base camp" : snapshot.BaseCampName, plugin.PlanRoute, announceArrival: false);
			}
		}
	}

	private void DrawJourney()
	{
		//IL_00fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0132: Unknown result type (might be due to invalid IL or missing references)
		//IL_0168: Unknown result type (might be due to invalid IL or missing references)
		//IL_0191: Unknown result type (might be due to invalid IL or missing references)
		JourneyController journey = plugin.Journey;
		MovementDriver driver = plugin.MovementDriver;
		ImGui.Separator();
		ImGui.Spacing();
		Vector4 stageColour = journey.Stage switch
		{
			JourneyStage.Failed => Theme.Bad, 
			JourneyStage.Done => Theme.Accent, 
			JourneyStage.Idle => Theme.TextDim, 
			_ => Theme.Warning, 
		};
		string headline = ((!string.IsNullOrEmpty(journey.Detail)) ? journey.Detail : driver.StatusDetail);
		if (string.IsNullOrEmpty(headline))
		{
			headline = driver.Status.ToString();
		}
		float scale = UiHelpers.Scale;
		float width = ImGui.GetContentRegionAvail().X;
		string distanceText = (driver.IsRunning ? $"{driver.LastDistance:F0}y" : string.Empty);
		float distanceWidth = ((distanceText.Length > 0) ? (ImGui.CalcTextSize(ImU8String.op_Implicit(distanceText), false, -1f).X + 8f * scale) : 0f);
		float left = ImGui.GetCursorPosX();
		ImGui.TextColored(ref stageColour, ImU8String.op_Implicit(UiHelpers.Truncate(headline, width - distanceWidth)));
		if (distanceText.Length > 0)
		{
			ImGui.SameLine();
			ImGui.SetCursorPosX(left + width - distanceWidth + 8f * scale);
			ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit(distanceText));
		}
		if (!string.IsNullOrEmpty(journey.TargetLabel))
		{
			ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit(UiHelpers.Truncate(journey.TargetLabel, width)));
		}
		Vector2 buttonSize = new Vector2(ImGui.GetContentRegionAvail().X, 26f * scale);
		if (journey.IsRunning)
		{
			if (EchoButton.Draw("##stop", "Stop", buttonSize, Theme.Warning))
			{
				plugin.Journey.Stop();
			}
		}
		else if (journey.Stage == JourneyStage.Failed && EchoButton.Draw("##dismiss", "Dismiss", buttonSize, Theme.Bad))
		{
			plugin.Journey.Stop();
		}
	}

	private void Go(NavTarget target)
	{
		activeKey = target.Key;
		TravelPlan plan = plugin.PlanTravel(target.Position);
		plugin.Journey.Start(plan, (target.Radius > 1f) ? target.Radius : 15f, target.Name, plugin.PlanRoute);
	}

	private static float Distance(NavSnapshot snapshot, NavTarget target)
	{
		if (!snapshot.HasPlayer)
		{
			return 0f;
		}
		return Vector3.Distance(snapshot.PlayerPosition, target.Position);
	}

	private static void DrawUnreadDot()
	{
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		float radius = 3.5f * UiHelpers.Scale;
		Vector2 min = ImGui.GetItemRectMin();
		Vector2 max = ImGui.GetItemRectMax();
		ImDrawListPtr windowDrawList = ImGui.GetWindowDrawList();
		((ImDrawListPtr)(ref windowDrawList)).AddCircleFilled(new Vector2(max.X - radius, min.Y + radius), radius, ImGui.GetColorU32(Theme.Accent));
	}

	private void DrawSettingsFrame()
	{
		int tab = settingsTabs.Draw("##settingstabs", SettingsTabLabels, HasUnreadChangelog ? 2 : (-1));
		currentView = tab switch
		{
			2 => ViewMode.Changelog, 
			1 => ViewMode.NorthHorn, 
			_ => ViewMode.Settings, 
		};
		VSpace(6f);
		ImGui.PushStyleVar((ImGuiStyleVar)0, settingsTabs.ContentAlpha);
		switch (tab)
		{
		case 2:
			DrawChangelog();
			break;
		case 1:
			DrawNorthHorn();
			break;
		default:
			DrawSettings();
			break;
		}
		ImGui.PopStyleVar();
	}

	private void DrawChangelog()
	{
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e4: Unknown result type (might be due to invalid IL or missing references)
		if (ChangelogData.Entries.Length != 0 && Config.LastSeenChangelogVersion != ChangelogData.LatestVersion)
		{
			Config.LastSeenChangelogVersion = ChangelogData.LatestVersion;
			Config.Save();
		}
		if (!ImGui.BeginChild(ImU8String.op_Implicit("##changelog"), Vector2.Zero, false, (ImGuiWindowFlags)0))
		{
			ImGui.EndChild();
			return;
		}
		if (ChangelogData.Entries.Length == 0)
		{
			ImGui.PushTextWrapPos(0f);
			ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("Nothing yet - what changes in each update will show up here."));
			ImGui.PopTextWrapPos();
			ImGui.EndChild();
			return;
		}
		for (int i = 0; i < ChangelogData.Entries.Length; i++)
		{
			ChangelogEntry entry = ChangelogData.Entries[i];
			Theme.SectionHeader("v" + entry.Version);
			ImGui.Spacing();
			string[] highlights = entry.Highlights;
			foreach (string obj in highlights)
			{
				ImGui.Bullet();
				ImGui.SameLine();
				ImGui.PushTextWrapPos(0f);
				ImGui.TextUnformatted(ImU8String.op_Implicit(obj));
				ImGui.PopTextWrapPos();
				ImGui.Spacing();
			}
			if (i < ChangelogData.Entries.Length - 1)
			{
				VSpace(6f);
				ImGui.Separator();
				VSpace(6f);
			}
		}
		ImGui.EndChild();
	}

	private float BeginPanel(string title, float width)
	{
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		panelPos = ImGui.GetCursorScreenPos();
		panelWidth = width;
		panelPad = 14f * UiHelpers.Scale;
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		((ImDrawListPtr)(ref drawList)).ChannelsSplit(2);
		((ImDrawListPtr)(ref drawList)).ChannelsSetCurrent(1);
		ImGui.SetCursorScreenPos(panelPos + new Vector2(panelPad, panelPad));
		ImGui.BeginGroup();
		Theme.SectionHeader(title, 1.6f, width - panelPad * 2f);
		ImGui.Spacing();
		ImGui.PushTextWrapPos(panelPos.X - ImGui.GetWindowPos().X + width - panelPad);
		return width - panelPad * 2f;
	}

	private void EndPanel()
	{
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		ImGui.PopTextWrapPos();
		ImGui.EndGroup();
		float scale = UiHelpers.Scale;
		float height = ImGui.GetCursorScreenPos().Y - panelPos.Y + panelPad;
		Vector2 size = new Vector2(panelWidth, height);
		Vector4 accent = Theme.Accent;
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		((ImDrawListPtr)(ref drawList)).ChannelsSetCurrent(0);
		((ImDrawListPtr)(ref drawList)).AddRectFilled(panelPos, panelPos + size, ImGui.GetColorU32(new Vector4(accent.X, accent.Y, accent.Z, 0.06f)), 10f * scale);
		((ImDrawListPtr)(ref drawList)).AddRect(panelPos, panelPos + size, ImGui.GetColorU32(new Vector4(accent.X, accent.Y, accent.Z, 0.25f)), 10f * scale, (ImDrawFlags)0, 1f * scale);
		((ImDrawListPtr)(ref drawList)).ChannelsMerge();
		ImGui.SetCursorScreenPos(new Vector2(panelPos.X, panelPos.Y + height));
		VSpace(10f);
	}

	private void DrawNorthHorn()
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d9: Unknown result type (might be due to invalid IL or missing references)
		if (!ImGui.BeginChild(ImU8String.op_Implicit("##northhorn"), Vector2.Zero, false, (ImGuiWindowFlags)0))
		{
			ImGui.EndChild();
			return;
		}
		float panel = ImGui.GetContentRegionAvail().X;
		float width = BeginPanel("travelling", panel);
		bool avoidMonsters = Config.AvoidMonsters;
		if (EchoToggle.Draw("##avoidmonsters", "Avoid Monsters", ref avoidMonsters))
		{
			Config.AvoidMonsters = avoidMonsters;
			Config.Save();
		}
		Note("Only where there is room - a narrow pass is walked straight through, since a detour into a wall to dodge something is worse than the fight.");
		if (Config.AvoidMonsters)
		{
			ImGui.Spacing();
			int floorNow = Config.IgnoreMonstersBelowLevel;
			ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit((floorNow == 0) ? "Ignore monsters below level - avoiding everything" : $"Ignore monsters below level {floorNow}"));
			int floor = Config.IgnoreMonstersBelowLevel;
			if (EchoSlider.DrawInt("##monsterfloor", ref floor, 0, 60, width, "level {0:F0}", 0))
			{
				Config.IgnoreMonstersBelowLevel = floor;
				Config.Save();
			}
			Note("Anything below this is left alone, since it will not start anything. Set by hand because your knowledge level is not something the plugin can read - four places in the game's own memory were checked and none of them hold it.");
		}
		ImGui.Spacing();
		bool collectCoffers = Config.CollectCoffers;
		if (EchoToggle.Draw("##coffers", "Collect Chests", ref collectCoffers))
		{
			Config.CollectCoffers = collectCoffers;
			Config.Save();
		}
		Note("Steps aside for anything within about twenty-five yalms of where it already is - it never goes looking, so the route decides what is worth a look.");
		ImGui.Spacing();
		bool arrivalSound = Config.ArrivalSound;
		if (EchoToggle.Draw("##chime", "Arrival Chime", ref arrivalSound))
		{
			Config.ArrivalSound = arrivalSound;
			Config.Save();
			if (arrivalSound)
			{
				SoundEffects.Play(5u);
			}
		}
		Note("Only when a trip finishes on its own - stopping it, or taking the controls back, stays silent.");
		EndPanel();
		width = BeginPanel("phantom buffs", panel);
		DrawPhantomSettings(width);
		EndPanel();
		ImGui.EndChild();
	}

	private void DrawSettings()
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_030f: Unknown result type (might be due to invalid IL or missing references)
		//IL_037f: Unknown result type (might be due to invalid IL or missing references)
		//IL_03eb: Unknown result type (might be due to invalid IL or missing references)
		if (!ImGui.BeginChild(ImU8String.op_Implicit("##settings"), Vector2.Zero, false, (ImGuiWindowFlags)0))
		{
			ImGui.EndChild();
			return;
		}
		float scale = UiHelpers.Scale;
		float panel = ImGui.GetContentRegionAvail().X;
		float width = BeginPanel("window", panel);
		float windowWidth = Config.WindowWidth;
		if (SizeSlider("Width", "##winwidth", ref windowWidth, 320f, 900f, 440f, width))
		{
			Config.WindowWidth = windowWidth;
			Config.Save();
		}
		float windowHeight = Config.WindowHeight;
		if (SizeSlider("Height", "##winheight", ref windowHeight, 260f, 1200f, 403f, width))
		{
			Config.WindowHeight = windowHeight;
			Config.Save();
		}
		ImGui.Spacing();
		Note("The window can't be dragged to resize - use these sliders, or right-click one to put it back. The padlock in the title bar pins it in place.");
		EndPanel();
		width = BeginPanel("behaviour", panel);
		bool autoMount = Config.AutoMount;
		if (EchoToggle.Draw("##automount", "Use Mount", ref autoMount))
		{
			Config.AutoMount = autoMount;
			Config.Save();
		}
		Note("Mount speed is roughly triple running speed, so this is the difference between a trip and an expedition.");
		ImGui.Spacing();
		DrawMountPicker(width);
		EndPanel();
		width = BeginPanel("colour", panel);
		Note("Every colour in the plugin derives from this one.", Theme.TextDim);
		ImGui.Spacing();
		float swatchGap = 6f * scale;
		float swatch = MathF.Max(28f * scale, (width - swatchGap * (float)(Theme.Presets.Length - 1)) / (float)Theme.Presets.Length);
		for (int i = 0; i < Theme.Presets.Length; i++)
		{
			var (name, colour) = Theme.Presets[i];
			if (i > 0)
			{
				ImGui.SameLine(0f, swatchGap);
			}
			string id = $"##accent{i}";
			Vector2 size = new Vector2(swatch, 26f * scale);
			Vector4? accentOverride = colour;
			bool selected = ColourMatches(Theme.Accent, colour);
			string tooltip = name;
			if (EchoButton.Draw(id, null, size, accentOverride, null, null, selected, enabled: true, tooltip))
			{
				Theme.ApplyAccent(colour);
				Config.AccentColour = colour;
				Config.Save();
			}
		}
		ImGui.Spacing();
		Vector3 custom = new Vector3(Theme.Accent.X, Theme.Accent.Y, Theme.Accent.Z);
		if (ImGui.ColorEdit3(ImU8String.op_Implicit("##accentcustom"), ref custom, (ImGuiColorEditFlags)32))
		{
			Vector4 chosen = new Vector4(custom.X, custom.Y, custom.Z, 1f);
			Theme.ApplyAccent(chosen);
			Config.AccentColour = chosen;
			Config.Save();
		}
		ImGui.SameLine();
		ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("Anything else - click the swatch"));
		EndPanel();
		width = BeginPanel("help", panel);
		if (EchoButton.Draw("##reportbug", "Report a Bug", new Vector2(width, 28f * scale), Theme.Warning, icon: (FontAwesomeIcon)61832, iconFont: plugin.Fonts.Icon))
		{
			BugReporter.Reset();
			ImGui.OpenPopup(ImU8String.op_Implicit("##bugreport"), (ImGuiPopupFlags)0);
		}
		DrawBugReportPopup();
		ImGui.Spacing();
		Vector2 size2 = new Vector2(width, 28f * scale);
		FontAwesomeIcon? icon = (FontAwesomeIcon)61574;
		IFontHandle icon2 = plugin.Fonts.Icon;
		if (EchoButton.Draw("##discord", "https://discord.gg/nJauXrNWx3", size2, null, icon2, icon, selected: false, enabled: true, "Click to copy the invite"))
		{
			ImGui.SetClipboardText(ImU8String.op_Implicit("https://discord.gg/nJauXrNWx3"));
		}
		EndPanel();
		ImGui.EndChild();
	}

	private bool SizeSlider(string label, string id, ref float value, float min, float max, float fallback, float width)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit(label));
		bool changed = EchoSlider.Draw(id, ref value, min, max, width, "{0:F0} px", fallback);
		if (ImGui.IsItemHovered() && ImGui.IsMouseClicked((ImGuiMouseButton)1))
		{
			value = fallback;
			changed = true;
		}
		return changed;
	}

	private static void VSpace(float pixels)
	{
		ImGui.Dummy(new Vector2(0f, pixels * UiHelpers.Scale));
	}

	private static void Note(string text, Vector4? colour = null)
	{
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		Vector4 vector = colour ?? Theme.TextDisabled;
		ImGui.TextColored(ref vector, ImU8String.op_Implicit(text));
	}

	private void DrawMountPicker(float width)
	{
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0102: Unknown result type (might be due to invalid IL or missing references)
		//IL_010c: Unknown result type (might be due to invalid IL or missing references)
		//IL_012b: Unknown result type (might be due to invalid IL or missing references)
		//IL_019a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0201: Unknown result type (might be due to invalid IL or missing references)
		IReadOnlyList<OwnedMount> owned = plugin.MountRoster.Owned;
		uint chosen = Config.MountId;
		string current = ((chosen == 0) ? "Mount Roulette" : (plugin.MountRoster.NameOf(chosen) ?? $"Not on this character (#{chosen})"));
		ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("Mount"));
		ImGui.SetNextItemWidth(width);
		ImGui.PushStyleColor((ImGuiCol)21, Theme.Tinted(0.05f));
		ImGui.PushStyleColor((ImGuiCol)22, Theme.Tinted(0.14f));
		ImGui.PushStyleColor((ImGuiCol)23, Theme.Tinted(0.22f));
		bool num = ImGui.BeginCombo(ImU8String.op_Implicit("##mount"), ImU8String.op_Implicit(current), (ImGuiComboFlags)0);
		ImGui.PopStyleColor(3);
		if (num)
		{
			if (ImGui.IsWindowAppearing())
			{
				mountFilter = string.Empty;
				ImGui.SetKeyboardFocusHere();
			}
			ImGui.SetNextItemWidth(-1f);
			ImGui.InputTextWithHint(ImU8String.op_Implicit("##mountfilter"), ImU8String.op_Implicit("Search"), ref mountFilter, 64, (ImGuiInputTextFlags)0, (ImGuiInputTextCallbackDelegate)null);
			ImGui.Separator();
			if (ImGui.Selectable(ImU8String.op_Implicit("Mount Roulette"), chosen == 0, (ImGuiSelectableFlags)0, default(Vector2)))
			{
				Config.MountId = 0u;
				Config.Save();
			}
			foreach (OwnedMount mount in owned)
			{
				if ((mountFilter.Length <= 0 || mount.Name.Contains(mountFilter, StringComparison.OrdinalIgnoreCase)) && ImGui.Selectable(ImU8String.op_Implicit(mount.Name), mount.Id == chosen, (ImGuiSelectableFlags)0, default(Vector2)))
				{
					Config.MountId = mount.Id;
					Config.Save();
				}
			}
			if (owned.Count == 0)
			{
				ImGui.TextColored(ref Theme.TextDisabled, ImU8String.op_Implicit("Reading your collection..."));
			}
			ImGui.EndCombo();
		}
		Note("Falls back to the roulette wherever this one can't be summoned, so a restricted duty still gets you a mount rather than nothing.");
	}

	private void DrawPhantomSettings(float width)
	{
		//IL_00b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_017d: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0228: Unknown result type (might be due to invalid IL or missing references)
		bool autoBuff = Config.PhantomBuffAtCrystals;
		if (EchoToggle.Draw("##phantombuff", "Keep buffs up on trips", ref autoBuff))
		{
			Config.PhantomBuffAtCrystals = autoBuff;
			Config.Save();
		}
		Note("Topped up during a trip, at the crystal you set off from or teleport to - anything missing or under five minutes, then it puts back whichever phantom job you were on. Never starts on its own while you are just standing about.");
		PhantomSnapshot state = plugin.PhantomState;
		ImGui.Spacing();
		if (!state.Available)
		{
			Note("Phantom levels show up once you're in the zone.");
			return;
		}
		byte freelancer = state.LevelOf(0);
		if (freelancer >= 15)
		{
			Vector4 accent = Theme.Accent;
			ImU8String val = default(ImU8String);
			((ImU8String)(ref val))._002Ector(55, 1);
			((ImU8String)(ref val)).AppendLiteral("Inquiring Mind (Freelancer ");
			((ImU8String)(ref val)).AppendFormatted<byte>(freelancer);
			((ImU8String)(ref val)).AppendLiteral(") - all of them in one cast.");
			ImGui.TextColored(ref accent, val);
		}
		else
		{
			Note($"Freelancer {freelancer}/{15}: at 15, Inquiring Mind " + "grants all of these at once instead of one job change each.", Theme.TextDim);
		}
		ImGui.Spacing();
		PhantomBuff[] buffs = PhantomJobs.Buffs;
		ImU8String val2 = default(ImU8String);
		foreach (PhantomBuff buff in buffs)
		{
			byte level = state.LevelOf(buff.JobId);
			bool can = level >= buff.JobLevel;
			Vector4 accent = (can ? Theme.Accent : Theme.TextDisabled);
			ImGui.TextColored(ref accent, ImU8String.op_Implicit(can ? "+" : "-"));
			ImGui.SameLine();
			accent = (can ? Theme.Text : Theme.TextDisabled);
			ImGui.TextColored(ref accent, ImU8String.op_Implicit(buff.Name));
			ImGui.SameLine();
			((ImU8String)(ref val2))._002Ector(10, 4);
			((ImU8String)(ref val2)).AppendLiteral("- ");
			((ImU8String)(ref val2)).AppendFormatted<string>(buff.ActionName);
			((ImU8String)(ref val2)).AppendLiteral(", Ph. ");
			((ImU8String)(ref val2)).AppendFormatted<string>(buff.JobName);
			((ImU8String)(ref val2)).AppendLiteral(" ");
			((ImU8String)(ref val2)).AppendFormatted<byte>(level);
			((ImU8String)(ref val2)).AppendLiteral("/");
			((ImU8String)(ref val2)).AppendFormatted<byte>(buff.JobLevel);
			ImGui.TextColored(ref Theme.TextDisabled, val2);
		}
	}

	private static bool ColourMatches(Vector4 a, Vector4 b)
	{
		if (MathF.Abs(a.X - b.X) < 0.01f && MathF.Abs(a.Y - b.Y) < 0.01f)
		{
			return MathF.Abs(a.Z - b.Z) < 0.01f;
		}
		return false;
	}

	private void DrawBugReportPopup()
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		//IL_013d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0176: Unknown result type (might be due to invalid IL or missing references)
		if (ImGui.BeginPopup(ImU8String.op_Implicit("##bugreport"), (ImGuiWindowFlags)0))
		{
			float scale = UiHelpers.Scale;
			float fieldWidth = 360f * scale;
			ImGui.PushTextWrapPos(fieldWidth);
			ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("Sent to the EchoNav Discord along with your plugin version, zone and navigation state."));
			ImGui.PopTextWrapPos();
			ImGui.Spacing();
			ImGui.SetNextItemWidth(fieldWidth);
			ImGui.InputTextMultiline(ImU8String.op_Implicit("##bugtext"), ref bugDescription, 2000, new Vector2(fieldWidth, 110f * scale), (ImGuiInputTextFlags)0, (ImGuiInputTextCallbackDelegate)null);
			ImGui.Spacing();
			ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("Name or Discord handle (optional)"));
			ImGui.SetNextItemWidth(fieldWidth);
			ImGui.InputText(ImU8String.op_Implicit("##bugname"), ref bugName, 64, (ImGuiInputTextFlags)0, (ImGuiInputTextCallbackDelegate)null);
			ImGui.Spacing();
			bool sending = BugReporter.State == BugReporter.SendState.Sending;
			string label = (sending ? "Sending..." : "Send");
			Vector2 size = new Vector2(fieldWidth, 26f * scale);
			bool enabled = !sending && !string.IsNullOrWhiteSpace(bugDescription);
			if (EchoButton.Draw("##sendbug", label, size, null, null, null, selected: false, enabled))
			{
				BugReporter.Send(BuildBugReport());
			}
			switch (BugReporter.State)
			{
			case BugReporter.SendState.Sent:
			{
				Vector4 accent = Theme.Accent;
				ImGui.TextColored(ref accent, ImU8String.op_Implicit("Sent - thank you."));
				break;
			}
			case BugReporter.SendState.Failed:
			{
				ImGui.PushTextWrapPos(fieldWidth);
				ImU8String val = default(ImU8String);
				((ImU8String)(ref val))._002Ector(15, 1);
				((ImU8String)(ref val)).AppendLiteral("Couldn't send: ");
				((ImU8String)(ref val)).AppendFormatted<string>(BugReporter.LastError);
				ImGui.TextColored(ref Theme.Bad, val);
				ImGui.PopTextWrapPos();
				break;
			}
			}
			ImGui.EndPopup();
		}
	}

	private BugReport BuildBugReport()
	{
		return new BugReport
		{
			Name = bugName,
			Description = bugDescription,
			Version = plugin.Version,
			Territory = plugin.Snapshot.TerritoryType,
			MeshState = plugin.NavMesh.State.ToString(),
			JourneyStage = plugin.Journey.Stage.ToString(),
			MovementStatus = plugin.MovementDriver.Status.ToString(),
			UsingHook = plugin.MovementDriver.UsingHook,
			UsingLiveCamera = plugin.MovementDriver.UsingLiveCamera,
			Calibrated = plugin.Configuration.HasFullCalibration
		};
	}
}
