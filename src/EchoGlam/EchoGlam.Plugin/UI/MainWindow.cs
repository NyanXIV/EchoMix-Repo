using System;
using System.Diagnostics;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Windowing;
using EchoGlam.Game;
using EchoGlam.Shared;
using EchoGlam.UI.Controls;

namespace EchoGlam.UI;

public sealed class MainWindow : Window
{
	private enum Tab
	{
		DressingRoom,
		Gallery,
		Profile
	}

	private static readonly string[] TabLabels = new string[3] { "Dressing Room", "Gallery", "Profile" };

	private static readonly string[] SettingsTabLabels = new string[2] { "General", "Changelog" };

	private const int ChangelogTab = 1;

	private readonly Plugin plugin;

	private readonly EchoTabs tabs = new EchoTabs();

	private readonly EchoTabs settingsTabs = new EchoTabs();

	private readonly DressingRoomTab dressingRoom;

	private readonly GalleryTab gallery;

	private readonly ProfileTab profile;

	private readonly SubmitPane submit;

	private int themeColors;

	private bool showSettings;

	private static readonly Vector2 MinimumSize = new Vector2(460f, 380f);

	private const float ChromeButtonDesign = 24f;

	private const string Wordmark = "ECHOGLAM";

	private const float MinimisedSize = 54f;

	private const FontAwesomeIcon MinimisedIcon = (FontAwesomeIcon)62803;

	private const float ResizeLerpSpeed = 16f;

	private readonly IntroSequence intro = new IntroSequence();

	private bool introRunning;

	private static readonly Vector2 IntroSize = new Vector2(420f, 230f);

	private bool minimised;

	private Vector2 animatedSize;

	private Vector2 animatedPos;

	private Vector2 targetPos;

	private bool animatingPosition;

	private Vector2? minimisedPressAt;

	private bool assertSizeOnce = true;

	private const string BugReportPopup = "##bugreport";

	private string bugReport = string.Empty;

	private string bugReportName = string.Empty;

	private static readonly Vector4 DiscordBlurple = new Vector4(0.345f, 0.396f, 0.949f, 1f);

	private const string DiscordInvite = "https://discord.gg/nJauXrNWx3";

	private Configuration Config => plugin.Configuration;

	private Vector2 TargetSize
	{
		get
		{
			if (!introRunning)
			{
				if (!minimised)
				{
					return new Vector2(Config.WindowWidth, Config.WindowHeight);
				}
				return new Vector2(54f, 54f);
			}
			return IntroSize;
		}
	}

	private bool FullyExpanded
	{
		get
		{
			if (!minimised && !introRunning)
			{
				return animatedSize.X >= TargetSize.X * 0.92f;
			}
			return false;
		}
	}

	private bool Settled
	{
		get
		{
			if (!minimised && !introRunning && !animatingPosition)
			{
				return animatedSize == TargetSize;
			}
			return false;
		}
	}

	private bool ChangelogUnread
	{
		get
		{
			if (!string.IsNullOrEmpty(ChangelogData.LatestVersion))
			{
				return Config.LastSeenChangelogVersion != ChangelogData.LatestVersion;
			}
			return false;
		}
	}

	public MainWindow(Plugin plugin)
		: base("EchoGlam###EchoGlamMain", (ImGuiWindowFlags)9, false)
	{
		this.plugin = plugin;
		dressingRoom = new DressingRoomTab(plugin);
		gallery = new GalleryTab(plugin);
		profile = new ProfileTab(plugin, gallery.Images);
		submit = new SubmitPane(plugin, plugin.Screenshots);
		gallery.OpenProfile += delegate(string id)
		{
			profile.View(id, delegate
			{
				tabs.SetImmediate(1);
			});
			tabs.SetImmediate(2);
		};
		gallery.Publish += delegate
		{
			submit.OpenForCurrentLook();
		};
		gallery.Edit += delegate(GlamourDetail entry)
		{
			submit.OpenForEdit(entry);
		};
		profile.OpenGlamour += delegate(string id)
		{
			gallery.Show(id, delegate
			{
				tabs.SetImmediate(2);
			});
			tabs.SetImmediate(1);
		};
		submit.Published += delegate
		{
			submit.Close();
			gallery.Reload();
		};
		submit.Removed += delegate
		{
			submit.Close();
			gallery.Reload();
		};
		minimised = Config.StartMinimised;
		introRunning = !minimised;
		animatedSize = TargetSize;
		tabs.SetImmediate(Math.Clamp(Config.LastTab, 0, TabLabels.Length - 1));
	}

	public override void OnOpen()
	{
		assertSizeOnce = true;
	}

	public void Dispose()
	{
		gallery.Dispose();
		submit.Dispose();
	}

	public override void PreDraw()
	{
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0130: Unknown result type (might be due to invalid IL or missing references)
		//IL_0136: Unknown result type (might be due to invalid IL or missing references)
		//IL_013c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0141: Unknown result type (might be due to invalid IL or missing references)
		//IL_011a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0120: Unknown result type (might be due to invalid IL or missing references)
		((Window)this).Flags = (ImGuiWindowFlags)9;
		Vector2 target = TargetSize;
		ImGuiIOPtr iO = ImGui.GetIO();
		float dt = ((ImGuiIOPtr)(ref iO)).DeltaTime;
		animatedSize = new Vector2(UiHelpers.Lerp(animatedSize.X, target.X, 16f, dt), UiHelpers.Lerp(animatedSize.Y, target.Y, 16f, dt));
		if (Vector2.Distance(animatedSize, target) < 1f)
		{
			animatedSize = target;
		}
		ApplyConstraints();
		if (assertSizeOnce)
		{
			((Window)this).Size = animatedSize;
			((Window)this).SizeCondition = (ImGuiCond)1;
			assertSizeOnce = false;
		}
		else if (Settled)
		{
			((Window)this).Size = null;
		}
		else
		{
			((Window)this).Size = animatedSize;
			((Window)this).SizeCondition = (ImGuiCond)1;
			((Window)this).Flags = (ImGuiWindowFlags)(((Window)this).Flags | 2);
		}
		if (!FullyExpanded)
		{
			((Window)this).Flags = (ImGuiWindowFlags)(((Window)this).Flags | 0x80);
		}
		if (Config.WindowLocked && !minimised)
		{
			((Window)this).Flags = (ImGuiWindowFlags)(((Window)this).Flags | 4);
		}
		if (introRunning)
		{
			((Window)this).Flags = (ImGuiWindowFlags)(((Window)this).Flags | 4);
			ImGuiViewportPtr viewport = ImGuiHelpers.MainViewport;
			((Window)this).Position = ((ImGuiViewportPtr)(ref viewport)).Pos + ((ImGuiViewportPtr)(ref viewport)).Size / 2f - IntroSize * ImGuiHelpers.GlobalScale / 2f;
			((Window)this).PositionCondition = (ImGuiCond)1;
			themeColors = Theme.Push();
		}
		else
		{
			ApplySavedPosition();
			themeColors = Theme.Push();
		}
	}

	public override void PostDraw()
	{
		Theme.Pop(themeColors);
	}

	public override void Draw()
	{
		//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
		if (!plugin.Screenshots.ShouldDraw())
		{
			return;
		}
		if (introRunning)
		{
			intro.Draw(plugin.Fonts);
			if (intro.Finished)
			{
				FinishIntro();
			}
			return;
		}
		RememberPosition();
		RememberSize();
		if (!FullyExpanded)
		{
			DrawMinimised();
			return;
		}
		DrawWindowBorder();
		Tab selected = (Tab)DrawHeader();
		if (selected != (Tab)Config.LastTab)
		{
			Config.LastTab = (int)selected;
			Config.Save();
		}
		if (tabs.ClickedThisFrame)
		{
			showSettings = false;
		}
		ImGuiStylePtr style = ImGui.GetStyle();
		ImGui.PushStyleVar((ImGuiStyleVar)0, ((ImGuiStylePtr)(ref style)).Alpha * tabs.ContentAlpha);
		if (ImGui.BeginChild(ImU8String.op_Implicit("##echoglamcontent"), ImGui.GetContentRegionAvail(), false, (ImGuiWindowFlags)0))
		{
			if (showSettings)
			{
				DrawSettings();
			}
			else if (submit.IsOpen)
			{
				submit.Draw();
			}
			else
			{
				switch (selected)
				{
				case Tab.DressingRoom:
					dressingRoom.Draw();
					break;
				case Tab.Gallery:
					gallery.Draw();
					break;
				case Tab.Profile:
					profile.Draw();
					break;
				}
			}
		}
		ImGui.EndChild();
		ImGui.PopStyleVar();
	}

	private void DrawMinimised()
	{
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0101: Unknown result type (might be due to invalid IL or missing references)
		//IL_010e: Unknown result type (might be due to invalid IL or missing references)
		//IL_016a: Unknown result type (might be due to invalid IL or missing references)
		//IL_018a: Unknown result type (might be due to invalid IL or missing references)
		//IL_020b: Unknown result type (might be due to invalid IL or missing references)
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
		float span = MathF.Max(1f, (Config.WindowWidth - 54f) * ImGuiHelpers.GlobalScale);
		float collapsed = Math.Clamp(1f - (size.X - 54f * ImGuiHelpers.GlobalScale) / span, 0f, 1f);
		using (plugin.Fonts.Icon.PushSafe())
		{
			string glyph = FontAwesomeExtensions.ToIconString((FontAwesomeIcon)62803);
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
			ImGui.SetTooltip(ImU8String.op_Implicit("EchoGlam - click to expand, drag to move"));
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

	private void ApplyConstraints()
	{
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		if (minimised || !FullyExpanded)
		{
			((Window)this).SizeConstraints = null;
			return;
		}
		WindowSizeConstraints value = default(WindowSizeConstraints);
		((WindowSizeConstraints)(ref value))._002Ector();
		((WindowSizeConstraints)(ref value)).MinimumSize = MinimumSize;
		((WindowSizeConstraints)(ref value)).MaximumSize = new Vector2(float.MaxValue, float.MaxValue);
		((Window)this).SizeConstraints = value;
	}

	private void FinishIntro()
	{
		introRunning = false;
		animatedSize = IntroSize;
		animatedPos = ImGui.GetWindowPos();
		targetPos = ((Config.FullWindowX > -99999f && Config.FullWindowY > -99999f) ? new Vector2(Config.FullWindowX, Config.FullWindowY) : (animatedPos - (new Vector2(Config.WindowWidth, Config.WindowHeight) - IntroSize) * ImGuiHelpers.GlobalScale / 2f));
		animatingPosition = true;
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

	private int DrawHeader()
	{
		float scale = UiHelpers.Scale;
		float chrome = 24f * scale;
		float chromeGap = 6f * scale;
		float gapAfterWordmark = 20f * scale;
		Vector2 rowOrigin = ImGui.GetCursorScreenPos();
		float contentWidth = ImGui.GetContentRegionAvail().X;
		Vector2 wordmarkSize;
		using (plugin.Fonts.Header.PushSafe())
		{
			wordmarkSize = UiHelpers.MeasureWordmark("ECHOGLAM");
		}
		float stripHeight = EchoTabs.MeasureHeight();
		float stripNaturalWidth = EchoTabs.MeasureWidth(TabLabels);
		float chromeWidth = chrome * 5f + chromeGap * 4f;
		float chromeX = rowOrigin.X + contentWidth - chromeWidth;
		float inlineStart = rowOrigin.X + wordmarkSize.X + gapAfterWordmark;
		bool inline = inlineStart + stripNaturalWidth <= chromeX - gapAfterWordmark;
		float topRowHeight = MathF.Max(MathF.Max(wordmarkSize.Y, chrome), inline ? stripHeight : 0f);
		using (plugin.Fonts.Header.PushSafe())
		{
			UiHelpers.DrawWordmark("ECHOGLAM", new Vector2(rowOrigin.X, rowOrigin.Y + (topRowHeight - wordmarkSize.Y) / 2f));
		}
		DrawChromeButtons(new Vector2(chromeX, rowOrigin.Y + (topRowHeight - chrome) / 2f), chrome, chromeGap);
		Vector2 stripOrigin = (inline ? new Vector2(inlineStart, rowOrigin.Y + (topRowHeight - stripHeight) / 2f) : new Vector2(rowOrigin.X, rowOrigin.Y + topRowHeight + 4f * scale));
		float stripWidth = (inline ? MathF.Max(0f, chromeX - gapAfterWordmark - stripOrigin.X) : contentWidth);
		int result = tabs.Draw("##echoglamtabs", TabLabels, stripOrigin, stripWidth);
		ImGui.SetCursorScreenPos(new Vector2(y: MathF.Max(rowOrigin.Y + topRowHeight, stripOrigin.Y + stripHeight) + 10f * scale, x: rowOrigin.X));
		return result;
	}

	private void RememberSize()
	{
		if (Settled)
		{
			Vector2 live = ImGui.GetWindowSize() / MathF.Max(0.01f, ImGuiHelpers.GlobalScale);
			if (!(MathF.Abs(live.X - Config.WindowWidth) < 1f) || !(MathF.Abs(live.Y - Config.WindowHeight) < 1f))
			{
				Config.WindowWidth = live.X;
				Config.WindowHeight = live.Y;
				animatedSize = new Vector2(Config.WindowWidth, Config.WindowHeight);
				Config.Save();
			}
		}
	}

	private void DrawChromeButtons(Vector2 screenPos, float buttonSize, float gap)
	{
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		float x = screenPos.X;
		ImGui.SetCursorScreenPos(new Vector2(x, screenPos.Y));
		bool locked = Config.WindowLocked;
		if (EchoButton.BareIcon("##lock", plugin.Fonts.Icon, (FontAwesomeIcon)(locked ? 61475 : 62401), buttonSize, locked ? "Window is pinned. Click to let it move again." : "Pin the window in place.", locked))
		{
			Config.WindowLocked = !locked;
			Config.Save();
		}
		x += buttonSize + gap;
		ImGui.SetCursorScreenPos(new Vector2(x, screenPos.Y));
		if (EchoButton.BareIcon("##reportbug", plugin.Fonts.Icon, (FontAwesomeIcon)61832, buttonSize, "Report a bug"))
		{
			BugReporter.Reset();
			ImGui.OpenPopup(ImU8String.op_Implicit("##bugreport"), (ImGuiPopupFlags)0);
		}
		DrawBugReportPopup();
		x += buttonSize + gap;
		ImGui.SetCursorScreenPos(new Vector2(x, screenPos.Y));
		if (EchoButton.BareIcon("##settings", plugin.Fonts.Icon, (FontAwesomeIcon)61459, buttonSize, showSettings ? "Back" : "Settings", showSettings))
		{
			showSettings = !showSettings;
			if (showSettings && ChangelogUnread)
			{
				settingsTabs.SetImmediate(1);
			}
		}
		if (ChangelogUnread)
		{
			DrawUnreadDot(new Vector2(x + buttonSize, screenPos.Y));
		}
		x += buttonSize + gap;
		ImGui.SetCursorScreenPos(new Vector2(x, screenPos.Y));
		if (EchoButton.BareIcon("##minimise", plugin.Fonts.Icon, (FontAwesomeIcon)61542, buttonSize, "Minimise"))
		{
			SetMinimised(value: true);
		}
		x += buttonSize + gap;
		ImGui.SetCursorScreenPos(new Vector2(x, screenPos.Y));
		if (EchoButton.BareIcon("##close", plugin.Fonts.Icon, (FontAwesomeIcon)61453, buttonSize, "Close"))
		{
			((Window)this).IsOpen = false;
		}
		ImGui.SetCursorScreenPos(cursorScreenPos);
	}

	private static void DrawUnreadDot(Vector2 corner)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		((ImDrawListPtr)(ref drawList)).AddCircleFilled(corner - new Vector2(3f * scale, -3f * scale), 3.5f * scale, ImGui.GetColorU32(Theme.Accent));
	}

	private static void DrawPlaceholder(string title, string what, string status)
	{
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		ImGui.Dummy(new Vector2(0f, 40f * scale));
		Theme.SectionHeader(title);
		ImGui.Dummy(new Vector2(0f, 6f * scale));
		ImGui.PushTextWrapPos(ImGui.GetContentRegionAvail().X);
		ImGui.TextUnformatted(ImU8String.op_Implicit(what));
		ImGui.Dummy(new Vector2(0f, 8f * scale));
		ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit(status));
		ImGui.PopTextWrapPos();
	}

	private void DrawSettings()
	{
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		Vector2 origin = ImGui.GetCursorScreenPos();
		int num = settingsTabs.Draw("##echoglamsettingstabs", SettingsTabLabels, origin, ImGui.GetContentRegionAvail().X, ChangelogUnread ? 1 : (-1));
		ImGui.SetCursorScreenPos(new Vector2(origin.X, origin.Y + EchoTabs.MeasureHeight() + 10f * scale));
		ImGuiStylePtr style = ImGui.GetStyle();
		ImGui.PushStyleVar((ImGuiStyleVar)0, ((ImGuiStylePtr)(ref style)).Alpha * settingsTabs.ContentAlpha);
		if (num == 1)
		{
			DrawChangelog();
		}
		else
		{
			DrawGeneralSettings();
		}
		ImGui.PopStyleVar();
	}

	private void DrawGeneralSettings()
	{
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0259: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		Theme.SectionHeader("Appearance");
		ImGui.Dummy(new Vector2(0f, 4f * scale));
		ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("Accent colour"));
		ImGui.Dummy(new Vector2(0f, 4f * scale));
		float available = ImGui.GetContentRegionAvail().X;
		float swatch = 26f * scale;
		float swatchGap = 8f * scale;
		float x = 0f;
		(string, Vector4)[] presets = Theme.Presets;
		for (int i = 0; i < presets.Length; i++)
		{
			(string, Vector4) tuple = presets[i];
			string name = tuple.Item1;
			Vector4 colour = tuple.Item2;
			float width = EchoButton.ContentSize(name).X;
			if (x > 0f && x + width > available)
			{
				x = 0f;
			}
			else if (x > 0f)
			{
				ImGui.SameLine(0f, swatchGap);
			}
			bool isCurrent = ColoursMatch(Theme.Accent, colour);
			string id = "##accent" + name;
			Vector2 size = new Vector2(0f, swatch);
			Vector4? accentOverride = colour;
			bool selected = isCurrent;
			if (EchoButton.Draw(id, name, size, accentOverride, null, null, selected))
			{
				Theme.ApplyAccent(colour);
				Config.AccentColour = colour;
				Config.Save();
			}
			x += width + swatchGap;
		}
		ImGui.Dummy(new Vector2(0f, 10f * scale));
		Vector3 custom = new Vector3(Theme.Accent.X, Theme.Accent.Y, Theme.Accent.Z);
		if (ImGui.ColorEdit3(ImU8String.op_Implicit("Custom"), ref custom, (ImGuiColorEditFlags)32))
		{
			Vector4 chosen = new Vector4(custom.X, custom.Y, custom.Z, 1f);
			Theme.ApplyAccent(chosen);
			Config.AccentColour = chosen;
			Config.Save();
		}
		ImGui.Dummy(new Vector2(0f, 14f * scale));
		Theme.SectionHeader("Community");
		ImGui.Dummy(new Vector2(0f, 4f * scale));
		ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("Ask a question, show off a glamour, or hear about updates."));
		ImGui.Dummy(new Vector2(0f, 6f * scale));
		DrawClickableLink("Join our Discord", DiscordBlurple, "https://discord.gg/nJauXrNWx3");
	}

	private void DrawBugReportPopup()
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_016f: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ac: Unknown result type (might be due to invalid IL or missing references)
		if (ImGui.BeginPopup(ImU8String.op_Implicit("##bugreport"), (ImGuiWindowFlags)0))
		{
			float scale = UiHelpers.Scale;
			float width = 280f * scale;
			Vector4 accent = Theme.Accent;
			ImGui.TextColored(ref accent, ImU8String.op_Implicit("Report a Bug"));
			ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + width);
			ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("Goes to the EchoGlam Discord with your version attached."));
			ImGui.PopTextWrapPos();
			ImGui.Spacing();
			ImGui.InputTextMultiline(ImU8String.op_Implicit("##bugtext"), ref bugReport, 2000, new Vector2(width, 72f * scale), (ImGuiInputTextFlags)0, (ImGuiInputTextCallbackDelegate)null);
			ImGui.Spacing();
			ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("Name or Discord handle (optional)"));
			ImGui.SetNextItemWidth(width);
			ImGui.InputTextWithHint(ImU8String.op_Implicit("##bugname"), ImU8String.op_Implicit("leave blank to stay anonymous"), ref bugReportName, 64, (ImGuiInputTextFlags)0, (ImGuiInputTextCallbackDelegate)null);
			ImGui.Spacing();
			bool sending = BugReporter.State == BugReporter.SendState.Sending;
			string label = (sending ? "Sending..." : "Send");
			Vector2 size = new Vector2(100f * scale, 26f * scale);
			bool enabled = !sending && bugReport.Trim().Length > 0;
			if (EchoButton.Draw("##sendbug", label, size, null, null, null, selected: false, enabled))
			{
				BugReporter.Send(BuildBugReport());
			}
			ImGui.SameLine();
			switch (BugReporter.State)
			{
			case BugReporter.SendState.Sent:
				accent = Theme.Accent;
				ImGui.TextColored(ref accent, ImU8String.op_Implicit("Sent - thank you."));
				bugReport = string.Empty;
				break;
			case BugReporter.SendState.Failed:
			{
				ImU8String val = default(ImU8String);
				((ImU8String)(ref val))._002Ector(8, 1);
				((ImU8String)(ref val)).AppendLiteral("Failed: ");
				((ImU8String)(ref val)).AppendFormatted<string>(BugReporter.LastError);
				ImGui.TextColored(ref Theme.Warning, val);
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
			Description = bugReport.Trim(),
			Name = bugReportName.Trim(),
			Version = plugin.Version,
			Relay = (RelayEndpoints.UsingLive ? "live" : "dev"),
			Tab = TabLabels[Math.Clamp(tabs.Selected, 0, TabLabels.Length - 1)],
			Scale = UiHelpers.Scale,
			AppearanceAvailable = Appearance.LayoutTrusted,
			SlotsOverridden = plugin.Wardrobe.Current.Count,
			CatalogueSize = plugin.Items.Count
		};
	}

	private static void DrawClickableLink(string label, Vector4 colour, string url)
	{
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		bool num = ImGui.IsMouseHoveringRect(cursorScreenPos, cursorScreenPos + ImGui.CalcTextSize(ImU8String.op_Implicit(label), false, -1f));
		ImGui.TextColored(ref colour, ImU8String.op_Implicit(label));
		if (!num)
		{
			return;
		}
		ImGui.SetMouseCursor((ImGuiMouseCursor)7);
		Vector2 min = ImGui.GetItemRectMin();
		Vector2 max = ImGui.GetItemRectMax();
		ImDrawListPtr windowDrawList = ImGui.GetWindowDrawList();
		((ImDrawListPtr)(ref windowDrawList)).AddLine(new Vector2(min.X, max.Y), new Vector2(max.X, max.Y), ImGui.GetColorU32(colour));
		if (!ImGui.IsMouseClicked((ImGuiMouseButton)0))
		{
			return;
		}
		try
		{
			Process.Start(new ProcessStartInfo
			{
				FileName = url,
				UseShellExecute = true
			});
		}
		catch (Exception ex)
		{
			Plugin.Log.Error(ex, "[EchoGlam] Failed to open the Discord invite.", Array.Empty<object>());
		}
	}

	private void DrawChangelog()
	{
		//IL_0018: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		float scale = UiHelpers.Scale;
		if (ChangelogData.Entries.Length == 0)
		{
			ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("Nothing here yet - this is where update notes will appear."));
			return;
		}
		if (ChangelogUnread)
		{
			Config.LastSeenChangelogVersion = ChangelogData.LatestVersion;
			Config.Save();
		}
		ChangelogEntry[] entries = ChangelogData.Entries;
		foreach (ChangelogEntry entry in entries)
		{
			Vector4 accent = Theme.Accent;
			ImGui.TextColored(ref accent, ImU8String.op_Implicit(entry.Version));
			ImGui.PushTextWrapPos(ImGui.GetContentRegionAvail().X);
			string[] highlights = entry.Highlights;
			foreach (string obj in highlights)
			{
				ImGui.Bullet();
				ImGui.SameLine();
				ImGui.TextUnformatted(ImU8String.op_Implicit(obj));
			}
			ImGui.PopTextWrapPos();
			ImGui.Dummy(new Vector2(0f, 8f * scale));
		}
	}

	private static bool ColoursMatch(Vector4 a, Vector4 b)
	{
		if (MathF.Abs(a.X - b.X) < 0.01f && MathF.Abs(a.Y - b.Y) < 0.01f)
		{
			return MathF.Abs(a.Z - b.Z) < 0.01f;
		}
		return false;
	}
}
