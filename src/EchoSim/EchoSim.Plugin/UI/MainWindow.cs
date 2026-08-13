using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Interface;
using Dalamud.Interface.ManagedFontAtlas;
using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Interface.Windowing;
using Dalamud.Plugin;
using EchoSim.Game;
using EchoSim.Shared;
using EchoSim.Sim;
using EchoSim.Sim.Analysis;
using EchoSim.Sim.Engine;
using EchoSim.Sim.Jobs;
using EchoSim.Sim.Validation;
using EchoSim.UI.Controls;
using Lumina.Data;
using Lumina.Excel.Sheets;
using Lumina.Text.ReadOnly;

namespace EchoSim.UI;

public sealed class MainWindow : Window
{
	private enum ViewMode
	{
		Main,
		Settings
	}

	private readonly record struct CardFigures(double Dps, double Damage, double Gcds, double Delay);

	private readonly record struct StatDelta(double Amount, string Text, bool HigherIsBetter);

	private readonly record struct FightLabel(string Short, string Full);

	private LeaderboardBoard? board;

	private string? boardError;

	private bool boardLoading;

	private string boardLoadedFor = string.Empty;

	private const int BoardLimit = 20;

	private const uint JobIconBase = 62800u;

	private readonly Plugin plugin;

	private SimResult? result;

	private string statusMessage = string.Empty;

	private Vector4 statusColor = Theme.TextDim;

	private float[] buckets = Array.Empty<float>();

	private ViewMode currentView;

	private ViewMode? pendingView;

	private float contentAlpha = 1f;

	private const float FadeSpeed = 14f;

	private int themeColors;

	private const float MinimisedSize = 54f;

	private bool minimised;

	private const float ResizeLerpSpeed = 16f;

	private Vector2 animatedSize;

	private Vector2 animatedPos;

	private Vector2 targetPos;

	private bool animatingPosition;

	private Vector2? minimisedPressAt;

	private Vector2 settingsPanelPos;

	private float settingsPanelWidth;

	private const float SettingsPanelPad = 14f;

	private const float SettingsColumnGap = 12f;

	private static readonly string[] SettingsTabLabels = new string[3] { "General", "Live Score (BETA)", "Changelog" };

	private const int ChangelogTabIndex = 2;

	private string bugReport = string.Empty;

	private string bugReportName = string.Empty;

	private int lastTab;

	private const string BugReportPopup = "##bugreport";

	private static readonly string[] MainTabLabels = new string[9] { "Setup", "Breakdown", "Timeline", "Burst", "Opener", "Gear Compare", "Analysis", "Leaderboards", "Profile" };

	private const int LeaderboardsTabIndex = 7;

	private const int ProfileTabIndex = 8;

	private readonly EchoTabs mainTabs = new EchoTabs();

	private readonly EchoTabs settingsTabs = new EchoTabs();

	private const float CountUpSeconds = 0.75f;

	private int resultGeneration;

	private int animatedGeneration = -1;

	private float countUpStartedAt;

	private CardFigures? previousFigures;

	private CardFigures? currentFigures;

	private const float LabelColumn = 108f;

	private const float FieldWidth = 230f;

	private static readonly float[] DurationTicks = new float[4] { 300f, 600f, 720f, 960f };

	private const float MinTargets = 1f;

	private const float MaxTargets = 5f;

	private static readonly float[] TargetTicks = new float[5] { 1f, 2f, 3f, 4f, 5f };

	private static readonly GearSlot[] ArmourSlots = new GearSlot[6]
	{
		GearSlot.Weapon,
		GearSlot.Head,
		GearSlot.Body,
		GearSlot.Hands,
		GearSlot.Legs,
		GearSlot.Feet
	};

	private const float GearSquare = 42f;

	private const float GearGap = 6f;

	private string? relicStatCleared;

	private string? drawFailure;

	private string gearFilter = string.Empty;

	private List<Finding> gearFindings = new List<Finding>();

	private const float StatInputWidth = 140f;

	private string logInput = string.Empty;

	private string logStatus = string.Empty;

	private Vector4 logStatusColor = Theme.TextDim;

	private bool logBusy;

	private LogReportInfo? loadedReport;

	private int selectedFightId = -1;

	private int selectedPlayerId = -1;

	private Dictionary<int, FightLabel> fightLabels = new Dictionary<int, FightLabel>();

	private const float CardTextInset = 38f;

	private const float CardPaddingY = 12f;

	private CombatTimeline? analysedFight;

	private List<AnalysisFinding> analysisFindings = new List<AnalysisFinding>();

	private SimResult? analysisReference;

	private bool analysisOnReferenceGear;

	private JobDefinition? analysedJob;

	private double? analysedParse;

	private double? analysedRankedDps;

	private float parseShownAt;

	private List<string> analysisUnmapped = new List<string>();

	private const float RestingParseSize = 42f;

	private static readonly Vector2[] GlowOffsets = new Vector2[4]
	{
		new Vector2(-2f, 0f),
		new Vector2(2f, 0f),
		new Vector2(0f, -2f),
		new Vector2(0f, 2f)
	};

	private const double BucketSeconds = 10.0;

	private LeaderboardProfile? profile;

	private string? profileError;

	private bool profileLoading;

	private string profileLoadedFor = string.Empty;

	private (string Character, string World)? profileTarget;

	private bool profileFromBoard;

	private const int PodiumRanks = 3;

	private static float EncounterButtonPad => UiHelpers.S(12f);

	private static float PodiumGap => UiHelpers.S(10f);

	private static float PodiumCardPad => UiHelpers.S(14f);

	private static float PodiumIconGap => UiHelpers.S(8f);

	private Configuration Config => plugin.Configuration;

	private bool FullyExpanded
	{
		get
		{
			if (!minimised)
			{
				return animatedSize.X >= Config.WindowWidth * 0.92f;
			}
			return false;
		}
	}

	private bool JobImplemented => JobRegistry.IsImplemented(Config.SelectedJobId);

	private bool HasUnseenChangelog => Config.LastSeenChangelogVersion != ChangelogData.LatestVersion;

	private bool ExplainingAHealer
	{
		get
		{
			//IL_0011: Unknown result type (might be due to invalid IL or missing references)
			//IL_0016: Unknown result type (might be due to invalid IL or missing references)
			IPlayerCharacter localPlayer = Plugin.ObjectTable.LocalPlayer;
			uint played = ((localPlayer != null) ? ((ICharacter)localPlayer).ClassJob.RowId : 0u);
			return JobRegistry.ForOrDefault((played != 0) ? played : Config.SelectedJobId).CreateSim().Role.UsesPiety();
		}
	}

	private static float CardInnerPad => UiHelpers.S(14f);

	private static GearSlot[] AccessorySlots
	{
		get
		{
			if (GearCatalog.For(GearSlot.OffHand).Count > 0)
			{
				return new GearSlot[6]
				{
					GearSlot.OffHand,
					GearSlot.Ears,
					GearSlot.Neck,
					GearSlot.Wrists,
					GearSlot.RingL,
					GearSlot.RingR
				};
			}
			return new GearSlot[5]
			{
				GearSlot.Ears,
				GearSlot.Neck,
				GearSlot.Wrists,
				GearSlot.RingL,
				GearSlot.RingR
			};
		}
	}

	private static float GearColumnHeight => UiHelpers.S((float)ArmourSlots.Length * 48f + 40f);

	private static float PortraitSize => UiHelpers.S(96f);

	private static float ProfileCardPad => UiHelpers.S(14f);

	private static float FightCardGap => UiHelpers.S(10f);

	private static float MinFightCardWidth => UiHelpers.S(168f);

	private void DrawLeaderboardsTab()
	{
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_013d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0122: Unknown result type (might be due to invalid IL or missing references)
		ImGui.Spacing();
		uint jobId = Config.SelectedJobId;
		JobDefinition definition = JobRegistry.For(jobId);
		if ((object)definition == null)
		{
			ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("That job isn't simulated yet, so it has no board."));
			return;
		}
		if ((object)Encounters.ByKey(Config.LeaderboardEncounter) == null)
		{
			Config.LeaderboardEncounter = Encounters.All[0].Key;
			plugin.SaveConfig();
		}
		DrawEncounterPicker();
		ImGui.Spacing();
		if (definition.CreateSim().Role.UsesPiety())
		{
			TextWrappedColored(Theme.TextDisabled, "Healers rank against healers - the ceiling never heals, so 100 isn't reachable.");
		}
		string key = $"{Config.LeaderboardEncounter}:{jobId}";
		if (key != boardLoadedFor && !boardLoading)
		{
			LoadBoard(Config.LeaderboardEncounter, jobId, key);
		}
		if (!Config.ShareToLeaderboards)
		{
			DrawOptInPrompt();
		}
		if (boardLoading && board == null)
		{
			ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("Loading..."));
			return;
		}
		string error = boardError;
		if (error != null)
		{
			ImGui.TextColored(ref Theme.Warning, ImU8String.op_Implicit(error));
			return;
		}
		LeaderboardBoard shown = board;
		if (shown != null)
		{
			DrawBoard(shown, definition);
		}
	}

	private void DrawBoard(LeaderboardBoard shown, JobDefinition definition)
	{
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		if (shown.Top.Count == 0)
		{
			ImGui.Spacing();
			ImU8String val = default(ImU8String);
			((ImU8String)(ref val))._002Ector(63, 1);
			((ImU8String)(ref val)).AppendLiteral("No ");
			((ImU8String)(ref val)).AppendFormatted<string>(definition.Name);
			((ImU8String)(ref val)).AppendLiteral(" has posted a score on this fight yet. Yours would be first.");
			ImGui.TextColored(ref Theme.TextDim, val);
		}
		else
		{
			DrawPodium(shown);
			ImGui.Spacing();
			DrawBoardList(shown);
		}
	}

	private void DrawEncounterPicker()
	{
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		bool first = true;
		EncounterDef[] all = Encounters.All;
		foreach (EncounterDef encounter in all)
		{
			if (!first)
			{
				ImGui.SameLine(0f, 6f);
			}
			first = false;
			bool selected = Config.LeaderboardEncounter == encounter.Key;
			Vector2 size = new Vector2(ImGui.CalcTextSize(ImU8String.op_Implicit(encounter.Short), false, -1f).X + EncounterButtonPad * 2f, ImGui.GetFrameHeight());
			string id = "##board_" + encounter.Key;
			string label = encounter.Short;
			bool selected2 = selected;
			string name = encounter.Name;
			if (EchoButton.Draw(id, label, size, null, null, null, selected2, enabled: true, name))
			{
				Config.LeaderboardEncounter = encounter.Key;
				plugin.SaveConfig();
			}
		}
	}

	private void DrawOptInPrompt()
	{
		ImGui.Spacing();
		bool share = Config.ShareToLeaderboards;
		if (EchoToggle.Draw("##sharelb_inline", "Post my kills to these boards", ref share))
		{
			Config.ShareToLeaderboards = share;
			plugin.SaveConfig();
		}
		TextWrappedColored(Theme.TextDisabled, "Off. Nothing about you is sent anywhere. Switching it on publishes your character name and world alongside a score, but only for fights you actually clear.");
		ImGui.Spacing();
		ImGui.Separator();
	}

	private void DrawPodium(LeaderboardBoard shown)
	{
		float cardWidth = (ImGui.GetContentRegionAvail().X - PodiumGap * 2f) / 3f;
		int titleLines = 1;
		foreach (LeaderboardEntry entry in shown.Top.Take(3))
		{
			titleLines = Math.Max(titleLines, TitleLines(entry, cardWidth));
		}
		float extra = (float)(titleLines - 1) * ImGui.GetTextLineHeight();
		int[] order = new int[3] { 1, 0, 2 };
		for (int slot = 0; slot < order.Length; slot++)
		{
			int index = order[slot];
			if (index < shown.Top.Count)
			{
				if (slot > 0)
				{
					ImGui.SameLine(0f, PodiumGap);
				}
				DrawPodiumCard(shown.Top[index], cardWidth, index == 0, extra);
			}
		}
	}

	private static int TitleLines(LeaderboardEntry entry, float cardWidth)
	{
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		float available = cardWidth - PodiumCardPad * 2f - ImGui.GetFrameHeight() - PodiumIconGap;
		if (!(ImGui.CalcTextSize(ImU8String.op_Implicit(RankLine(entry)), false, -1f).X > available))
		{
			return 1;
		}
		return 2;
	}

	private static string RankLine(LeaderboardEntry entry)
	{
		return Ordinal(entry.Rank) + " - " + PodiumTitles.For(entry.JobId, entry.Rank);
	}

	private void DrawPodiumCard(LeaderboardEntry entry, float width, bool winner, float extraHeight)
	{
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		//IL_0115: Unknown result type (might be due to invalid IL or missing references)
		//IL_0129: Unknown result type (might be due to invalid IL or missing references)
		//IL_0150: Unknown result type (might be due to invalid IL or missing references)
		float height = UiHelpers.S(winner ? 132f : 116f) + extraHeight;
		Vector4 medal = MedalFor(entry.Rank);
		Theme.BeginCard($"##podium{entry.Rank}", new Vector2(width, height), medal);
		DrawJobMedal(entry.JobId, medal);
		ImGui.SameLine(0f, PodiumIconGap);
		ImGui.AlignTextToFramePadding();
		ImGui.PushStyleColor((ImGuiCol)0, medal);
		ImGui.PushTextWrapPos(width - PodiumCardPad);
		ImGui.TextWrapped(ImU8String.op_Implicit(RankLine(entry)));
		ImGui.PopTextWrapPos();
		ImGui.PopStyleColor();
		(double, string, byte, byte, byte) band = ParseBands.For(entry.Score);
		Vector4 colour = new Vector4((float)(int)band.Item3 / 255f, (float)(int)band.Item4 / 255f, (float)(int)band.Item5 / 255f, 1f);
		using (plugin.Fonts.Numeric.PushSafe())
		{
			ImU8String val = new ImU8String(0, 1);
			((ImU8String)(ref val)).AppendFormatted<double>(entry.Score, "F2");
			ImGui.TextColored(ref colour, val);
		}
		DrawPlayerName(entry);
		ImGui.TextColored(ref Theme.TextDisabled, ImU8String.op_Implicit(entry.World));
		Theme.EndCard();
	}

	private static void DrawJobMedal(uint jobId, Vector4 medal)
	{
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		float size = ImGui.GetFrameHeight();
		IDalamudTextureWrap icon = GameData.Icon(62800 + jobId);
		if (icon == null)
		{
			ImGui.Dummy(new Vector2(size, size));
		}
		else
		{
			ImGui.Image(icon.Handle, new Vector2(size, size), Vector2.Zero, Vector2.One, medal);
		}
	}

	private static Vector4 MedalFor(int rank)
	{
		return rank switch
		{
			1 => new Vector4(0.92f, 0.76f, 0.33f, 1f), 
			2 => new Vector4(0.78f, 0.81f, 0.86f, 1f), 
			_ => new Vector4(0.8f, 0.52f, 0.29f, 1f), 
		};
	}

	private void DrawBoardList(LeaderboardBoard shown)
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_006d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0132: Unknown result type (might be due to invalid IL or missing references)
		if (!ImGui.BeginTable(ImU8String.op_Implicit("##boardlist"), 4, (ImGuiTableFlags)24640, default(Vector2), 0f))
		{
			return;
		}
		ImGui.TableSetupColumn(ImU8String.op_Implicit("#"), (ImGuiTableColumnFlags)8, 44f, 0u);
		ImGui.TableSetupColumn(ImU8String.op_Implicit("Player"), (ImGuiTableColumnFlags)0, 0f, 0u);
		ImGui.TableSetupColumn(ImU8String.op_Implicit("World"), (ImGuiTableColumnFlags)0, 0f, 0u);
		ImGui.TableSetupColumn(ImU8String.op_Implicit("Score"), (ImGuiTableColumnFlags)8, 78f, 0u);
		foreach (LeaderboardEntry entry in shown.Top.Skip(3))
		{
			DrawBoardRow(entry);
		}
		LeaderboardEntry you = shown.You;
		if (you != null)
		{
			ImGui.TableNextRow();
			ImGui.TableNextColumn();
			ImGui.TextColored(ref Theme.TextDisabled, ImU8String.op_Implicit("..."));
			DrawBoardRow(you);
		}
		ImGui.EndTable();
		ImGui.Spacing();
		ImGui.TextColored(ref Theme.TextDisabled, ImU8String.op_Implicit((shown.TotalEntries == 1) ? "1 ranked player on this board." : $"{shown.TotalEntries:N0} ranked players on this board."));
	}

	private void DrawBoardRow(LeaderboardEntry entry)
	{
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
		ImGui.TableNextRow();
		ImGui.TableNextColumn();
		ImU8String val = default(ImU8String);
		((ImU8String)(ref val))._002Ector(0, 1);
		((ImU8String)(ref val)).AppendFormatted<int>(entry.Rank);
		ImGui.TextColored(ref Theme.TextDim, val);
		ImGui.TableNextColumn();
		DrawPlayerName(entry);
		ImGui.TableNextColumn();
		ImGui.TextColored(ref Theme.TextDisabled, ImU8String.op_Implicit(entry.World));
		ImGui.TableNextColumn();
		(double, string, byte, byte, byte) band = ParseBands.For(entry.Score);
		Vector4 vector = new Vector4((float)(int)band.Item3 / 255f, (float)(int)band.Item4 / 255f, (float)(int)band.Item5 / 255f, 1f);
		ImU8String val2 = default(ImU8String);
		((ImU8String)(ref val2))._002Ector(0, 1);
		((ImU8String)(ref val2)).AppendFormatted<double>(entry.Score, "F2");
		ImGui.TextColored(ref vector, val2);
		if (!entry.Verified)
		{
			ImGui.SameLine(0f, 6f);
			DrawProvisionalMark(entry);
		}
	}

	private void DrawPlayerName(LeaderboardEntry entry)
	{
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		Vector4 vector = (entry.IsYou ? Theme.Accent : Theme.Text);
		ImGui.TextColored(ref vector, ImU8String.op_Implicit(entry.Character));
		if (ImGui.IsItemHovered())
		{
			ImGui.SetMouseCursor((ImGuiMouseCursor)7);
			Vector2 min = ImGui.GetItemRectMin();
			Vector2 max = ImGui.GetItemRectMax();
			uint colour = ImGui.GetColorU32(entry.IsYou ? Theme.Accent : Theme.Text);
			ImDrawListPtr windowDrawList = ImGui.GetWindowDrawList();
			((ImDrawListPtr)(ref windowDrawList)).AddLine(new Vector2(min.X, max.Y), new Vector2(max.X, max.Y), colour, 1f);
			if (ImGui.IsItemClicked())
			{
				OpenProfile(entry.Character, entry.World);
			}
		}
	}

	private void DrawProvisionalMark(LeaderboardEntry entry)
	{
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		using (plugin.Fonts.Icon.PushSafe())
		{
			ImGui.TextColored(ref Theme.Warning, ImU8String.op_Implicit(FontAwesomeExtensions.ToIconString((FontAwesomeIcon)61546)));
		}
		if (ImGui.IsItemHovered())
		{
			UiHelpers.WrappedTooltip($"Not ranked yet. The board only lists scores confirmed against an FFLogs report, and yours hasn't been matched to one.\n\n{Ordinal(entry.Rank)} is where this {entry.Score:F2} would place you once it is.\n\n" + "Upload the fight to FFLogs and it'll be found and ranked on its own - there's nothing else for you to do.");
		}
	}

	private void LoadBoard(string encounter, uint jobId, string key)
	{
		boardLoading = true;
		boardError = null;
		boardLoadedFor = key;
		string ownerKey = plugin.OwnerKey();
		Task.Run(async delegate
		{
			try
			{
				LeaderboardBoard loaded = await LeaderboardClient.GetBoardAsync(encounter, jobId, 20, ownerKey, CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
				board = loaded;
				boardError = null;
			}
			catch (Exception ex)
			{
				board = null;
				boardError = ex.Message;
			}
			finally
			{
				boardLoading = false;
			}
		});
	}

	public MainWindow(Plugin plugin)
		: base("EchoSim###EchoSimMain", (ImGuiWindowFlags)3, false)
	{
		this.plugin = plugin;
		((Window)this).SizeCondition = (ImGuiCond)1;
	}

	public override void PreDraw()
	{
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_0119: Unknown result type (might be due to invalid IL or missing references)
		//IL_0123: Unknown result type (might be due to invalid IL or missing references)
		//IL_0103: Unknown result type (might be due to invalid IL or missing references)
		//IL_0109: Unknown result type (might be due to invalid IL or missing references)
		UiHelpers.SampleScale();
		Vector2 target = (minimised ? new Vector2(54f, 54f) : new Vector2(Config.WindowWidth, Config.WindowHeight));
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
		((Window)this).Size = animatedSize * UiHelpers.Scale * UiHelpers.WindowSizeCompensation;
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
			float savedX = (value ? Config.MinimisedX : Config.FullWindowX);
			float savedY = (value ? Config.MinimisedY : Config.FullWindowY);
			targetPos = ((savedX > -99999f && savedY > -99999f) ? new Vector2(savedX, savedY) : animatedPos);
			animatingPosition = true;
			plugin.SaveConfig();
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
		if (Vector2.Distance(animatedPos, targetPos) < 1f && animatedSize == (minimised ? new Vector2(54f, 54f) : new Vector2(Config.WindowWidth, Config.WindowHeight)))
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
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		RememberPosition();
		if (!FullyExpanded)
		{
			DrawMinimised();
			return;
		}
		DrawWindowBorder();
		DrawChrome();
		ViewMode? viewMode = pendingView;
		if (!viewMode.HasValue)
		{
			_ = currentView;
		}
		else
		{
			viewMode.GetValueOrDefault();
		}
		ImGuiIOPtr iO = ImGui.GetIO();
		float dt = ((ImGuiIOPtr)(ref iO)).DeltaTime;
		float current = contentAlpha;
		viewMode = pendingView;
		contentAlpha = UiHelpers.Lerp(current, (!viewMode.HasValue) ? 1f : 0f, 14f, dt);
		viewMode = pendingView;
		if (viewMode.HasValue && contentAlpha < 0.05f)
		{
			currentView = pendingView.Value;
			pendingView = null;
		}
		ImGui.PushStyleVar((ImGuiStyleVar)0, Math.Clamp(contentAlpha, 0.02f, 1f));
		if (drawFailure != null)
		{
			DrawFailureView();
		}
		else
		{
			DrawGuarded();
		}
		ImGui.PopStyleVar();
	}

	private void DrawGuarded()
	{
		try
		{
			if (currentView == ViewMode.Settings)
			{
				DrawSettingsView();
			}
			else
			{
				DrawMainView();
			}
		}
		catch (Exception ex)
		{
			drawFailure = ex.Message;
			Plugin.Log.Error(ex, $"EchoSim: the {currentView} view threw while drawing and has been suspended.", Array.Empty<object>());
		}
	}

	private void DrawFailureView()
	{
		ImGui.Spacing();
		TextWrappedColored(Theme.Warning, "This panel hit an error and has been stopped.");
		ImGui.Spacing();
		TextWrappedColored(Theme.TextDim, "The rest of the plugin still works. Please send this with the bug button in the title bar - the report includes the details automatically, so there is nothing to copy.");
		ImGui.Spacing();
		TextWrappedColored(Theme.TextDim, drawFailure ?? string.Empty);
		ImGui.Spacing();
		if (EchoButton.Draw("##retrydraw", "Try again", new Vector2(110f, 26f)))
		{
			drawFailure = null;
		}
		ImGui.SameLine(0f, 8f);
		if (EchoButton.Draw("##clearsetup", "Reset gear setup", new Vector2(150f, 26f)))
		{
			Config.GearSelection.Clear();
			Config.MateriaSelection.Clear();
			Config.InferredRelicStats.Clear();
			Config.BaselineRelicStats.Clear();
			Config.ModelError.Clear();
			Config.ModelCorrection.Clear();
			Config.Relic = new RelicAllocation();
			plugin.SaveConfig();
			drawFailure = null;
		}
	}

	private void SwitchTo(ViewMode view)
	{
		if (currentView != view)
		{
			pendingView = view;
		}
	}

	private static void DrawWindowBorder()
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		Vector2 min = ImGui.GetWindowPos() + new Vector2(1.5f, 1.5f);
		Vector2 max = ImGui.GetWindowPos() + ImGui.GetWindowSize() - new Vector2(1.5f, 1.5f);
		((ImDrawListPtr)(ref drawList)).PushClipRectFullScreen();
		((ImDrawListPtr)(ref drawList)).AddRect(min, max, ImGui.GetColorU32(new Vector4(Theme.Accent.X, Theme.Accent.Y, Theme.Accent.Z, 0.75f)), 8f, (ImDrawFlags)0, 2f);
		((ImDrawListPtr)(ref drawList)).PopClipRect();
	}

	private void DrawChrome()
	{
		//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cf: Unknown result type (might be due to invalid IL or missing references)
		//IL_0164: Unknown result type (might be due to invalid IL or missing references)
		float buttonSize = UiHelpers.S(24f);
		float buttonGap = UiHelpers.S(6f);
		float rowTop = ImGui.GetCursorPosY();
		float startX = ImGui.GetCursorPosX();
		float width = ImGui.GetContentRegionAvail().X;
		float titleHeight;
		using (plugin.Fonts.Header.PushSafe())
		{
			titleHeight = DrawWordmark("ECHOSIM", startX, rowTop, width, buttonSize * 2f + UiHelpers.S(12f));
		}
		bool inSettings = currentView == ViewMode.Settings;
		ImGui.SetCursorPosY(rowTop);
		ImGui.SetCursorPosX(startX + width - buttonSize * 5f - buttonGap * 4f);
		FontAwesomeIcon lockIcon = (FontAwesomeIcon)(Config.WindowLocked ? 61475 : 62401);
		if (EchoButton.BareIcon("##lock", plugin.Fonts.Icon, lockIcon, buttonSize, Config.WindowLocked ? "Unlock window position" : "Lock window position", Config.WindowLocked))
		{
			Config.WindowLocked = !Config.WindowLocked;
			plugin.SaveConfig();
		}
		ImGui.SameLine(0f, buttonGap);
		ImGui.SetCursorPosY(rowTop);
		if (EchoButton.BareIcon("##reportbug", plugin.Fonts.Icon, (FontAwesomeIcon)61832, buttonSize, "Report a bug"))
		{
			BugReporter.Reset();
			ImGui.OpenPopup(ImU8String.op_Implicit("##bugreport"), (ImGuiPopupFlags)0);
		}
		DrawBugReportPopup();
		ImGui.SameLine(0f, buttonGap);
		ImGui.SetCursorPosY(rowTop);
		if (EchoButton.BareIcon("##settings", plugin.Fonts.Icon, (FontAwesomeIcon)61459, buttonSize, inSettings ? "Back" : "Settings", inSettings))
		{
			SwitchTo((!inSettings) ? ViewMode.Settings : ViewMode.Main);
		}
		if (HasUnseenChangelog)
		{
			DrawUnseenBadge();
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

	private void DrawMinimised()
	{
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0154: Unknown result type (might be due to invalid IL or missing references)
		//IL_0177: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f3: Unknown result type (might be due to invalid IL or missing references)
		Vector2 windowPos = ImGui.GetWindowPos();
		Vector2 size = ImGui.GetWindowSize();
		Vector2 min = windowPos + new Vector2(1.5f, 1.5f);
		Vector2 max = windowPos + size - new Vector2(1.5f, 1.5f);
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		((ImDrawListPtr)(ref drawList)).PushClipRectFullScreen();
		bool hovered = ImGui.IsWindowHovered() && minimised;
		Vector4 body = Theme.Tinted(hovered ? 0.22f : 0.1f);
		((ImDrawListPtr)(ref drawList)).AddRectFilled(min, max, ImGui.GetColorU32(body), 8f);
		float span = MathF.Max(1f, Config.WindowWidth - 54f);
		float collapsed = Math.Clamp(1f - (size.X - 54f) / span, 0f, 1f);
		using (plugin.Fonts.Icon.PushSafe())
		{
			string glyph = FontAwesomeExtensions.ToIconString((FontAwesomeIcon)61953);
			ImFontPtr font = ImGui.GetFont();
			Vector2 measured = ImGui.CalcTextSize(ImU8String.op_Implicit(glyph), false, -1f) * (26f / ImGui.GetFontSize());
			Vector2 centre = (min + max) / 2f;
			Vector4 colour = new Vector4(Theme.Accent.X, Theme.Accent.Y, Theme.Accent.Z, collapsed);
			((ImDrawListPtr)(ref drawList)).AddText(font, 26f, centre - measured / 2f, ImGui.GetColorU32(colour), ImU8String.op_Implicit(glyph), 0f);
		}
		((ImDrawListPtr)(ref drawList)).AddRect(min, max, ImGui.GetColorU32(new Vector4(Theme.Accent.X, Theme.Accent.Y, Theme.Accent.Z, (hovered ? 1f : 0.85f) * collapsed)), 8f, (ImDrawFlags)0, 2f);
		((ImDrawListPtr)(ref drawList)).PopClipRect();
		if (hovered)
		{
			ImGui.SetTooltip(ImU8String.op_Implicit("EchoSim - click to expand, drag to move"));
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

	private static float DrawWordmark(string text, float startX, float rowTop, float availableWidth, float reservedRight)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_012b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0151: Unknown result type (might be due to invalid IL or missing references)
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		float fontSize = ImGui.GetFontSize();
		Span<float> widths = stackalloc float[text.Length];
		float totalWidth = 0f;
		for (int i = 0; i < text.Length; i++)
		{
			widths[i] = ImGui.CalcTextSize(ImU8String.op_Implicit(text[i].ToString()), false, -1f).X;
			totalWidth += widths[i];
		}
		totalWidth += 6f * (float)(text.Length - 1);
		float ideal = MathF.Max(0f, (availableWidth - totalWidth) / 2f);
		float limit = MathF.Max(0f, availableWidth - reservedRight - totalWidth);
		ImGui.SetCursorPos(new Vector2(startX + MathF.Min(ideal, limit), rowTop));
		Vector2 origin = ImGui.GetCursorScreenPos();
		float x = origin.X;
		for (int j = 0; j < text.Length; j++)
		{
			string ch = text[j].ToString();
			((ImDrawListPtr)(ref drawList)).AddText(new Vector2(x, origin.Y + 2f), ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.45f)), ImU8String.op_Implicit(ch));
			((ImDrawListPtr)(ref drawList)).AddText(new Vector2(x, origin.Y), ImGui.GetColorU32(Theme.Accent), ImU8String.op_Implicit(ch));
			x += widths[j] + 6f;
		}
		float underlineY = origin.Y + fontSize + 3f;
		((ImDrawListPtr)(ref drawList)).AddLine(new Vector2(origin.X, underlineY), new Vector2(origin.X + totalWidth, underlineY), ImGui.GetColorU32(new Vector4(Theme.Accent.X, Theme.Accent.Y, Theme.Accent.Z, 0.7f)), 2f);
		return fontSize + 7f;
	}

	private void SwitchJob(uint jobId)
	{
		bool num = Config.ApplySetup(jobId);
		plugin.SaveConfig();
		GearCatalog.SetJob(jobId);
		result = null;
		buckets = Array.Empty<float>();
		statusMessage = string.Empty;
		previousFigures = null;
		currentFigures = null;
		if (!num)
		{
			RebuildStatsFromGear();
		}
	}

	private void DrawJobRow()
	{
		//IL_00f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_011c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0121: Unknown result type (might be due to invalid IL or missing references)
		//IL_0195: Unknown result type (might be due to invalid IL or missing references)
		//IL_0230: Unknown result type (might be due to invalid IL or missing references)
		GearCatalog.SetJob(Config.SelectedJobId);
		float gap = UiHelpers.S(3f);
		IReadOnlyList<JobInfo> jobs = JobList.All();
		if (jobs.Count == 0)
		{
			return;
		}
		ImGui.PushStyleVar((ImGuiStyleVar)13, new Vector2(gap, gap));
		float rowWidth = ImGui.GetContentRegionAvail().X;
		float x = UiHelpers.S(40f);
		float minIcon = UiHelpers.S(24f);
		int perRow = jobs.Count;
		float iconSize = MathF.Min(x, (rowWidth - gap * (float)(perRow - 1)) / (float)perRow);
		if (iconSize < minIcon)
		{
			perRow = Math.Max(1, (int)((rowWidth + gap) / (minIcon + gap)));
			iconSize = (rowWidth - gap * (float)(perRow - 1)) / (float)perRow;
		}
		ImU8String val = default(ImU8String);
		for (int i = 0; i < jobs.Count; i++)
		{
			JobInfo job = jobs[i];
			bool selected = job.Id == Config.SelectedJobId;
			if (i > 0 && i % perRow != 0)
			{
				ImGui.SameLine();
			}
			((ImU8String)(ref val))._002Ector(5, 1);
			((ImU8String)(ref val)).AppendLiteral("##job");
			((ImU8String)(ref val)).AppendFormatted<uint>(job.Id);
			bool num = ImGui.InvisibleButton(val, new Vector2(iconSize, iconSize), (ImGuiButtonFlags)0);
			bool hovered = ImGui.IsItemHovered();
			Vector2 min = ImGui.GetItemRectMin();
			Vector2 max = ImGui.GetItemRectMax();
			ImDrawListPtr drawList = ImGui.GetWindowDrawList();
			if (selected || hovered)
			{
				((ImDrawListPtr)(ref drawList)).AddRectFilled(min, max, ImGui.GetColorU32(Theme.Tinted(selected ? 0.3f : 0.15f)), 5f);
			}
			IDalamudTextureWrap icon = GameData.Icon(job.IconId);
			if (icon != null)
			{
				Vector4 tint = (job.Implemented ? Vector4.One : new Vector4(1f, 1f, 1f, 0.32f));
				((ImDrawListPtr)(ref drawList)).AddImage(icon.Handle, min + new Vector2(1f, 1f), max - new Vector2(1f, 1f), Vector2.Zero, Vector2.One, ImGui.GetColorU32(tint));
			}
			if (selected)
			{
				((ImDrawListPtr)(ref drawList)).AddRect(min, max, ImGui.GetColorU32(Theme.Accent), 5f, (ImDrawFlags)0, 1.6f);
			}
			if (hovered)
			{
				ImGui.SetTooltip(ImU8String.op_Implicit(job.Implemented ? (job.Name ?? "") : (job.Name + "\nNot simulated yet.")));
			}
			if (num && job.Id != Config.SelectedJobId)
			{
				SwitchJob(job.Id);
			}
		}
		ImGui.PopStyleVar();
	}

	private float BeginSettingsPanel(string title, float width)
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		settingsPanelPos = ImGui.GetCursorScreenPos();
		settingsPanelWidth = width;
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		((ImDrawListPtr)(ref drawList)).ChannelsSplit(2);
		((ImDrawListPtr)(ref drawList)).ChannelsSetCurrent(1);
		ImGui.SetCursorScreenPos(settingsPanelPos + new Vector2(14f, 14f));
		ImGui.BeginGroup();
		Theme.SectionHeader(title, 1.6f, width - 28f);
		ImGui.Spacing();
		ImGui.PushTextWrapPos(settingsPanelPos.X - ImGui.GetWindowPos().X + width - 14f);
		return width - 28f;
	}

	private void EndSettingsPanel()
	{
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		ImGui.PopTextWrapPos();
		ImGui.EndGroup();
		float height = ImGui.GetCursorScreenPos().Y - settingsPanelPos.Y + 14f;
		Vector2 size = new Vector2(settingsPanelWidth, height);
		Vector4 accent = Theme.Accent;
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		((ImDrawListPtr)(ref drawList)).ChannelsSetCurrent(0);
		((ImDrawListPtr)(ref drawList)).AddRectFilled(settingsPanelPos, settingsPanelPos + size, ImGui.GetColorU32(new Vector4(accent.X, accent.Y, accent.Z, 0.06f)), 10f);
		((ImDrawListPtr)(ref drawList)).AddRect(settingsPanelPos, settingsPanelPos + size, ImGui.GetColorU32(new Vector4(accent.X, accent.Y, accent.Z, 0.25f)), 10f, (ImDrawFlags)0, 1f);
		((ImDrawListPtr)(ref drawList)).ChannelsMerge();
		ImGui.SetCursorScreenPos(new Vector2(settingsPanelPos.X, settingsPanelPos.Y + height));
	}

	private void DrawSettingsView()
	{
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		SectionHeader("SETTINGS");
		int tab = settingsTabs.Draw("##settings_tabs", SettingsTabLabels, null, 2f, HasUnseenChangelog ? string.Empty : null);
		ImGui.Spacing();
		ImGuiStylePtr style = ImGui.GetStyle();
		ImGui.PushStyleVar((ImGuiStyleVar)0, ((ImGuiStylePtr)(ref style)).Alpha * settingsTabs.ContentAlpha);
		switch (tab)
		{
		case 0:
			ImGui.BeginChild(ImU8String.op_Implicit("##generalscroll"), new Vector2(0f, ImGui.GetContentRegionAvail().Y), false, (ImGuiWindowFlags)0);
			DrawGeneralSettings();
			ImGui.EndChild();
			break;
		case 1:
			ImGui.BeginChild(ImU8String.op_Implicit("##livescorescroll"), new Vector2(0f, ImGui.GetContentRegionAvail().Y), false, (ImGuiWindowFlags)0);
			DrawLiveScoreTab();
			ImGui.EndChild();
			break;
		default:
			DrawChangelog();
			break;
		}
		ImGui.PopStyleVar();
	}

	private static void DrawUnseenBadge()
	{
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		Vector2 min = ImGui.GetItemRectMin();
		Vector2 max = ImGui.GetItemRectMax();
		float radius = 4f;
		Vector2 dot = new Vector2(max.X - radius, min.Y + radius);
		ImDrawListPtr windowDrawList = ImGui.GetWindowDrawList();
		((ImDrawListPtr)(ref windowDrawList)).AddCircleFilled(dot, radius, ImGui.GetColorU32(Theme.Accent));
	}

	private void DrawChangelog()
	{
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e8: Unknown result type (might be due to invalid IL or missing references)
		//IL_011c: Unknown result type (might be due to invalid IL or missing references)
		if (Config.LastSeenChangelogVersion != ChangelogData.LatestVersion)
		{
			Config.LastSeenChangelogVersion = ChangelogData.LatestVersion;
			plugin.SaveConfig();
		}
		ImGui.Spacing();
		if (ChangelogData.Entries.Length == 0)
		{
			UiHelpers.CenterCursorX(ImGui.CalcTextSize(ImU8String.op_Implicit("No releases yet."), false, -1f).X);
			ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("No releases yet."));
			return;
		}
		ImGui.BeginChild(ImU8String.op_Implicit("##changelogscroll"), new Vector2(0f, ImGui.GetContentRegionAvail().Y), false, (ImGuiWindowFlags)0);
		for (int i = 0; i < ChangelogData.Entries.Length; i++)
		{
			ChangelogEntry entry = ChangelogData.Entries[i];
			using (plugin.Fonts.Header.PushSafe())
			{
				Vector4 accent = Theme.Accent;
				ImU8String val = new ImU8String(1, 1);
				((ImU8String)(ref val)).AppendLiteral("v");
				((ImU8String)(ref val)).AppendFormatted<string>(entry.Version);
				ImGui.TextColored(ref accent, val);
			}
			ImGui.Spacing();
			string[] highlights = entry.Highlights;
			foreach (string obj in highlights)
			{
				ImGui.Bullet();
				ImGui.SameLine();
				ImGui.TextWrapped(ImU8String.op_Implicit(obj));
			}
			if (i < ChangelogData.Entries.Length - 1)
			{
				ImGui.Spacing();
				ImGui.Separator();
				ImGui.Spacing();
			}
		}
		ImGui.EndChild();
	}

	private void DrawGeneralSettings()
	{
		Vector2 top = ImGui.GetCursorScreenPos();
		float columnWidth = (ImGui.GetContentRegionAvail().X - 12f) / 2f;
		float inner = BeginSettingsPanel("WINDOW", columnWidth);
		DrawWindowSettings(inner);
		EndSettingsPanel();
		NextPanelInColumn(top.X);
		inner = BeginSettingsPanel("HELP", columnWidth);
		DrawHelpSettings(inner);
		EndSettingsPanel();
		float leftBottom = ImGui.GetCursorScreenPos().Y;
		ImGui.SetCursorScreenPos(new Vector2(top.X + columnWidth + 12f, top.Y));
		inner = BeginSettingsPanel("THEME", columnWidth);
		DrawThemeSettings(inner);
		EndSettingsPanel();
		ImGui.SetCursorScreenPos(new Vector2(top.X, MathF.Max(leftBottom, ImGui.GetCursorScreenPos().Y)));
	}

	private static void NextPanelInColumn(float columnX)
	{
		ImGui.SetCursorScreenPos(new Vector2(columnX, ImGui.GetCursorScreenPos().Y + 12f));
	}

	private void DrawLiveScoreTab()
	{
		Vector2 top = ImGui.GetCursorScreenPos();
		float columnWidth = (ImGui.GetContentRegionAvail().X - 12f) / 2f;
		float inner = BeginSettingsPanel("DISPLAY", columnWidth);
		DrawLiveScoreDisplaySettings(inner);
		EndSettingsPanel();
		NextPanelInColumn(top.X);
		inner = BeginSettingsPanel("LEADERBOARDS", columnWidth);
		DrawLeaderboardSettings(inner);
		EndSettingsPanel();
		float leftBottom = ImGui.GetCursorScreenPos().Y;
		float num = top.X + columnWidth + 12f;
		ImGui.SetCursorScreenPos(new Vector2(num, top.Y));
		DrawBetaNotice(BeginSettingsPanel("BETA", columnWidth));
		EndSettingsPanel();
		NextPanelInColumn(num);
		inner = BeginSettingsPanel("WHAT IT MEASURES", columnWidth);
		DrawLiveScoreExplanation(inner);
		EndSettingsPanel();
		ImGui.SetCursorScreenPos(new Vector2(top.X, MathF.Max(leftBottom, ImGui.GetCursorScreenPos().Y)));
	}

	private static void DrawBetaNotice(float width)
	{
		TextWrappedColored(Theme.Warning, "These numbers are still moving, and they will keep moving.");
		ImGui.Spacing();
		TextWrappedColored(Theme.TextDisabled, "Read a score as a reading, not a record. Where the model is wrong the score is wrong with it, and if yours shifts after an update without your play changing, that's why.");
	}

	private void DrawLiveScoreDisplaySettings(float width)
	{
		bool show = Config.ShowLiveScore;
		if (EchoToggle.Draw("##livescore", "Show live score in combat", ref show))
		{
			Config.ShowLiveScore = show;
			plugin.SaveConfig();
		}
		ImGui.Spacing();
		if (!plugin.Combat.Available)
		{
			TextWrappedColored(Theme.Warning, "Unavailable - EchoSim couldn't attach to the game's action handling, so it can't see what you press. Nothing else is affected.");
			return;
		}
		TextWrappedColored(Theme.TextDisabled, "A small panel that floats over the game showing your score and nothing else. It appears when you start fighting, goes away when you stop, and pulses harder the better you're doing.");
		ImGui.Spacing();
		ImGui.Spacing();
		bool alwaysOn = Config.LiveScoreAlwaysOn;
		if (EchoToggle.Draw("##livealwayson", "Keep it up between fights", ref alwaysOn))
		{
			Config.LiveScoreAlwaysOn = alwaysOn;
			plugin.SaveConfig();
		}
		ImGui.Spacing();
		TextWrappedColored(Theme.TextDisabled, "Leaves the panel up after the fight, still showing how that pull went.");
		ImGui.Spacing();
		ImGui.Spacing();
		bool placing = plugin.Live.Preview;
		if (EchoToggle.Draw("##liveplace", "Move it", ref placing))
		{
			plugin.Live.Preview = placing;
		}
		ImGui.Spacing();
		TextWrappedColored(Theme.TextDisabled, placing ? "Drag the panel where you want it, then switch this off. The score shown is a sample." : "Shows the panel so you can drag it into place. Otherwise it ignores the mouse entirely, so it can never swallow a click during a fight.");
	}

	private void DrawHealerCeilingNote()
	{
		if (ExplainingAHealer)
		{
			ImGui.Spacing();
			TextWrappedColored(Theme.Warning, "Healers can't reach 100, and shouldn't aim to.");
			ImGui.Spacing();
			TextWrappedColored(Theme.TextDisabled, "The ceiling never heals - every GCD and every resource goes to damage, which no real healer can match. The gap is the healing your group needed, not a mistake. Rank yourself against other healers.");
		}
	}

	private void DrawLiveScoreExplanation(float width)
	{
		TextWrappedColored(Theme.TextDisabled, "How close your play is to this job's modelled ceiling, from 0 to 100. It watches only your own actions.\n\nMeasured against a best-in-slot reference set rather than your own gear, so the number holds still when you upgrade - it says how far off the best this job can do you are.\n\nScored on potency, not damage, so bad crits don't read as bad play. Gear reaches the score in one place only: speed. Below the reference set's GCD you'll land short however cleanly you play.\n\nNot an FFLogs parse - that's rDPS ranked against everyone else, and it needs your party's damage. EchoSim reads only your own hotbar. Time when nothing is targetable is excluded, so a phase transition doesn't read as standing still.");
		DrawHealerCeilingNote();
	}

	private void DrawLeaderboardSettings(float width)
	{
		bool share = Config.ShareToLeaderboards;
		if (EchoToggle.Draw("##sharelb", "Post my kills to the leaderboards", ref share))
		{
			Config.ShareToLeaderboards = share;
			plugin.SaveConfig();
		}
		ImGui.Spacing();
		TextWrappedColored(Theme.TextDisabled, "Off by default, and nothing is sent while it is off.\n\nSwitched on, clearing a ranked fight sends your character name, world, job and the actions you pressed. Wipes send nothing - the game's own duty completion is what triggers it.\n\nThe score itself isn't sent. The server works it out from your actions with the same simulator this plugin runs, so nobody can post a number they didn't earn. Only your best on each fight is kept, ranked against others on your job.");
		ImGui.Spacing();
		TextWrappedColored(Theme.TextDisabled, "Your live score and your board score can differ slightly - one is read from what you pressed, the other recomputed from your FFLogs report. The board's is the one that counts.");
		if (!plugin.Combat.Available)
		{
			ImGui.Spacing();
			TextWrappedColored(Theme.Warning, "Unavailable - EchoSim can't see what you press, so there'd be nothing to post.");
		}
	}

	private void DrawWindowSettings(float width)
	{
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f6: Unknown result type (might be due to invalid IL or missing references)
		float windowWidth = Config.WindowWidth;
		ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("Width"));
		if (EchoSlider.Draw("##winwidth", ref windowWidth, 620f, 1600f, width, "{0:F0} px", 760f))
		{
			Config.WindowWidth = windowWidth;
			plugin.SaveConfig();
		}
		ResetOnRightClick(delegate
		{
			Config.WindowWidth = 760f;
			plugin.SaveConfig();
		});
		ImGui.Spacing();
		float height = Config.WindowHeight;
		ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("Height"));
		if (EchoSlider.Draw("##winheight", ref height, 480f, 1400f, width, "{0:F0} px", 680f))
		{
			Config.WindowHeight = height;
			plugin.SaveConfig();
		}
		ResetOnRightClick(delegate
		{
			Config.WindowHeight = 680f;
			plugin.SaveConfig();
		});
		ImGui.Spacing();
		ImGui.TextColored(ref Theme.TextDisabled, ImU8String.op_Implicit("The window can't be dragged to resize - use these sliders. Right-click either one to reset it."));
	}

	private void DrawThemeSettings(float width)
	{
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0122: Unknown result type (might be due to invalid IL or missing references)
		//IL_015f: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ad: Unknown result type (might be due to invalid IL or missing references)
		ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("Every colour in the plugin derives from this one."));
		ImGui.Spacing();
		float buttonWidth = (width - 12f) / 3f;
		for (int i = 0; i < Theme.Presets.Length; i++)
		{
			(string Name, Vector4 Colour) tuple = Theme.Presets[i];
			string name = tuple.Name;
			Vector4 colour = tuple.Colour;
			bool selected = Math.Abs(colour.X - Config.AccentR) < 0.01f && Math.Abs(colour.Y - Config.AccentG) < 0.01f && Math.Abs(colour.Z - Config.AccentB) < 0.01f;
			if (i % 3 != 0)
			{
				ImGui.SameLine(0f, 6f);
			}
			string id = "##preset" + name;
			Vector2 size = new Vector2(buttonWidth, 26f);
			Vector4? accentOverride = colour;
			bool selected2 = selected;
			if (EchoButton.Draw(id, name, size, accentOverride, null, null, selected2))
			{
				ApplyAccent(colour);
			}
		}
		ImGui.Spacing();
		ImGui.Spacing();
		ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("Custom"));
		Vector3 accent = new Vector3(Config.AccentR, Config.AccentG, Config.AccentB);
		ImGui.SetNextItemWidth(width);
		if (ImGui.ColorEdit3(ImU8String.op_Implicit("##customaccent"), ref accent, (ImGuiColorEditFlags)160))
		{
			ApplyAccent(new Vector4(accent.X, accent.Y, accent.Z, 1f));
		}
		ImGui.SameLine(0f, 8f);
		ImGui.TextColored(ref Theme.TextDisabled, ImU8String.op_Implicit("Click the swatch to pick"));
	}

	private void ApplyAccent(Vector4 colour)
	{
		Config.AccentR = colour.X;
		Config.AccentG = colour.Y;
		Config.AccentB = colour.Z;
		plugin.SaveConfig();
		Theme.ApplyAccent(colour);
	}

	private void DrawHelpSettings(float width)
	{
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_006d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("Found a bug, or want to ask something?"));
		ImGui.Spacing();
		if (EchoButton.Draw("##discord", "https://discord.gg/nJauXrNWx3", new Vector2(width, 28f), null, null, null, selected: false, enabled: true, "Click to copy the invite to your clipboard."))
		{
			ImGui.SetClipboardText(ImU8String.op_Implicit("https://discord.gg/nJauXrNWx3"));
		}
		ImGui.Spacing();
		ImGui.TextColored(ref Theme.TextDisabled, ImU8String.op_Implicit("The bug report form is on the title bar. It sends your plugin version, job, gear stats and simulation settings with the report, and an optional name if you want a reply."));
		DrawRelaySwitch(width);
	}

	private void DrawRelaySwitch(float width)
	{
	}

	private void DrawBugReportPopup()
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0097: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_014f: Unknown result type (might be due to invalid IL or missing references)
		//IL_018c: Unknown result type (might be due to invalid IL or missing references)
		if (ImGui.BeginPopup(ImU8String.op_Implicit("##bugreport"), (ImGuiWindowFlags)0))
		{
			Vector4 accent = Theme.Accent;
			ImGui.TextColored(ref accent, ImU8String.op_Implicit("Report a bug"));
			ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("Sent to the EchoSim Discord with your plugin version, job, gear and settings."));
			ImGui.Spacing();
			ImGui.InputTextMultiline(ImU8String.op_Implicit("##bugtext"), ref bugReport, 1500, new Vector2(360f, 120f), (ImGuiInputTextFlags)0, (ImGuiInputTextCallbackDelegate)null);
			ImGui.Spacing();
			ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("Name or Discord handle (optional)"));
			ImGui.SetNextItemWidth(360f);
			ImGui.InputTextWithHint(ImU8String.op_Implicit("##bugname"), ImU8String.op_Implicit("so we can reply - leave blank to stay anonymous"), ref bugReportName, 64, (ImGuiInputTextFlags)0, (ImGuiInputTextCallbackDelegate)null);
			ImGui.Spacing();
			bool sending = BugReporter.State == BugReporter.SendState.Sending;
			string label = (sending ? "Sending..." : "Send");
			Vector2 size = new Vector2(100f, 26f);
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
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		//IL_03ce: Unknown result type (might be due to invalid IL or missing references)
		PlayerStats stats = BuildStats();
		string selected = JobList.ById(Config.SelectedJobId)?.Name ?? "unknown";
		IPlayerCharacter localPlayer = Plugin.ObjectTable.LocalPlayer;
		uint currentId = ((localPlayer != null) ? ((ICharacter)localPlayer).ClassJob.RowId : 0u);
		string current = ((currentId == 0) ? "not logged in" : (JobList.ById(currentId)?.Name ?? $"job {currentId}"));
		FoodDef food = GameData.FoodById(Config.FoodItemId);
		string screen = ((lastTab >= 0 && lastTab < MainTabLabels.Length) ? MainTabLabels[lastTab] : "unknown");
		return new BugReport
		{
			Description = bugReport.Trim(),
			Name = bugReportName.Trim(),
			PluginVersion = plugin.Version,
			DevBuild = false,
			SelectedJob = selected,
			CurrentJob = current,
			Stats = $"WD {stats.WeaponDamage}  delay {stats.WeaponDelay:F2}  main {stats.MainStat}  crit {stats.Crit}  det {stats.Determination}  dh {stats.DirectHit}  sks/sps {stats.SkillSpeed}  ten {stats.Tenacity}  (GCD {stats.Gcd:F2}s)",
			Consumables = $"food {((food == null) ? "none" : food.Name)}  potion {Config.Potion.Name}  party bonus {(Config.PartyBonus ? "on" : "off")}  party buffs {(Config.UsePartyBuffs ? "on" : "off")}  targets {Config.Targets}  duration {Config.FightDuration:F0}s",
			Screen = screen,
			GameVersion = $"{GameVersionString()} ({Plugin.ClientState.ClientLanguage})",
			DalamudVersion = DalamudVersionString()
		};
	}

	private static string GameVersionString()
	{
		try
		{
			Repository repo;
			return Plugin.DataManager.GameData.Repositories.TryGetValue("ffxiv", out repo) ? repo.Version : "unknown";
		}
		catch
		{
			return "unknown";
		}
	}

	private static string DalamudVersionString()
	{
		try
		{
			return typeof(IDalamudPluginInterface).Assembly.GetName().Version?.ToString() ?? "unknown";
		}
		catch
		{
			return "unknown";
		}
	}

	private static void ResetOnRightClick(Action reset)
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		if (ImGui.IsItemHovered())
		{
			ImGui.SetTooltip(ImU8String.op_Implicit("Right-click to reset to default."));
			if (ImGui.IsMouseClicked((ImGuiMouseButton)1))
			{
				reset();
			}
		}
	}

	private void DrawMainView()
	{
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		DrawJobRow();
		ImGui.Spacing();
		if (!JobImplemented)
		{
			DrawUnimplementedJob();
			return;
		}
		DrawSummaryCards();
		ImGui.Spacing();
		int tab = mainTabs.Draw("##echosim_tabs", MainTabLabels, null, -1f, null, fill: true);
		ImGui.Spacing();
		ImGuiStylePtr style = ImGui.GetStyle();
		ImGui.PushStyleVar((ImGuiStyleVar)0, ((ImGuiStylePtr)(ref style)).Alpha * mainTabs.ContentAlpha);
		lastTab = tab;
		switch (tab)
		{
		case 0:
			DrawSetupTab();
			break;
		case 1:
			DrawBreakdownTab();
			break;
		case 2:
			DrawTimelineTab();
			break;
		case 3:
			DrawBurstTab();
			break;
		case 4:
			DrawOpenerTab();
			break;
		case 5:
			DrawCompareTab();
			break;
		case 6:
			DrawAnalysisTab();
			break;
		case 7:
			DrawLeaderboardsTab();
			break;
		case 8:
			DrawProfileTab();
			break;
		}
		ImGui.PopStyleVar();
	}

	private void DrawUnimplementedJob()
	{
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_011a: Unknown result type (might be due to invalid IL or missing references)
		//IL_013a: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a3: Unknown result type (might be due to invalid IL or missing references)
		JobInfo? job = JobList.ById(Config.SelectedJobId);
		ImGui.Spacing();
		ImGui.Spacing();
		string line = ((!job.HasValue) ? "This job" : job.Value.Name) + " isn't simulated yet.";
		UiHelpers.CenterCursorX(ImGui.CalcTextSize(ImU8String.op_Implicit(line), false, -1f).X);
		ImGui.TextColored(ref Theme.Text, ImU8String.op_Implicit(line));
		List<string> ready = (from id in JobRegistry.Implemented
			select JobList.ById(id)?.Name into name
			where name != null
			select name).Order().ToList();
		string detail = ready.Count switch
		{
			0 => "No jobs are implemented yet.", 
			1 => ready[0] + " is the only job implemented so far. Pick it to run a simulation.", 
			_ => "Implemented so far: " + string.Join(", ", ready) + ". Pick one to run a simulation.", 
		};
		UiHelpers.CenterCursorX(ImGui.CalcTextSize(ImU8String.op_Implicit(detail), false, -1f).X);
		ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit(detail));
		ImGui.Spacing();
		string label = "Switch to " + (JobList.ById(JobRegistry.Default.ClassJobId)?.Name ?? JobRegistry.Default.Name);
		UiHelpers.CenterCursorX(140f);
		if (EchoButton.Draw("##switchjob", label, new Vector2(ImGui.CalcTextSize(ImU8String.op_Implicit(label), false, -1f).X + 36f, 28f)))
		{
			SwitchJob(JobRegistry.Default.ClassJobId);
		}
	}

	private StatDelta? Delta(Func<CardFigures, double> select, Func<double, string> format, double threshold, bool higherIsBetter = true)
	{
		CardFigures? cardFigures = previousFigures;
		if (cardFigures.HasValue)
		{
			CardFigures before = cardFigures.GetValueOrDefault();
			cardFigures = currentFigures;
			if (cardFigures.HasValue)
			{
				CardFigures after = cardFigures.GetValueOrDefault();
				double change = select(after) - select(before);
				if (!(Math.Abs(change) < threshold))
				{
					return new StatDelta(change, format(change), higherIsBetter);
				}
				return null;
			}
		}
		return null;
	}

	private void DrawSummaryCards()
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_032b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0549: Unknown result type (might be due to invalid IL or missing references)
		float avail = ImGui.GetContentRegionAvail().X;
		ImGuiStylePtr style = ImGui.GetStyle();
		float spacing = ((ImGuiStylePtr)(ref style)).ItemSpacing.X;
		Vector2 size = new Vector2((avail - spacing * 3f) / 4f, UiHelpers.S(76f));
		float now = (float)ImGui.GetTime();
		if (animatedGeneration != resultGeneration)
		{
			animatedGeneration = resultGeneration;
			countUpStartedAt = now;
		}
		float progress = ((result == null) ? 1f : UiHelpers.EaseOutCubic((now - countUpStartedAt) / 0.75f));
		Vector4 dpsAccent = ((progress < 1f) ? Vector4.Lerp(Theme.Accent, Vector4.One, 0.35f * (1f - progress)) : Theme.Accent);
		float deltaAlpha = Math.Clamp((progress - 0.55f) / 0.45f, 0f, 1f);
		DrawStatCard("##card_dps", size, "DPS", (result == null) ? "-" : $"{result.Dps * (double)progress:N0}", dpsAccent, tinted: true, dpsAccent, Delta((CardFigures f) => f.Dps, (double v) => $"{v:+#,##0;-#,##0}", 1.0), deltaAlpha);
		ImGui.SameLine();
		DrawStatCard("##card_total", size, "TOTAL DAMAGE", (result == null) ? "-" : $"{result.TotalDamage * (double)progress:N0}", Theme.Text);
		ImGui.SameLine();
		bool clipsByDesign = JobRegistry.ForOrDefault(Config.SelectedJobId).CreateSim().JobName == "Ninja";
		DrawStatCard("##card_gcds", size, "GCDS / UPTIME", (result == null) ? "-" : $"{(float)result.GcdCount * progress:F0} / {result.GcdUptime * (double)progress:P1}", Theme.Text);
		if (ImGui.IsItemHovered() && result != null)
		{
			ImGui.SetTooltip(ImU8String.op_Implicit("Weaponskills landed, and the share of the fight the global cooldown spent rolling.\n\n" + (clipsByDesign ? "Ninja runs below the others here and is meant to. Its ninjutsu need mudra presses\ninside the weave window beforehand, and when they don't fit the ninjutsu lands\nlate - so the job loses GCD time no other melee does. The top reference parse\nmanages only 91.7% despite 100% active time, and this simulation sits within a\npoint of that. A Ninja at 100% would mean the mudra cost was not being modelled.\n\n" : "100% means the rotation never waited: every weaponskill went out the moment its\nrecast came up. That is the ceiling, and a real player will always sit below it.\n\n") + $"{result.GcdCount} GCDs over {result.Duration:F0}s."));
		}
		ImGui.SameLine();
		double delayFraction = ((result == null || result.Duration <= 0.0) ? 0.0 : (result.TotalGcdDelay / result.Duration));
		double expectedDelay = (clipsByDesign ? 0.1 : 0.02);
		Vector4 delayColor = ((delayFraction > expectedDelay) ? Theme.Warning : Theme.Text);
		DrawStatCard("##card_delay", size, "GCD DELAY", (result == null) ? "-" : $"{result.TotalGcdDelay * (double)progress:F1}s / {delayFraction * (double)progress:P1}", delayColor);
		if (ImGui.IsItemHovered() && result != null)
		{
			string why = (clipsByDesign ? "\nOn Ninja most of this is unavoidable and is modelled on purpose. A ninjutsu's\nmudra presses have to happen inside the weave window before it, they can't overlap\nan ability's animation lock, and when they don't fit the ninjutsu lands late. The\ntop reference parse reaches only 91.7% GCD uptime despite 100% active time, so a\nNinja simulation showing no delay at all would be the suspicious one.\n" : string.Empty);
			ImGui.SetTooltip(ImU8String.op_Implicit("Total time the global cooldown spent waiting when it could have been rolling.\n" + why + "\n" + $"{result.TotalGcdDelay:F1}s here is {delayFraction:P1} of the fight, about " + $"{result.TotalGcdDelay / result.Stats.Gcd:F1} lost GCDs.\n" + $"Around {expectedDelay:P0} is expected on this job; well past that means it is clipping badly."));
		}
	}

	private void DrawStatCard(string id, Vector2 size, string label, string value, Vector4 valueColor, bool tinted = false, Vector4? accentOverride = null, StatDelta? delta = null, float deltaAlpha = 1f)
	{
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		Vector4 accent = accentOverride ?? Theme.Accent;
		Theme.BeginCard(id, size, tinted ? new Vector4?(accent) : ((Vector4?)null), tinted ? new Vector4?(accent) : ((Vector4?)null));
		float innerRight = ImGui.GetCursorScreenPos().X + ImGui.GetContentRegionAvail().X - CardInnerPad;
		ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit(label));
		if (delta.HasValue)
		{
			StatDelta change = delta.GetValueOrDefault();
			if (deltaAlpha > 0.01f)
			{
				DrawDeltaAmount(ImGui.GetItemRectMin(), ImGui.GetItemRectMax(), change, deltaAlpha);
			}
		}
		using (plugin.Fonts.Numeric.PushSafe())
		{
			ImGui.TextColored(ref valueColor, ImU8String.op_Implicit(value));
		}
		if (delta.HasValue)
		{
			StatDelta arrowFor = delta.GetValueOrDefault();
			if (deltaAlpha > 0.01f)
			{
				DrawDeltaArrow(ImGui.GetItemRectMin(), ImGui.GetItemRectMax(), innerRight, arrowFor, deltaAlpha);
			}
		}
		Theme.EndCard();
	}

	private static Vector4 DeltaColour(StatDelta delta, float alpha)
	{
		Vector4 colour = ((delta.Amount > 0.0 == delta.HigherIsBetter) ? Theme.Positive : Theme.Warning);
		colour.W = alpha;
		return colour;
	}

	private static void DrawDeltaAmount(Vector2 labelMin, Vector2 labelMax, StatDelta delta, float alpha)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		ImDrawListPtr windowDrawList = ImGui.GetWindowDrawList();
		((ImDrawListPtr)(ref windowDrawList)).AddText(new Vector2(labelMax.X + 7f, labelMin.Y), ImGui.GetColorU32(DeltaColour(delta, alpha)), ImU8String.op_Implicit(delta.Text));
	}

	private static void DrawDeltaArrow(Vector2 valueMin, Vector2 valueMax, float innerRight, StatDelta delta, float alpha)
	{
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		float left = valueMax.X + 10f;
		if (!(left + 12f > innerRight))
		{
			Vector4 colour = DeltaColour(delta, 1f);
			UiHelpers.DrawTrendArrow(ImGui.GetWindowDrawList(), new Vector2(left + 6f, (valueMin.Y + valueMax.Y) / 2f), 12f, 13f, delta.Amount > 0.0, colour, alpha);
		}
	}

	private void DrawSetupTab()
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0104: Unknown result type (might be due to invalid IL or missing references)
		//IL_0166: Unknown result type (might be due to invalid IL or missing references)
		ImGui.BeginChild(ImU8String.op_Implicit("##setupScroll"), new Vector2(0f, ImGui.GetContentRegionAvail().Y - 46f), false, (ImGuiWindowFlags)0);
		SectionHeader("FIGHT");
		DrawDurationControl();
		DrawTargetControl();
		SectionHeader("PARTY");
		DrawPartySection();
		SectionHeader("CONSUMABLES");
		DrawConsumables();
		SectionHeader("GEAR");
		DrawGearSection();
		ImGui.EndChild();
		ImGui.Separator();
		ImGui.Spacing();
		float runTop = ImGui.GetCursorPosY();
		Vector2 size = new Vector2(190f, 34f);
		FontAwesomeIcon? icon = (FontAwesomeIcon)61515;
		IFontHandle icon2 = plugin.Fonts.Icon;
		if (EchoButton.Draw("##run", "Run Simulation", size, null, icon2, icon))
		{
			RunSimulation();
		}
		if (!string.IsNullOrEmpty(statusMessage))
		{
			ImGui.SameLine();
			float available = ImGui.GetContentRegionAvail().X;
			float textHeight = Math.Max(1f, MathF.Ceiling(ImGui.CalcTextSize(ImU8String.op_Implicit(statusMessage), false, -1f).X / Math.Max(1f, available))) * ImGui.GetTextLineHeight();
			ImGui.SetCursorPosY(runTop + (34f - textHeight) / 2f);
			ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + available);
			ImGui.TextColored(ref statusColor, ImU8String.op_Implicit(statusMessage));
			ImGui.PopTextWrapPos();
		}
	}

	private static void SectionHeader(string title)
	{
		ImGui.Dummy(new Vector2(0f, 6f));
		Theme.SectionHeader(title);
		ImGui.Dummy(new Vector2(0f, 2f));
	}

	private static void FieldLabel(string label)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		ImGui.AlignTextToFramePadding();
		ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit(label));
		ImGui.SameLine(UiHelpers.S(108f));
	}

	private static void FieldNote(string text, Vector4? color = null)
	{
		//IL_000a: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		float num = UiHelpers.S(108f);
		ImGuiStylePtr style = ImGui.GetStyle();
		ImGui.Dummy(new Vector2(num - ((ImGuiStylePtr)(ref style)).ItemSpacing.X, 0f));
		ImGui.SameLine();
		Vector4 vector = color ?? Theme.TextDim;
		ImGui.TextColored(ref vector, ImU8String.op_Implicit(text));
	}

	private void DrawDurationControl()
	{
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_011a: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c8: Unknown result type (might be due to invalid IL or missing references)
		FieldLabel("Length");
		float duration = (float)Config.FightDuration;
		if (EchoSlider.Draw("##duration", ref duration, 60f, 1200f, UiHelpers.S(140f), "{0:F0}s", 600f, DurationTicks))
		{
			Config.FightDuration = Math.Round(duration);
			plugin.SaveConfig();
		}
		ResetOnRightClick(delegate
		{
			Config.FightDuration = 600.0;
			plugin.SaveConfig();
		});
		ImGui.SameLine();
		int seconds = (int)Config.FightDuration;
		ImGui.SetNextItemWidth(74f);
		if (ImGui.InputInt(ImU8String.op_Implicit("##durationsecs"), ref seconds, 0, 0, default(ImU8String), (ImGuiInputTextFlags)0))
		{
			Config.FightDuration = Math.Clamp(seconds, 15, 3600);
			plugin.SaveConfig();
		}
		ImGui.SameLine();
		ImGui.AlignTextToFramePadding();
		ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("s"));
		ImGui.SameLine();
		ImGui.AlignTextToFramePadding();
		Vector4 accent = Theme.Accent;
		ImGui.TextColored(ref accent, ImU8String.op_Implicit(PotionTimings.Format(Config.FightDuration)));
		FieldLabel(string.Empty);
		int[] array = new int[4] { 5, 10, 12, 16 };
		foreach (int minutes in array)
		{
			int presetLength = minutes * 60;
			string label = $"{minutes} min";
			bool selected = Math.Abs(Config.FightDuration - (double)presetLength) < 0.5;
			string id = $"##len{minutes}";
			Vector2 size = new Vector2(ImGui.CalcTextSize(ImU8String.op_Implicit(label), false, -1f).X + 20f, 22f);
			bool selected2 = selected;
			if (EchoButton.Draw(id, label, size, null, null, null, selected2))
			{
				Config.FightDuration = presetLength;
				plugin.SaveConfig();
			}
			ImGui.SameLine(0f, 4f);
		}
		ImGui.NewLine();
	}

	private void DrawTargetControl()
	{
		//IL_011b: Unknown result type (might be due to invalid IL or missing references)
		FieldLabel("Targets");
		float targets = Math.Clamp(Config.Targets, 1f, 5f);
		if (EchoSlider.Draw("##targets", ref targets, 1f, 5f, UiHelpers.S(140f), "{0:F0}", 1f, TargetTicks))
		{
			int rounded = (int)Math.Round(targets);
			if (rounded != Config.Targets)
			{
				Config.Targets = rounded;
				plugin.SaveConfig();
			}
		}
		ImGui.SameLine(0f, 10f);
		ImGui.TextUnformatted(ImU8String.op_Implicit(((float)Config.Targets >= 5f) ? $"{5f}+ targets" : ((Config.Targets == 1) ? "Single target" : $"{Config.Targets} targets")));
		ImGui.NewLine();
		if (Config.Targets >= 3)
		{
			FieldLabel(string.Empty);
			bool assume = Config.AssumePositionals;
			if (EchoToggle.Draw("##assumepositionals", "Assume positionals land", ref assume))
			{
				Config.AssumePositionals = assume;
				plugin.SaveConfig();
			}
			FieldNote(assume ? "Flank and rear bonuses are credited - right for stationary targets or dummies." : "Flank and rear bonuses are not credited at three or more enemies.");
		}
	}

	private void DrawPartySection()
	{
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_01de: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_075d: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_030f: Unknown result type (might be due to invalid IL or missing references)
		//IL_04c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_049e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0515: Unknown result type (might be due to invalid IL or missing references)
		//IL_0530: Unknown result type (might be due to invalid IL or missing references)
		//IL_0460: Unknown result type (might be due to invalid IL or missing references)
		//IL_05ef: Unknown result type (might be due to invalid IL or missing references)
		FieldLabel(string.Empty);
		bool partyBonus = Config.PartyBonus;
		if (EchoToggle.Draw("##partybonus", "Full party bonus (+5% main stat)", ref partyBonus))
		{
			Config.PartyBonus = partyBonus;
			plugin.SaveConfig();
		}
		if (ImGui.IsItemHovered())
		{
			ImGui.SetTooltip(ImU8String.op_Implicit("Off simulates a solo target dummy, which is what you'd actually parse against.\nOn matches the conditions published raid DPS figures are quoted under."));
		}
		FieldLabel(string.Empty);
		bool usePartyBuffs = Config.UsePartyBuffs;
		if (EchoToggle.Draw("##partybuffs", "Simulate party raid buffs", ref usePartyBuffs))
		{
			Config.UsePartyBuffs = usePartyBuffs;
			plugin.SaveConfig();
		}
		if (!Config.UsePartyBuffs)
		{
			FieldNote("Off simulates a solo dummy - just your own damage.");
			return;
		}
		FieldLabel("Party");
		JobRole[] layout = JobList.PartyLayoutFor(Config.SelectedJobId);
		IReadOnlyList<JobInfo> allJobs = JobList.All();
		ImU8String val = default(ImU8String);
		ImU8String tooltip = default(ImU8String);
		ImU8String tooltip2 = default(ImU8String);
		ImU8String val2 = default(ImU8String);
		ImU8String val3 = default(ImU8String);
		for (int i = 0; i < Config.PartyJobs.Length && i < layout.Length; i++)
		{
			if (i > 0)
			{
				bool newGroup = layout[i] != layout[i - 1];
				ImGui.SameLine(0f, newGroup ? 14f : 4f);
			}
			JobRole slotRole = layout[i];
			Vector4 roleColour = RoleColour(slotRole);
			uint current = Config.PartyJobs[i];
			JobInfo? job = JobList.ById(current);
			if (job.HasValue && job.GetValueOrDefault().Role != slotRole)
			{
				Config.PartyJobs[i] = 0u;
				job = null;
				current = 0u;
			}
			((ImU8String)(ref val))._002Ector(7, 1);
			((ImU8String)(ref val)).AppendLiteral("##party");
			((ImU8String)(ref val)).AppendFormatted<int>(i);
			bool clicked = ImGui.InvisibleButton(val, new Vector2(UiHelpers.S(32f), UiHelpers.S(32f)), (ImGuiButtonFlags)0);
			bool hovered = ImGui.IsItemHovered();
			Vector2 min = ImGui.GetItemRectMin();
			Vector2 max = ImGui.GetItemRectMax();
			ImDrawListPtr drawList = ImGui.GetWindowDrawList();
			if (job.HasValue)
			{
				((ImDrawListPtr)(ref drawList)).AddRectFilled(min + new Vector2(0f, 2f), max + new Vector2(0f, 2f), ImGui.GetColorU32(new Vector4(0f, 0f, 0f, hovered ? 0.32f : 0.22f)), 5f);
			}
			((ImDrawListPtr)(ref drawList)).AddRectFilled(min, max, ImGui.GetColorU32(new Vector4(roleColour.X, roleColour.Y, roleColour.Z, hovered ? 0.28f : 0.12f)), 5f);
			IDalamudTextureWrap icon = GameData.Icon(job?.IconId ?? 0);
			if (icon != null)
			{
				((ImDrawListPtr)(ref drawList)).AddImage(icon.Handle, min + new Vector2(1f, 1f), max - new Vector2(1f, 1f));
			}
			if (!job.HasValue)
			{
				using (plugin.Fonts.Icon.PushSafe())
				{
					UiHelpers.DrawScaledIcon(drawList, (FontAwesomeIcon)61543, (min + max) / 2f, ImGui.GetColorU32(new Vector4(roleColour.X, roleColour.Y, roleColour.Z, hovered ? 0.9f : 0.4f)));
				}
			}
			((ImDrawListPtr)(ref drawList)).AddRect(min, max, ImGui.GetColorU32(new Vector4(roleColour.X, roleColour.Y, roleColour.Z, (!job.HasValue) ? 0.45f : 1f)), 5f, (ImDrawFlags)0, 1.6f);
			if (hovered)
			{
				if (job.HasValue)
				{
					JobInfo filled = job.GetValueOrDefault();
					RaidBuff[] buffs = PartyBuffs.ByJob.GetValueOrDefault(filled.Id, Array.Empty<RaidBuff>());
					string buffText = ((buffs.Length == 0) ? "Brings no raid buffs." : string.Join("\n", buffs.Select((RaidBuff b) => b.Name)));
					((ImU8String)(ref tooltip))._002Ector(24, 2);
					((ImU8String)(ref tooltip)).AppendFormatted<string>(filled.Name);
					((ImU8String)(ref tooltip)).AppendLiteral("\n");
					((ImU8String)(ref tooltip)).AppendFormatted<string>(buffText);
					((ImU8String)(ref tooltip)).AppendLiteral("\n\nRight-click to clear.");
					ImGui.SetTooltip(tooltip);
				}
				else
				{
					((ImU8String)(ref tooltip2))._002Ector(34, 1);
					((ImU8String)(ref tooltip2)).AppendLiteral("Empty ");
					((ImU8String)(ref tooltip2)).AppendFormatted<string>(RoleName(slotRole));
					((ImU8String)(ref tooltip2)).AppendLiteral(" slot - click to pick a job.");
					ImGui.SetTooltip(tooltip2);
				}
			}
			if (clicked)
			{
				((ImU8String)(ref val2))._002Ector(11, 1);
				((ImU8String)(ref val2)).AppendLiteral("##partypick");
				((ImU8String)(ref val2)).AppendFormatted<int>(i);
				ImGui.OpenPopup(val2, (ImGuiPopupFlags)0);
			}
			if (hovered && ImGui.IsMouseClicked((ImGuiMouseButton)1))
			{
				Config.PartyJobs[i] = 0u;
				plugin.SaveConfig();
			}
			((ImU8String)(ref val3))._002Ector(11, 1);
			((ImU8String)(ref val3)).AppendLiteral("##partypick");
			((ImU8String)(ref val3)).AppendFormatted<int>(i);
			if (!ImGui.BeginPopup(val3, (ImGuiWindowFlags)0))
			{
				continue;
			}
			ImGui.TextColored(ref roleColour, ImU8String.op_Implicit(RoleName(slotRole)));
			ImGui.Separator();
			foreach (JobInfo option in allJobs.Where((JobInfo o) => o.Role == slotRole))
			{
				RaidBuff[] buffs2 = PartyBuffs.ByJob.GetValueOrDefault(option.Id, Array.Empty<RaidBuff>());
				if (ImGui.Selectable(ImU8String.op_Implicit((buffs2.Length == 0) ? (option.Name + "  -  no raid buffs") : (option.Name + "  -  " + string.Join(", ", buffs2.Select((RaidBuff b) => b.Name)))), option.Id == current, (ImGuiSelectableFlags)0, default(Vector2)))
				{
					Config.PartyJobs[i] = option.Id;
					plugin.SaveConfig();
				}
			}
			ImGui.EndPopup();
		}
		ImGui.NewLine();
		FieldLabel(string.Empty);
		bool partner = Config.DancePartner;
		if (EchoToggle.Draw("##dancepartner", "Dance Partner", ref partner, "You're the Dancer's partner: Standard Finish plus Devilment on top of Technical Finish."))
		{
			Config.DancePartner = partner;
			plugin.SaveConfig();
		}
		ImGui.SameLine(0f, 18f);
		bool card = Config.CardTarget;
		if (EchoToggle.Draw("##cardtarget", "Card Target", ref card, "You're the Astrologian's card target: 6% for 15s every 110s. The draw recasts in 55s, but the Balance goes to a melee and the Spear to a ranged, so one player gets every other draw."))
		{
			Config.CardTarget = card;
			plugin.SaveConfig();
		}
		ImGui.SameLine(0f, 18f);
		bool aligned = Config.AlignPartyBuffs;
		if (EchoToggle.Draw("##alignbuffs", "Align buffs to burst", ref aligned))
		{
			Config.AlignPartyBuffs = aligned;
			plugin.SaveConfig();
		}
		if (ImGui.IsItemHovered())
		{
			ImGui.SetTooltip(ImU8String.op_Implicit("On assumes a coordinated group landing every buff on the two-minute windows.\nOff lets each buff drift on its own cooldown - the gap between the two is\nroughly what coordination is worth."));
		}
		int active = Config.PartyJobs.Count((uint j) => j != 0);
		FieldNote((active == 0) ? "No party members set - add jobs above to get their buffs." : $"{active} party member{((active == 1) ? string.Empty : "s")} contributing buffs.");
	}

	private void DrawConsumables()
	{
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_013d: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ae: Unknown result type (might be due to invalid IL or missing references)
		FieldLabel("Potion");
		PotionDef[] grades = PotionDef.All;
		if (EchoCombo.Begin("##potiongrade", grades[Math.Clamp(Config.PotionGradeIndex, 0, grades.Length - 1)].Name, UiHelpers.S(230f)))
		{
			for (int i = 0; i < grades.Length; i++)
			{
				if (EchoCombo.Item(grades[i].Name, i == Config.PotionGradeIndex))
				{
					Config.PotionGradeIndex = i;
					plugin.SaveConfig();
				}
			}
			EchoCombo.End();
		}
		FieldLabel("Timings");
		string text = Config.PotionTimingsText;
		ImGui.SetNextItemWidth(UiHelpers.S(230f));
		if (ImGui.InputText(ImU8String.op_Implicit("##potiontimings"), ref text, 128, (ImGuiInputTextFlags)0, (ImGuiInputTextCallbackDelegate)null))
		{
			Config.PotionTimingsText = text;
			plugin.SaveConfig();
		}
		if (ImGui.IsItemHovered())
		{
			ImGui.SetTooltip(ImU8String.op_Implicit("Minutes into the fight, separated by commas - \"0, 5, 10:30\".\n" + $"Gemdraughts share a {270.0:F0}s recast, so timings closer\n" + "together than that are rejected."));
		}
		FieldLabel(string.Empty);
		foreach (PotionPlan plan in PotionPlan.All.Where((PotionPlan p) => p.Times.Count > 0))
		{
			if (EchoButton.Draw("##plan" + plan.Name, plan.Name, new Vector2(ImGui.CalcTextSize(ImU8String.op_Implicit(plan.Name), false, -1f).X + 20f, 22f)))
			{
				Config.PotionTimingsText = string.Join(", ", plan.Times.Select((double t) => PotionTimings.Format(t)));
				plugin.SaveConfig();
			}
			ImGui.SameLine(0f, 4f);
		}
		ImGui.NewLine();
		if (!PotionTimings.TryParse(Config.PotionTimingsText, Config.FightDuration, out List<double> times, out string potionError))
		{
			FieldNote(potionError, Theme.Warning);
		}
		else
		{
			int usable = times.Count((double t) => t < Config.FightDuration);
			string note = (string.IsNullOrEmpty(potionError) ? string.Empty : ("  -  " + potionError));
			FieldNote($"{usable} {((usable == 1) ? "potion" : "potions")} within the fight{note}", string.IsNullOrEmpty(potionError) ? Theme.TextDim : Theme.Warning);
		}
		FieldLabel("Food");
		IReadOnlyList<FoodDef> foods = GameData.Foods();
		FoodDef current = GameData.FoodById(Config.FoodItemId);
		if (EchoCombo.Begin("##food", current.Name, UiHelpers.S(320f)))
		{
			foreach (FoodDef food in foods)
			{
				if (EchoCombo.Item(food.Name, food.ItemId == Config.FoodItemId, food.IconId))
				{
					Config.FoodItemId = food.ItemId;
					plugin.SaveConfig();
				}
			}
			EchoCombo.End();
		}
		if (current.Params.Count > 0)
		{
			FieldNote(current.Summary(Config.Stats));
		}
	}

	private void DrawGearSection()
	{
		//IL_06b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_06e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_07f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_080d: Unknown result type (might be due to invalid IL or missing references)
		Vector2 size = new Vector2(130f, 30f);
		FontAwesomeIcon? icon = (FontAwesomeIcon)62725;
		IFontHandle icon2 = plugin.Fonts.Icon;
		if (EchoButton.Draw("##mygear", "My Gear", size, null, icon2, icon, selected: false, enabled: true, "Read the stats and gear you currently have equipped."))
		{
			if (GearReader.TryRead(out StatPreset read, out string error))
			{
				Config.Stats = read;
				Config.GearSelection = GearReader.ReadEquippedSelection();
				Config.MateriaSelection = GearReader.ReadEquippedMelds();
				Config.Relic.Clear();
				Config.StatsFromCharacterSheet = true;
				Dictionary<SubStat, int> directRelic = GearReader.ReadRelicSubstats();
				Dictionary<SubStat, int> inferredRelic = GearCatalog.InferRelicSubstats(Config.GearSelection, Config.MateriaSelection, Config.Stats);
				Config.InferredRelicStats = ((directRelic.Count > 0) ? directRelic : inferredRelic).ToDictionary((KeyValuePair<SubStat, int> kv) => kv.Key.ToString(), (KeyValuePair<SubStat, int> kv) => kv.Value);
				LogRelicSources(directRelic, inferredRelic);
				Config.BaselineStats = Config.Stats.Clone();
				Config.BaselineGear = new Dictionary<string, uint>(Config.GearSelection);
				Config.BaselineMateria = Config.MateriaSelection.ToDictionary<KeyValuePair<string, List<int>>, string, List<int>>((KeyValuePair<string, List<int>> kv) => kv.Key, (KeyValuePair<string, List<int>> kv) => new List<int>(kv.Value));
				Config.BaselineRelicStats = new Dictionary<string, int>(Config.InferredRelicStats);
				Dictionary<SubStat, int> relicForModel = SubStats.Parse(Config.InferredRelicStats);
				Config.ModelCorrection = GearCatalog.ModelCorrection(Config.GearSelection, Config.MateriaSelection, Config.Stats, JobRegistry.ForOrDefault(Config.SelectedJobId).CreateSim().MainStatModifier, relicForModel);
				Config.ModelError = GearCatalog.ModelError(Config.GearSelection, Config.MateriaSelection, Config.Stats, JobRegistry.ForOrDefault(Config.SelectedJobId).CreateSim().MainStatModifier, relicForModel).ToDictionary((KeyValuePair<SubStat, int> kv) => kv.Key.ToString(), (KeyValuePair<SubStat, int> kv) => kv.Value);
				Plugin.Log.Information("EchoSim: model correction - " + ((Config.ModelCorrection.Count == 0) ? "none needed" : string.Join(", ", Config.ModelCorrection.Select<KeyValuePair<string, int>, string>((KeyValuePair<string, int> kv) => $"{kv.Key} {kv.Value:+#;-#}"))), Array.Empty<object>());
				GearCatalog.LogCaps(Config.GearSelection, Config.MateriaSelection);
				Plugin.Log.Information((Config.ModelError.Count == 0) ? "EchoSim: gear model reproduces the character sheet exactly." : ("EchoSim: gear model differs from the character sheet - " + string.Join(", ", Config.ModelError.Select<KeyValuePair<string, int>, string>((KeyValuePair<string, int> kv) => $"{kv.Key} {kv.Value:+#;-#}"))), Array.Empty<object>());
				Plugin.Log.Information((Config.InferredRelicStats.Count == 0) ? "EchoSim: no relic substats - either no relic equipped, or everything was already accounted for." : ("EchoSim: relic substats in use - " + string.Join(", ", Config.InferredRelicStats.Select<KeyValuePair<string, int>, string>((KeyValuePair<string, int> kv) => $"{kv.Key} +{kv.Value}"))), Array.Empty<object>());
				plugin.SaveConfig();
				statusMessage = (string.IsNullOrEmpty(error) ? ("Loaded " + read.Name + ".") : error);
				statusColor = (string.IsNullOrEmpty(error) ? Theme.Accent : Theme.Warning);
			}
			else
			{
				statusMessage = error;
				statusColor = Theme.Warning;
			}
		}
		ImGui.SameLine();
		Vector2 size2 = new Vector2(140f, 30f);
		icon = (FontAwesomeIcon)61445;
		icon2 = plugin.Fonts.Icon;
		if (EchoButton.Draw("##bis", "Current BIS", size2, null, icon2, icon, selected: false, enabled: true, "Fill every slot with the best current-tier piece this job can equip,\nchosen by item level and then by stat priority, then meld it for\nmaximum damage.\nIt won't reproduce the off-piece choices a hand-tuned set sometimes\nmakes to hit a speed tier."))
		{
			Config.GearSelection = GearCatalog.BestAvailable(JobRegistry.ForOrDefault(Config.SelectedJobId).TargetGcd.HasValue);
			Config.MateriaSelection.Clear();
			Config.Relic.Clear();
			Config.InferredRelicStats.Clear();
			int filled = Config.GearSelection.Count;
			if (filled == 0)
			{
				RebuildStatsFromGear();
				statusMessage = "No current-tier gear found - is the game data loaded?";
				statusColor = Theme.Warning;
			}
			else
			{
				RebuildStatsFromGear();
				OptimiseMelds(silent: true);
				int melded = Config.MateriaSelection.Sum<KeyValuePair<string, List<int>>>((KeyValuePair<string, List<int>> kv) => kv.Value.Count);
				statusMessage = $"Filled {filled} slots and melded {melded} materia.";
				statusColor = Theme.Accent;
			}
		}
		ImGui.SameLine();
		Vector2 size3 = new Vector2(175f, 30f);
		icon = (FontAwesomeIcon)61648;
		icon2 = plugin.Fonts.Icon;
		if (EchoButton.Draw("##bestmelds", "Find Best Materia", size3, null, icon2, icon, selected: false, enabled: true, "Re-meld the current set for maximum damage.\nAccounts for each item's stat caps and substat tier boundaries.\nReverts itself if it can't beat what you already have."))
		{
			OptimiseMelds();
		}
		ImGui.Spacing();
		RefreshGearFindings();
		DrawGearFindings();
		float statColumnWidth = UiHelpers.S(260f);
		ImGui.BeginGroup();
		ImGui.BeginChild(ImU8String.op_Implicit("##statcol"), new Vector2(statColumnWidth, GearColumnHeight), false, (ImGuiWindowFlags)0);
		StatPreset s = Config.Stats;
		ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit(s.Name));
		ImGui.Spacing();
		bool changed = false;
		changed |= StatInput("Weapon Damage", ref s.WeaponDamage);
		changed |= StatInput(GearCatalog.MainStatName, ref s.MainStat);
		changed |= StatInput("Critical Hit", ref s.Crit);
		changed |= StatInput("Determination", ref s.Determination);
		changed |= StatInput("Direct Hit", ref s.DirectHit);
		changed |= StatInput(GearCatalog.SpeedStatName, ref s.SkillSpeed);
		if (JobRegistry.ForOrDefault(Config.SelectedJobId).CreateSim().Role.UsesTenacity())
		{
			changed |= StatInput("Tenacity", ref s.Tenacity);
		}
		if (JobRegistry.ForOrDefault(Config.SelectedJobId).CreateSim().Role.UsesPiety())
		{
			changed |= StatInput("Piety", ref s.Piety);
		}
		float delay = (float)s.WeaponDelay;
		ImGui.SetNextItemWidth(UiHelpers.S(140f));
		if (ImGui.InputFloat(ImU8String.op_Implicit("Weapon Delay"), ref delay, 0.01f, 0.1f, ImU8String.op_Implicit("%.2f"), (ImGuiInputTextFlags)0))
		{
			s.WeaponDelay = Math.Clamp(delay, 0.5, 5.0);
			changed = true;
		}
		if (changed)
		{
			plugin.SaveConfig();
		}
		ImGui.EndChild();
		ImGui.EndGroup();
		ColumnDivider();
		DrawDerivedStats();
		ColumnDivider();
		DrawGearColumn();
		ImGui.Spacing();
	}

	private void DrawGearFindings()
	{
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		//IL_0111: Unknown result type (might be due to invalid IL or missing references)
		//IL_0116: Unknown result type (might be due to invalid IL or missing references)
		//IL_0183: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0298: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ec: Unknown result type (might be due to invalid IL or missing references)
		List<Finding> notable = gearFindings.Where((Finding f) => f.Severity != Severity.Info).ToList();
		if (notable.Count == 0)
		{
			return;
		}
		int errors = notable.Count((Finding f) => f.Severity == Severity.Error);
		Vector4 accent = ((errors > 0) ? Theme.Warning : Theme.Accent);
		float lineHeight = ImGui.GetTextLineHeightWithSpacing();
		float width = ImGui.GetContentRegionAvail().X;
		float textWidth = Math.Max(80f, width - 28f);
		float lines = 0f;
		foreach (Finding item in notable)
		{
			lines += Math.Max(1f, MathF.Round(ImGui.CalcTextSize(ImU8String.op_Implicit(item.Message), false, textWidth).Y / lineHeight));
		}
		float height = (lines + 1f) * lineHeight + 20f;
		Vector2 origin = ImGui.GetCursorScreenPos();
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		((ImDrawListPtr)(ref drawList)).AddRectFilled(origin, origin + new Vector2(width, height), ImGui.GetColorU32(new Vector4(accent.X, accent.Y, accent.Z, 0.1f)), 6f);
		((ImDrawListPtr)(ref drawList)).AddRectFilled(origin, origin + new Vector2(3f, height), ImGui.GetColorU32(accent), 2f);
		ImGui.BeginChild(ImU8String.op_Implicit("##gearfindings"), new Vector2(width, height), false, (ImGuiWindowFlags)128);
		ImGui.SetCursorPos(new Vector2(14f, 8f));
		ImGui.BeginGroup();
		using (plugin.Fonts.Icon.PushSafe())
		{
			ImGui.TextColored(ref accent, ImU8String.op_Implicit(FontAwesomeExtensions.ToIconString((FontAwesomeIcon)61553)));
		}
		ImGui.SameLine();
		ImGui.TextColored(ref accent, ImU8String.op_Implicit((errors > 0) ? $"{errors} problem{((errors == 1) ? string.Empty : "s")} with this gear set" : $"{notable.Count} thing{((notable.Count == 1) ? string.Empty : "s")} worth fixing"));
		foreach (Finding finding in notable)
		{
			ImGui.SetCursorPosX(14f);
			ImGui.PushTextWrapPos(14f + textWidth);
			Vector4 vector = ((finding.Severity == Severity.Error) ? Theme.Warning : Theme.Text);
			ImGui.TextColored(ref vector, ImU8String.op_Implicit(finding.Message));
			ImGui.PopTextWrapPos();
		}
		ImGui.EndGroup();
		ImGui.EndChild();
		ImGui.Spacing();
	}

	private bool SlotHasFinding(string slotLabel, out bool isError)
	{
		isError = false;
		bool any = false;
		foreach (Finding finding in gearFindings)
		{
			if (finding.Severity != Severity.Info && !(finding.Subject != slotLabel))
			{
				any = true;
				isError |= finding.Severity == Severity.Error;
			}
		}
		return any;
	}

	private void DrawDerivedStats()
	{
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		float width = UiHelpers.S(196f);
		ImGui.BeginChild(ImU8String.op_Implicit("##derivedcol"), new Vector2(width, GearColumnHeight), false, (ImGuiWindowFlags)0);
		PlayerStats stats = BuildStats();
		ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("DERIVED"));
		ImGui.Spacing();
		Row("GCD", $"{stats.Gcd:F2}s");
		Row("Auto Every", $"{stats.AutoAttackInterval:F2}s");
		Row("Crit Rate", $"{stats.CritChance:P1}");
		Row("Crit Damage", $"{stats.CritMulti:F3}x");
		Row("Direct Hit", $"{stats.DirectHitChance:P1}");
		Row("Determination", $"{stats.DetMulti:F3}");
		Row("Main Stat", $"{stats.MainStatMulti:F3}");
		Row("Weapon Damage", $"{stats.WeaponDamageMulti:F2}");
		Row("Potion", (stats.PotionMainStatBonus > 0) ? $"+{stats.PotionMainStatBonus} {GearCatalog.MainStatLabel}" : "none");
		ImGui.EndChild();
		static void Row(string label, string value)
		{
			//IL_0006: Unknown result type (might be due to invalid IL or missing references)
			//IL_0016: Unknown result type (might be due to invalid IL or missing references)
			//IL_0049: Unknown result type (might be due to invalid IL or missing references)
			ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit(label));
			ImGui.SameLine();
			float valueWidth = ImGui.CalcTextSize(ImU8String.op_Implicit(value), false, -1f).X;
			ImGui.SetCursorPosX(ImGui.GetCursorPosX() + ImGui.GetContentRegionAvail().X - valueWidth);
			ImGui.TextColored(ref Theme.Text, ImU8String.op_Implicit(value));
		}
	}

	private static void ColumnDivider()
	{
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		float gap = UiHelpers.S(13f);
		ImGui.SameLine(0f, 0f);
		Vector2 top = ImGui.GetCursorScreenPos();
		ImGui.Dummy(new Vector2(gap * 2f, GearColumnHeight));
		ImDrawListPtr windowDrawList = ImGui.GetWindowDrawList();
		((ImDrawListPtr)(ref windowDrawList)).AddLine(new Vector2(top.X + gap, top.Y + UiHelpers.S(6f)), new Vector2(top.X + gap, top.Y + GearColumnHeight - UiHelpers.S(6f)), ImGui.GetColorU32(new Vector4(Theme.Accent.X, Theme.Accent.Y, Theme.Accent.Z, 0.3f)), 1.5f);
		ImGui.SameLine(0f, 0f);
	}

	private void DrawGearColumn()
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		ImGui.BeginChild(ImU8String.op_Implicit("##gearcol"), new Vector2(0f, GearColumnHeight), false, (ImGuiWindowFlags)0);
		ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("GEAR"));
		ImGui.SameLine();
		ImGui.TextColored(ref Theme.TextDisabled, ImU8String.op_Implicit("- click a slot to change it"));
		ImGui.Spacing();
		Vector2 top = ImGui.GetCursorPos();
		ImGuiStylePtr style = ImGui.GetStyle();
		ImGui.PushStyleVar((ImGuiStyleVar)13, new Vector2(((ImGuiStylePtr)(ref style)).ItemSpacing.X, UiHelpers.S(6f)));
		ImGui.BeginGroup();
		GearSlot[] armourSlots = ArmourSlots;
		foreach (GearSlot slot in armourSlots)
		{
			DrawGearSquare(slot);
		}
		ImGui.EndGroup();
		ImGui.SetCursorPos(new Vector2(top.X + UiHelpers.S(60f), top.Y));
		ImGui.BeginGroup();
		armourSlots = AccessorySlots;
		foreach (GearSlot slot2 in armourSlots)
		{
			DrawGearSquare(slot2);
		}
		ImGui.EndGroup();
		ImGui.PopStyleVar();
		ImGui.EndChild();
	}

	private void DrawGearSquare(GearSlot slot)
	{
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		//IL_011d: Unknown result type (might be due to invalid IL or missing references)
		//IL_022c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0363: Unknown result type (might be due to invalid IL or missing references)
		//IL_03e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_03bd: Unknown result type (might be due to invalid IL or missing references)
		GearPiece piece = GearCatalog.ById(Config.GearSelection.GetValueOrDefault(GearCatalog.Label(slot)));
		ImU8String val = default(ImU8String);
		((ImU8String)(ref val))._002Ector(6, 1);
		((ImU8String)(ref val)).AppendLiteral("##slot");
		((ImU8String)(ref val)).AppendFormatted<GearSlot>(slot);
		bool clicked = ImGui.InvisibleButton(val, new Vector2(UiHelpers.S(42f), UiHelpers.S(42f)), (ImGuiButtonFlags)0);
		bool hovered = ImGui.IsItemHovered();
		Vector2 min = ImGui.GetItemRectMin();
		Vector2 max = ImGui.GetItemRectMax();
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		if ((object)piece != null)
		{
			((ImDrawListPtr)(ref drawList)).AddRectFilled(min + new Vector2(0f, 2f), max + new Vector2(0f, 2f), ImGui.GetColorU32(new Vector4(0f, 0f, 0f, hovered ? 0.3f : 0.2f)), 6f);
		}
		((ImDrawListPtr)(ref drawList)).AddRectFilled(min, max, ImGui.GetColorU32(Theme.Tinted(hovered ? 0.18f : 0.06f)), 6f);
		IDalamudTextureWrap icon = GameData.Icon(piece?.IconId ?? 0);
		if (icon != null)
		{
			((ImDrawListPtr)(ref drawList)).AddImage(icon.Handle, min + new Vector2(2f, 2f), max - new Vector2(2f, 2f));
			((ImDrawListPtr)(ref drawList)).AddRectFilledMultiColor(new Vector2(min.X + 2f, min.Y + (max.Y - min.Y) * 0.45f), max - new Vector2(2f, 2f), ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0f)), ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0f)), ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.45f)), ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.45f)));
		}
		else
		{
			using (plugin.Fonts.Icon.PushSafe())
			{
				UiHelpers.DrawScaledIcon(drawList, (FontAwesomeIcon)61543, (min + max) / 2f, ImGui.GetColorU32(hovered ? Theme.AccentHover : Theme.TextDisabled));
			}
		}
		bool isError;
		bool flagged = SlotHasFinding(GearCatalog.Label(slot), out isError);
		Vector4 borderColor = ((!flagged) ? Theme.Accent : (isError ? Theme.Warning : Theme.Accent));
		float borderAlpha = (flagged ? 1f : (hovered ? 0.95f : (((object)piece == null) ? 0.22f : 0.55f)));
		((ImDrawListPtr)(ref drawList)).AddRect(min, max, ImGui.GetColorU32(new Vector4(borderColor.X, borderColor.Y, borderColor.Z, borderAlpha)), 6f, (ImDrawFlags)0, flagged ? 2f : 1.5f);
		if (flagged)
		{
			Vector2 dot = new Vector2(max.X - 4f, min.Y + 4f);
			((ImDrawListPtr)(ref drawList)).AddCircleFilled(dot, 4f, ImGui.GetColorU32(isError ? Theme.Warning : Theme.Accent));
			((ImDrawListPtr)(ref drawList)).AddCircleFilled(dot, 1.6f, ImGui.GetColorU32(Theme.Background));
		}
		if ((object)piece != null)
		{
			DrawMateriaPips(drawList, min, max, slot, piece);
		}
		if (hovered)
		{
			if ((object)piece != null)
			{
				DrawItemTooltip(slot, piece, Config.MateriaSelection.GetValueOrDefault(GearCatalog.Label(slot)), RelicStatsForDisplay());
			}
			else
			{
				ImU8String tooltip = default(ImU8String);
				((ImU8String)(ref tooltip))._002Ector(33, 1);
				((ImU8String)(ref tooltip)).AppendFormatted<string>(GearCatalog.Label(slot));
				((ImU8String)(ref tooltip)).AppendLiteral("\nEmpty - click to choose a piece.");
				ImGui.SetTooltip(tooltip);
			}
		}
		if (clicked)
		{
			ImU8String val2 = default(ImU8String);
			((ImU8String)(ref val2))._002Ector(6, 1);
			((ImU8String)(ref val2)).AppendLiteral("##pick");
			((ImU8String)(ref val2)).AppendFormatted<GearSlot>(slot);
			ImGui.OpenPopup(val2, (ImGuiPopupFlags)0);
		}
		if (hovered && ImGui.IsMouseClicked((ImGuiMouseButton)1) && (object)piece != null)
		{
			string label = GearCatalog.Label(slot);
			Config.GearSelection.Remove(label);
			Config.MateriaSelection.Remove(label);
			if (piece.IsCustomisableRelic)
			{
				Config.Relic.Clear();
			}
			RebuildStatsFromGear();
		}
		DrawGearPicker(slot);
	}

	private void DrawMateriaPips(ImDrawListPtr drawList, Vector2 min, Vector2 max, GearSlot slot, GearPiece piece)
	{
		if (piece.IsCustomisableRelic || piece.MateriaSlots <= 0)
		{
			return;
		}
		List<int> melds = Config.MateriaSelection.GetValueOrDefault(GearCatalog.Label(slot));
		float span = (float)piece.MateriaSlots * 2.6f * 2f + (float)(piece.MateriaSlots - 1) * 3.4f;
		float centre = (min.X + max.X) / 2f;
		float y = max.Y - 2.6f - 3.5f;
		float x = centre - span / 2f + 2.6f;
		((ImDrawListPtr)(ref drawList)).AddRectFilled(new Vector2(centre - span / 2f - 4f, y - 2.6f - 2f), new Vector2(centre + span / 2f + 4f, y + 2.6f + 2f), ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.55f)), 4.6f);
		for (int i = 0; i < piece.MateriaSlots; i++)
		{
			if (melds != null && i < melds.Count && melds[i] != 0)
			{
				((ImDrawListPtr)(ref drawList)).AddCircleFilled(new Vector2(x, y), 2.6f, ImGui.GetColorU32(Theme.Accent));
			}
			else
			{
				((ImDrawListPtr)(ref drawList)).AddCircleFilled(new Vector2(x, y), 2.6f, ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.5f)));
				Vector2 vector = new Vector2(x, y);
				Vector4 textDisabled = Theme.TextDisabled;
				textDisabled.W = 0.85f;
				((ImDrawListPtr)(ref drawList)).AddCircle(vector, 2.6f, ImGui.GetColorU32(textDisabled), 0, 1f);
			}
			x += 8.6f;
		}
	}

	private static void DrawItemTooltip(GearSlot slot, GearPiece piece, IReadOnlyList<int>? melds = null, IReadOnlyDictionary<string, int>? relicStats = null)
	{
		//IL_0013: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0103: Unknown result type (might be due to invalid IL or missing references)
		//IL_0136: Unknown result type (might be due to invalid IL or missing references)
		//IL_0169: Unknown result type (might be due to invalid IL or missing references)
		//IL_019c: Unknown result type (might be due to invalid IL or missing references)
		//IL_01dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_020f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0242: Unknown result type (might be due to invalid IL or missing references)
		//IL_029d: Unknown result type (might be due to invalid IL or missing references)
		//IL_04c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0313: Unknown result type (might be due to invalid IL or missing references)
		//IL_0318: Unknown result type (might be due to invalid IL or missing references)
		//IL_0346: Unknown result type (might be due to invalid IL or missing references)
		//IL_0496: Unknown result type (might be due to invalid IL or missing references)
		ImGui.BeginTooltip();
		Vector4 accent = Theme.Accent;
		ImGui.TextColored(ref accent, ImU8String.op_Implicit(piece.Name));
		ImU8String val = default(ImU8String);
		((ImU8String)(ref val))._002Ector(18, 2);
		((ImU8String)(ref val)).AppendFormatted<string>(GearCatalog.Label(slot));
		((ImU8String)(ref val)).AppendLiteral("   -   Item Level ");
		((ImU8String)(ref val)).AppendFormatted<int>(piece.ItemLevel);
		ImGui.TextColored(ref Theme.TextDim, val);
		ImGui.Separator();
		if (piece.WeaponDamage > 0)
		{
			ImU8String val2 = default(ImU8String);
			((ImU8String)(ref val2))._002Ector(18, 1);
			((ImU8String)(ref val2)).AppendLiteral("Physical Damage   ");
			((ImU8String)(ref val2)).AppendFormatted<int>(piece.WeaponDamage);
			ImGui.TextUnformatted(val2);
			ImU8String val3 = default(ImU8String);
			((ImU8String)(ref val3))._002Ector(19, 1);
			((ImU8String)(ref val3)).AppendLiteral("Delay             ");
			((ImU8String)(ref val3)).AppendFormatted<double>(piece.WeaponDelay, "F2");
			((ImU8String)(ref val3)).AppendLiteral("s");
			ImGui.TextUnformatted(val3);
		}
		if (piece.MainStat > 0)
		{
			ImU8String val4 = default(ImU8String);
			((ImU8String)(ref val4))._002Ector(1, 2);
			((ImU8String)(ref val4)).AppendFormatted<string>(GearCatalog.MainStatLabel, -18);
			((ImU8String)(ref val4)).AppendLiteral("+");
			((ImU8String)(ref val4)).AppendFormatted<int>(piece.MainStat);
			ImGui.TextUnformatted(val4);
		}
		if (piece.Crit > 0)
		{
			ImU8String val5 = default(ImU8String);
			((ImU8String)(ref val5))._002Ector(19, 1);
			((ImU8String)(ref val5)).AppendLiteral("Critical Hit      +");
			((ImU8String)(ref val5)).AppendFormatted<int>(piece.Crit);
			ImGui.TextUnformatted(val5);
		}
		if (piece.Determination > 0)
		{
			ImU8String val6 = default(ImU8String);
			((ImU8String)(ref val6))._002Ector(19, 1);
			((ImU8String)(ref val6)).AppendLiteral("Determination     +");
			((ImU8String)(ref val6)).AppendFormatted<int>(piece.Determination);
			ImGui.TextUnformatted(val6);
		}
		if (piece.DirectHit > 0)
		{
			ImU8String val7 = default(ImU8String);
			((ImU8String)(ref val7))._002Ector(19, 1);
			((ImU8String)(ref val7)).AppendLiteral("Direct Hit        +");
			((ImU8String)(ref val7)).AppendFormatted<int>(piece.DirectHit);
			ImGui.TextUnformatted(val7);
		}
		if (piece.SkillSpeed > 0)
		{
			ImU8String val8 = default(ImU8String);
			((ImU8String)(ref val8))._002Ector(1, 2);
			((ImU8String)(ref val8)).AppendFormatted<string>(GearCatalog.SpeedStatName, -18);
			((ImU8String)(ref val8)).AppendLiteral("+");
			((ImU8String)(ref val8)).AppendFormatted<int>(piece.SkillSpeed);
			ImGui.TextUnformatted(val8);
		}
		if (piece.Tenacity > 0)
		{
			ImU8String val9 = default(ImU8String);
			((ImU8String)(ref val9))._002Ector(19, 1);
			((ImU8String)(ref val9)).AppendLiteral("Tenacity          +");
			((ImU8String)(ref val9)).AppendFormatted<int>(piece.Tenacity);
			ImGui.TextUnformatted(val9);
		}
		if (piece.Piety > 0)
		{
			ImU8String val10 = default(ImU8String);
			((ImU8String)(ref val10))._002Ector(19, 1);
			((ImU8String)(ref val10)).AppendLiteral("Piety             +");
			((ImU8String)(ref val10)).AppendFormatted<int>(piece.Piety);
			ImGui.TextUnformatted(val10);
		}
		bool isRelic = piece.IsCustomisableRelic;
		if (isRelic || piece.MateriaSlots > 0)
		{
			ImGui.Separator();
			ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit(isRelic ? "Relic substats" : $"{piece.MateriaSlots} materia slot(s)"));
			if (isRelic && relicStats != null && relicStats.Count > 0)
			{
				foreach (KeyValuePair<string, int> item in relicStats.OrderByDescending<KeyValuePair<string, int>, int>((KeyValuePair<string, int> kv) => kv.Value))
				{
					item.Deconstruct(out var key, out var value);
					string stat = key;
					int value2 = value;
					accent = Theme.Accent;
					ImU8String val11 = new ImU8String(4, 2);
					((ImU8String)(ref val11)).AppendLiteral("  ");
					((ImU8String)(ref val11)).AppendFormatted<string>(stat, -4);
					((ImU8String)(ref val11)).AppendLiteral(" +");
					((ImU8String)(ref val11)).AppendFormatted<int>(value2);
					ImGui.TextColored(ref accent, val11);
				}
			}
			else if (melds != null && melds.Count > 0)
			{
				foreach (int encoded in melds)
				{
					MateriaOption? option = MateriaCatalog.Decode(encoded) ?? MateriaCatalog.FromEquipped((ushort)MateriaOption.Decode(encoded).RowId, (byte)MateriaOption.Decode(encoded).Grade);
					if (option.HasValue)
					{
						MateriaOption o = option.GetValueOrDefault();
						accent = Theme.Accent;
						ImGui.TextColored(ref accent, ImU8String.op_Implicit(isRelic ? $"  {GearCatalog.StatLabel(o.Stat),-4} +{o.Value}" : $"  {o.Name}  +{o.Value} {GearCatalog.StatLabel(o.Stat)}"));
					}
				}
			}
			else if (isRelic)
			{
				ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("  none chosen yet"));
			}
		}
		ImGui.EndTooltip();
	}

	private void DrawGearPicker(GearSlot slot)
	{
		//IL_001d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0171: Unknown result type (might be due to invalid IL or missing references)
		//IL_0176: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0151: Unknown result type (might be due to invalid IL or missing references)
		ImU8String val = default(ImU8String);
		((ImU8String)(ref val))._002Ector(6, 1);
		((ImU8String)(ref val)).AppendLiteral("##pick");
		((ImU8String)(ref val)).AppendFormatted<GearSlot>(slot);
		if (!ImGui.BeginPopup(val, (ImGuiWindowFlags)0))
		{
			return;
		}
		string label = GearCatalog.Label(slot);
		Vector4 accent = Theme.Accent;
		ImGui.TextColored(ref accent, ImU8String.op_Implicit(label));
		GearPiece current = GearCatalog.ById(Config.GearSelection.GetValueOrDefault(label));
		if ((object)current != null && current.IsCustomisableRelic)
		{
			ImGui.Separator();
			DrawRelicEditor();
		}
		if ((object)current != null && current.MateriaSlots > 0)
		{
			ImGui.Separator();
			DrawMeldEditor(label, current);
		}
		ImGui.Separator();
		ImGui.SetNextItemWidth(300f);
		ImGui.InputTextWithHint(ImU8String.op_Implicit("##gearfilter"), ImU8String.op_Implicit("Search..."), ref gearFilter, 64, (ImGuiInputTextFlags)0, (ImGuiInputTextCallbackDelegate)null);
		ImGui.Separator();
		ImGui.BeginChild(ImU8String.op_Implicit("##gearlist"), new Vector2(360f, 320f), false, (ImGuiWindowFlags)0);
		IReadOnlyList<GearPiece> readOnlyList = GearCatalog.For(slot);
		if (readOnlyList.Count == 0)
		{
			ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("No gear found for this slot."));
		}
		foreach (GearPiece option in readOnlyList)
		{
			if (gearFilter.Length > 0 && !option.Name.Contains(gearFilter, StringComparison.OrdinalIgnoreCase))
			{
				continue;
			}
			IDalamudTextureWrap icon = GameData.Icon(option.IconId);
			if (icon != null)
			{
				ImGui.Image(icon.Handle, new Vector2(22f, 22f));
				ImGui.SameLine();
			}
			ImU8String val2 = new ImU8String(5, 3);
			((ImU8String)(ref val2)).AppendLiteral("i");
			((ImU8String)(ref val2)).AppendFormatted<int>(option.ItemLevel);
			((ImU8String)(ref val2)).AppendLiteral("  ");
			((ImU8String)(ref val2)).AppendFormatted<string>(option.Name);
			((ImU8String)(ref val2)).AppendLiteral("##");
			((ImU8String)(ref val2)).AppendFormatted<uint>(option.ItemId);
			if (ImGui.Selectable(val2, false, (ImGuiSelectableFlags)0, default(Vector2)))
			{
				string slotLabel = GearCatalog.Label(slot);
				uint valueOrDefault = Config.GearSelection.GetValueOrDefault(slotLabel);
				Config.GearSelection[slotLabel] = option.ItemId;
				if (valueOrDefault != option.ItemId)
				{
					AdoptOwnedMelds(slotLabel, option);
					if (!option.IsCustomisableRelic)
					{
						Config.Relic.Clear();
					}
				}
				RebuildStatsFromGear();
				ImGui.CloseCurrentPopup();
			}
			if (ImGui.IsItemHovered())
			{
				DrawItemTooltip(slot, option);
			}
		}
		ImGui.EndChild();
		if (EchoButton.Draw($"##clear{slot}", "Clear slot", new Vector2(110f, 24f)))
		{
			Config.GearSelection.Remove(GearCatalog.Label(slot));
			RebuildStatsFromGear();
			ImGui.CloseCurrentPopup();
		}
		ImGui.EndPopup();
	}

	private void DrawRelicEditor()
	{
		//IL_00c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_0332: Unknown result type (might be due to invalid IL or missing references)
		//IL_0314: Unknown result type (might be due to invalid IL or missing references)
		//IL_0362: Unknown result type (might be due to invalid IL or missing references)
		GearPiece weapon = GearCatalog.ById(Config.GearSelection.GetValueOrDefault(GearCatalog.Label(GearSlot.Weapon)));
		GearPiece shield = GearCatalog.ById(Config.GearSelection.GetValueOrDefault(GearCatalog.Label(GearSlot.OffHand)));
		RelicSlot scale = (weapon?.RelicScale).GetValueOrDefault();
		bool split = shield?.IsCustomisableRelic ?? false;
		ImU8String val = default(ImU8String);
		((ImU8String)(ref val))._002Ector(30, 2);
		((ImU8String)(ref val)).AppendLiteral("RELIC SUBSTATS  (2 x +");
		((ImU8String)(ref val)).AppendFormatted<string>(Major());
		((ImU8String)(ref val)).AppendLiteral(", 1 x +");
		((ImU8String)(ref val)).AppendFormatted<string>(Minor());
		((ImU8String)(ref val)).AppendLiteral(")");
		ImGui.TextColored(ref Theme.TextDim, val);
		if (split)
		{
			ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("  Split across the sword and shield; the total is the same."));
		}
		RelicAllocation relic = Config.Relic;
		bool changed = false;
		CombatRole role = JobRegistry.ForOrDefault(Config.SelectedJobId).CreateSim().Role;
		List<SubStat> useless = (from stat in Enum.GetValues<SubStat>()
			where !role.GearCarries(stat)
			select stat).ToList();
		foreach (SubStat dead in useless)
		{
			bool cleared = false;
			if (relic.MajorA == (int)dead)
			{
				relic.MajorA = -1;
				cleared = true;
			}
			if (relic.MajorB == (int)dead)
			{
				relic.MajorB = -1;
				cleared = true;
			}
			if (relic.Minor == (int)dead)
			{
				relic.Minor = -1;
				cleared = true;
			}
			if (cleared)
			{
				changed = true;
				relicStatCleared = GearCatalog.StatLabel(dead);
				Plugin.Log.Information($"EchoSim: cleared a {dead} relic allocation - this job's relic cannot be given it.", Array.Empty<object>());
			}
		}
		changed |= RelicStatCombo("Major A", "+" + Major(), useless, () => relic.MajorA, delegate(int v)
		{
			relic.MajorA = v;
		});
		changed |= RelicStatCombo("Major B", "+" + Major(), useless, () => relic.MajorB, delegate(int v)
		{
			relic.MajorB = v;
		});
		changed |= RelicStatCombo("Minor", "+" + Minor(), useless, () => relic.Minor, delegate(int v)
		{
			relic.Minor = v;
		});
		if (relicStatCleared != null)
		{
			if (relic.IsComplete)
			{
				relicStatCleared = null;
			}
			else
			{
				ImU8String val2 = default(ImU8String);
				((ImU8String)(ref val2))._002Ector(74, 1);
				((ImU8String)(ref val2)).AppendLiteral("  This job's relic can't be given ");
				((ImU8String)(ref val2)).AppendFormatted<string>(relicStatCleared);
				((ImU8String)(ref val2)).AppendLiteral(", so it was cleared - pick another stat.");
				ImGui.TextColored(ref Theme.Warning, val2);
			}
		}
		if (!relic.IsDistinct)
		{
			ImGui.TextColored(ref Theme.Warning, ImU8String.op_Implicit("  Each stat can only be chosen once."));
		}
		else if (!relic.IsComplete && relic.AnySet)
		{
			ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("  Some allocations are unset."));
		}
		if (changed)
		{
			plugin.SaveConfig();
			RebuildStatsFromGear();
		}
		string Major()
		{
			if (split)
			{
				return $"{RelicAllocation.MajorValue(scale)}+{RelicAllocation.MajorValue(RelicSlot.OffHand)}";
			}
			return $"{RelicAllocation.MajorValue(scale)}";
		}
		string Minor()
		{
			if (split)
			{
				return $"{RelicAllocation.MinorValue(scale)}+{RelicAllocation.MinorValue(RelicSlot.OffHand)}";
			}
			return $"{RelicAllocation.MinorValue(scale)}";
		}
	}

	private static bool RelicStatCombo(string label, string suffix, IReadOnlyList<SubStat> useless, Func<int> get, Action<int> set)
	{
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		int currentValue = get();
		string preview = ((currentValue < 0) ? "Unset" : (GearCatalog.StatLabel((SubStat)currentValue) + "  " + suffix));
		ImGui.AlignTextToFramePadding();
		ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit(label));
		ImGui.SameLine(UiHelpers.S(80f));
		if (!EchoCombo.Begin("##relic" + label, preview, UiHelpers.S(200f)))
		{
			return false;
		}
		bool changed = false;
		if (EchoCombo.Item("Unset", currentValue < 0))
		{
			set(-1);
			changed = true;
		}
		SubStat[] values = Enum.GetValues<SubStat>();
		foreach (SubStat stat in values)
		{
			if (!useless.Contains(stat) && EchoCombo.Item(GearCatalog.StatLabel(stat) + "  " + suffix, currentValue == (int)stat))
			{
				set((int)stat);
				changed = true;
			}
		}
		EchoCombo.End();
		return changed;
	}

	private void DrawMeldEditor(string slotLabel, GearPiece piece)
	{
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		ImU8String val = default(ImU8String);
		((ImU8String)(ref val))._002Ector(19, 1);
		((ImU8String)(ref val)).AppendLiteral("MATERIA  (");
		((ImU8String)(ref val)).AppendFormatted<int>(piece.MateriaSlots);
		((ImU8String)(ref val)).AppendLiteral(" slot(s))");
		ImGui.TextColored(ref Theme.TextDim, val);
		List<int> existing;
		List<int> melds = (Config.MateriaSelection.TryGetValue(slotLabel, out existing) ? new List<int>(existing) : new List<int>());
		int capacity = Math.Max(piece.MateriaSlots, (melds.Count > piece.MateriaSlots) ? piece.MaxMelds : piece.MateriaSlots);
		while (melds.Count < capacity)
		{
			melds.Add(0);
		}
		if (melds.Count > capacity)
		{
			melds.RemoveRange(capacity, melds.Count - capacity);
		}
		bool changed = false;
		int i;
		for (i = 0; i < capacity; i++)
		{
			MateriaOption? chosen = ((melds[i] == 0) ? ((MateriaOption?)null) : MateriaCatalog.Decode(melds[i]));
			object obj;
			if (chosen.HasValue)
			{
				MateriaOption c = chosen.GetValueOrDefault();
				obj = $"{GearCatalog.StatLabel(c.Stat)} +{c.Value}";
			}
			else
			{
				obj = "Empty";
			}
			string preview = (string)obj;
			if (!EchoCombo.Begin($"##meld{slotLabel}{i}", preview, UiHelpers.S(220f)))
			{
				continue;
			}
			if (EchoCombo.Item("Empty", melds[i] == 0))
			{
				melds[i] = 0;
				changed = true;
			}
			foreach (MateriaOption option in MateriaCatalog.All())
			{
				int others = (from o in melds.Where((int _, int idx) => idx != i).Select(MateriaCatalog.Decode)
					where o.HasValue && o.Value.Stat == option.Stat
					select o).Sum((MateriaOption? o) => o.Value.Value);
				int headroom = Math.Max(0, piece.CapFor(option.Stat) - piece.StatFor(option.Stat) - others);
				int effective = Math.Min(option.Value, headroom);
				if (EchoCombo.Item((effective == option.Value) ? $"{option.Name}  (+{option.Value} {GearCatalog.StatLabel(option.Stat)})" : $"{option.Name}  (+{effective} of {option.Value} - capped)", melds[i] == option.Encoded, option.IconId))
				{
					melds[i] = option.Encoded;
					changed = true;
				}
			}
			EchoCombo.End();
		}
		if (changed)
		{
			Config.MateriaSelection[slotLabel] = melds;
			RebuildStatsFromGear();
		}
	}

	private void RebuildStatsFromGear()
	{
		IJobSim job = JobRegistry.ForOrDefault(Config.SelectedJobId).CreateSim();
		Dictionary<SubStat, int> inferred = ((Config.InferredRelicStats.Count == 0) ? null : SubStats.Parse(Config.InferredRelicStats));
		Config.Stats = GearCatalog.ToStatPreset(Config.GearSelection, job.MainStatModifier, "Selected gear", Config.MateriaSelection, Config.Relic, inferred);
		GearCatalog.ApplyCorrection(Config.Stats, Config.ModelCorrection);
		Config.StatsFromCharacterSheet = false;
		plugin.SaveConfig();
		RefreshGearFindings();
		foreach (Finding finding in gearFindings.Where((Finding f) => f.Severity != Severity.Info))
		{
			Plugin.Log.Information($"EchoSim gear check [{finding.Severity}] {finding.Message}", Array.Empty<object>());
		}
		int errors = gearFindings.ErrorCount();
		int warnings = gearFindings.WarningCount();
		statusMessage = ((errors + warnings == 0) ? "Stats rebuilt from your gear and melds." : "Stats rebuilt.");
		statusColor = Theme.Accent;
	}

	private void AdoptOwnedMelds(string slotLabel, GearPiece piece)
	{
		List<int> owned = GearReader.FindMeldsForItem(piece.ItemId);
		if (owned != null && owned.Count > 0)
		{
			Config.MateriaSelection[slotLabel] = owned;
		}
		else
		{
			Config.MateriaSelection.Remove(slotLabel);
		}
	}

	private Dictionary<string, int> RelicStatsForDisplay()
	{
		Dictionary<string, int> result = new Dictionary<string, int>();
		if (Config.InferredRelicStats.Count > 0)
		{
			foreach (var (name, value) in Config.InferredRelicStats)
			{
				if (SubStats.TryParse(name, out var stat))
				{
					result[GearCatalog.StatLabel(stat)] = value;
				}
			}
			return result;
		}
		foreach (var (stat2, value2) in Config.Relic.Entries())
		{
			result[GearCatalog.StatLabel(stat2)] = result.GetValueOrDefault(GearCatalog.StatLabel(stat2)) + value2;
		}
		return result;
	}

	private void RefreshGearFindings()
	{
		GearSetup setup = GearSetupBuilder.Build(JobRegistry.ForOrDefault(Config.SelectedJobId).Name, Config.GearSelection, Config.MateriaSelection, Config.Relic, Config.InferredRelicStats)with
		{
			StatsFromCharacterSheet = Config.StatsFromCharacterSheet
		};
		gearFindings = GearValidator.Validate(setup);
	}

	private void OptimiseMelds(bool silent = false)
	{
		IJobSim job = JobRegistry.ForOrDefault(Config.SelectedJobId).CreateSim();
		AutoCritProfile profile = JobRegistry.AutoCritProfileFor(Config.SelectedJobId);
		double before = MeldOptimiser.DamageIndex(BuildStats(), profile);
		StatPreset previousStats = Config.Stats.Clone();
		Dictionary<string, List<int>> previousMelds = Config.MateriaSelection.ToDictionary<KeyValuePair<string, List<int>>, string, List<int>>((KeyValuePair<string, List<int>> kv) => kv.Key, (KeyValuePair<string, List<int>> kv) => new List<int>(kv.Value));
		RelicAllocation previousRelic = Config.Relic.Clone();
		bool previousFromSheet = Config.StatsFromCharacterSheet;
		Dictionary<SubStat, int> inferred = ((Config.InferredRelicStats.Count == 0) ? null : SubStats.Parse(Config.InferredRelicStats));
		GearPiece weapon = GearCatalog.ById(Config.GearSelection.GetValueOrDefault(GearCatalog.Label(GearSlot.Weapon)));
		int num;
		if ((object)weapon != null && weapon.IsCustomisableRelic)
		{
			num = ((Config.InferredRelicStats.Count == 0) ? 1 : 0);
			if (num != 0)
			{
				Config.Relic = MeldOptimiser.OptimiseRelic(Config.GearSelection, Config.MateriaSelection, ToStats, JobRegistry.ForOrDefault(Config.SelectedJobId).CreateSim().Role, profile);
			}
		}
		else
		{
			num = 0;
		}
		Config.MateriaSelection = MeldOptimiser.Optimise(Config.GearSelection, Config.Relic, ToStats, inferred, JobRegistry.ForOrDefault(Config.SelectedJobId).TargetGcd, profile);
		if (num != 0)
		{
			Config.Relic = MeldOptimiser.OptimiseRelic(Config.GearSelection, Config.MateriaSelection, ToStats, JobRegistry.ForOrDefault(Config.SelectedJobId).CreateSim().Role, profile);
		}
		RebuildStatsFromGear();
		double after = MeldOptimiser.DamageIndex(BuildStats(), profile);
		if (after < before - 1E-09)
		{
			Config.Stats = previousStats;
			Config.MateriaSelection = previousMelds;
			Config.Relic = previousRelic;
			Config.StatsFromCharacterSheet = previousFromSheet;
			plugin.SaveConfig();
			RefreshGearFindings();
			statusMessage = "Left your melds alone - nothing it tried beat what you already have.";
			statusColor = Theme.TextDim;
		}
		else if (!silent)
		{
			double gain = ((before > 0.0) ? (after / before - 1.0) : 0.0);
			int melded = Config.MateriaSelection.Sum<KeyValuePair<string, List<int>>>((KeyValuePair<string, List<int>> kv) => kv.Value.Count);
			statusMessage = ((gain > 0.0) ? $"Melded {melded} materia. Damage up {gain:0.00%}." : $"Melded {melded} materia. Already optimal.");
			statusColor = Theme.Accent;
		}
		PlayerStats ToStats(StatPreset preset)
		{
			return preset.ToPlayerStats(job, Config.PartyBonus, GameData.FoodById(Config.FoodItemId), Config.Potion);
		}
	}

	private static bool StatInput(string label, ref int value)
	{
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		ImGui.SetNextItemWidth(UiHelpers.S(140f));
		return ImGui.InputInt(ImU8String.op_Implicit(label), ref value, 1, 10, default(ImU8String), (ImGuiInputTextFlags)0);
	}

	private static Vector4 RoleColour(JobRole role)
	{
		return role switch
		{
			JobRole.Tank => Theme.RoleTank, 
			JobRole.Healer => Theme.RoleHealer, 
			_ => Theme.RoleDps, 
		};
	}

	private static string RoleName(JobRole role)
	{
		return role switch
		{
			JobRole.Tank => "Tank", 
			JobRole.Healer => "Healer", 
			_ => "DPS", 
		};
	}

	private void DrawBreakdownTab()
	{
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Unknown result type (might be due to invalid IL or missing references)
		//IL_0097: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0117: Unknown result type (might be due to invalid IL or missing references)
		//IL_0172: Unknown result type (might be due to invalid IL or missing references)
		//IL_0191: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f0: Unknown result type (might be due to invalid IL or missing references)
		if (result == null)
		{
			ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("Run a simulation to see where the damage went."));
			return;
		}
		ImGui.Spacing();
		int tableStyle = Theme.PushTableStyle();
		if (!ImGui.BeginTable(ImU8String.op_Implicit("##breakdown"), 5, (ImGuiTableFlags)33579200, new Vector2(0f, ImGui.GetContentRegionAvail().Y), 0f))
		{
			Theme.PopTableStyle(tableStyle);
			return;
		}
		ImGui.TableSetupScrollFreeze(0, 1);
		ImGui.TableSetupColumn(ImU8String.op_Implicit("Action"), (ImGuiTableColumnFlags)4, 2.6f, 0u);
		ImGui.TableSetupColumn(ImU8String.op_Implicit("Hits"), (ImGuiTableColumnFlags)4, 0.7f, 0u);
		ImGui.TableSetupColumn(ImU8String.op_Implicit("Damage"), (ImGuiTableColumnFlags)4, 1.3f, 0u);
		ImGui.TableSetupColumn(ImU8String.op_Implicit("DPS"), (ImGuiTableColumnFlags)4, 1f, 0u);
		ImGui.TableSetupColumn(ImU8String.op_Implicit("Share"), (ImGuiTableColumnFlags)4, 1.4f, 0u);
		ImGui.TableHeadersRow();
		foreach (SkillBreakdown row in result.Breakdown())
		{
			ImGui.TableNextRow();
			ImGui.TableNextColumn();
			IDalamudTextureWrap icon = GameData.Icon(GameData.ActionIcon(row.Name));
			if (icon != null)
			{
				ImGui.Image(icon.Handle, new Vector2(26f, 26f));
				ImGui.SameLine();
			}
			else
			{
				ImGui.Dummy(new Vector2(26f, 26f));
				ImGui.SameLine();
			}
			ImGui.SetCursorPosY(ImGui.GetCursorPosY() + (26f - ImGui.GetTextLineHeight()) / 2f);
			ImGui.TextUnformatted(ImU8String.op_Implicit(row.Name));
			ImGui.TableNextColumn();
			ImGui.TextUnformatted(ImU8String.op_Implicit(row.Casts.ToString()));
			ImGui.TableNextColumn();
			ImU8String val = new ImU8String(0, 1);
			((ImU8String)(ref val)).AppendFormatted<double>(row.TotalDamage, "N0");
			ImGui.TextUnformatted(val);
			ImGui.TableNextColumn();
			ImU8String val2 = new ImU8String(0, 1);
			((ImU8String)(ref val2)).AppendFormatted<double>(row.TotalDamage / result.Duration, "N0");
			ImGui.TextUnformatted(val2);
			ImGui.TableNextColumn();
			Theme.ShareBar((float)row.DamageShare, ImGui.GetContentRegionAvail().X, $"{row.DamageShare:P1}");
		}
		ImGui.EndTable();
		Theme.PopTableStyle(tableStyle);
	}

	private void DrawTimelineTab()
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_0118: Unknown result type (might be due to invalid IL or missing references)
		//IL_012e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0144: Unknown result type (might be due to invalid IL or missing references)
		//IL_015a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0172: Unknown result type (might be due to invalid IL or missing references)
		//IL_007d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0092: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0194: Unknown result type (might be due to invalid IL or missing references)
		//IL_0378: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_0243: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0366: Unknown result type (might be due to invalid IL or missing references)
		//IL_0353: Unknown result type (might be due to invalid IL or missing references)
		if (result == null)
		{
			ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("Run a simulation to see the rotation it played."));
			return;
		}
		ImGui.Spacing();
		(string, string, string)[] prePullSteps = JobRegistry.ForOrDefault(Config.SelectedJobId).PrePullSteps;
		if (prePullSteps.Length != 0)
		{
			string names = string.Join("  ->  ", prePullSteps.Select(((string Timing, string Action, string Why) s) => s.Timing + " " + s.Action));
			Vector4 accent = Theme.Accent;
			ImGui.TextColored(ref accent, ImU8String.op_Implicit("Before the pull:"));
			ImGui.SameLine();
			ImGui.TextColored(ref Theme.Text, ImU8String.op_Implicit(names));
			ImGui.PushTextWrapPos(ImGui.GetContentRegionAvail().X - 12f);
			ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("Cast before the timer, so it costs no time in the fight and is not simulated below. Anything it leaves behind - gauge, buffs, an element - the simulation starts with. See the Opener tab for why each one is there."));
			ImGui.PopTextWrapPos();
			ImGui.Spacing();
		}
		int tableStyle = Theme.PushTableStyle();
		if (!ImGui.BeginTable(ImU8String.op_Implicit("##timeline"), 4, (ImGuiTableFlags)33579200, new Vector2(0f, ImGui.GetContentRegionAvail().Y), 0f))
		{
			Theme.PopTableStyle(tableStyle);
			return;
		}
		ImGui.TableSetupScrollFreeze(0, 1);
		ImGui.TableSetupColumn(ImU8String.op_Implicit("Time"), (ImGuiTableColumnFlags)4, 0.8f, 0u);
		ImGui.TableSetupColumn(ImU8String.op_Implicit("Action"), (ImGuiTableColumnFlags)4, 2.4f, 0u);
		ImGui.TableSetupColumn(ImU8String.op_Implicit("Damage"), (ImGuiTableColumnFlags)4, 1.2f, 0u);
		ImGui.TableSetupColumn(ImU8String.op_Implicit("Delay"), (ImGuiTableColumnFlags)4, 0.8f, 0u);
		ImGui.TableHeadersRow();
		ImGuiListClipper clipper = default(ImGuiListClipper);
		((ImGuiListClipper)(ref clipper)).Begin(result.Timeline.Count);
		ImU8String val = default(ImU8String);
		ImU8String val2 = default(ImU8String);
		while (((ImGuiListClipper)(ref clipper)).Step())
		{
			for (int i = clipper.DisplayStart; i < clipper.DisplayEnd; i++)
			{
				TimelineEntry entry = result.Timeline[i];
				ImGui.TableNextRow();
				ImGui.TableNextColumn();
				((ImU8String)(ref val))._002Ector(1, 1);
				((ImU8String)(ref val)).AppendFormatted<double>(entry.Time, "F2");
				((ImU8String)(ref val)).AppendLiteral("s");
				ImGui.TextColored(ref Theme.TextDim, val);
				ImGui.TableNextColumn();
				bool num = entry.Kind == ActionKind.OffGcd;
				if (num)
				{
					ImGui.Dummy(new Vector2(14f, 0f));
					ImGui.SameLine(0f, 0f);
				}
				IDalamudTextureWrap actionIcon = GameData.Icon(GameData.ActionIcon(entry.Action));
				if (actionIcon != null)
				{
					ImGui.Image(actionIcon.Handle, new Vector2(20f, 20f));
				}
				else
				{
					ImGui.Dummy(new Vector2(20f, 20f));
				}
				ImGui.SameLine();
				ImGui.SetCursorPosY(ImGui.GetCursorPosY() + (20f - ImGui.GetTextLineHeight()) / 2f);
				Vector4 accent = (num ? Theme.TextDim : Theme.Text);
				ImGui.TextColored(ref accent, ImU8String.op_Implicit(entry.Action));
				ImGui.TableNextColumn();
				ImGui.TextUnformatted(ImU8String.op_Implicit((entry.Damage > 0.0) ? $"{entry.Damage:N0}" : "-"));
				ImGui.TableNextColumn();
				if (entry.GcdDelaySeconds > 0.001)
				{
					((ImU8String)(ref val2))._002Ector(2, 1);
					((ImU8String)(ref val2)).AppendLiteral("+");
					((ImU8String)(ref val2)).AppendFormatted<double>(entry.GcdDelaySeconds, "F2");
					((ImU8String)(ref val2)).AppendLiteral("s");
					ImGui.TextColored(ref Theme.Warning, val2);
				}
				else
				{
					ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("-"));
				}
			}
		}
		((ImGuiListClipper)(ref clipper)).End();
		ImGui.EndTable();
		Theme.PopTableStyle(tableStyle);
	}

	private void DrawBurstTab()
	{
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e1: Unknown result type (might be due to invalid IL or missing references)
		if (result == null || buckets.Length == 0)
		{
			ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("Run a simulation to see the burst cycle."));
			return;
		}
		ImGui.Spacing();
		ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("DPS in each 10-second slice of the fight. The regular spikes are the two-minute burst\nwindows - even, repeating peaks mean the cycle is holding together. A peak that shrinks\nor drifts later each time means cooldowns are slipping out of alignment."));
		ImGui.Spacing();
		float peak = buckets.Max();
		ImU8String val = default(ImU8String);
		((ImU8String)(ref val))._002Ector(5, 1);
		((ImU8String)(ref val)).AppendLiteral("peak ");
		((ImU8String)(ref val)).AppendFormatted<float>(peak, "N0");
		ImGui.TextColored(ref Theme.Text, val);
		ImGui.SameLine();
		ImU8String val2 = default(ImU8String);
		((ImU8String)(ref val2))._002Ector(30, 2);
		((ImU8String)(ref val2)).AppendLiteral("   average ");
		((ImU8String)(ref val2)).AppendFormatted<double>(result.Dps, "N0");
		((ImU8String)(ref val2)).AppendLiteral(" DPS   -   ");
		((ImU8String)(ref val2)).AppendFormatted<double>(10.0, "F0");
		((ImU8String)(ref val2)).AppendLiteral("s slices");
		ImGui.TextColored(ref Theme.TextDim, val2);
		ImGui.Spacing();
		DrawBurstChart(peak);
	}

	private void DrawBurstChart(float peak)
	{
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_0259: Unknown result type (might be due to invalid IL or missing references)
		//IL_0270: Unknown result type (might be due to invalid IL or missing references)
		//IL_0275: Unknown result type (might be due to invalid IL or missing references)
		//IL_031b: Unknown result type (might be due to invalid IL or missing references)
		if (result == null || peak <= 0f)
		{
			return;
		}
		Vector2 size = new Vector2(ImGui.GetContentRegionAvail().X, MathF.Max(120f, ImGui.GetContentRegionAvail().Y - 12f));
		Vector2 origin = ImGui.GetCursorScreenPos();
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		((ImDrawListPtr)(ref drawList)).AddRectFilled(origin, origin + size, ImGui.GetColorU32(Theme.Tinted(0.03f)), 6f);
		float top = peak * 1.1f;
		float barWidth = size.X / (float)buckets.Length;
		double perMinute = 6.0;
		for (int minute = 1; (double)minute * perMinute < (double)buckets.Length; minute++)
		{
			float x = origin.X + (float)((double)minute * perMinute) * barWidth;
			((ImDrawListPtr)(ref drawList)).AddLine(new Vector2(x, origin.Y), new Vector2(x, origin.Y + size.Y), ImGui.GetColorU32(new Vector4(1f, 1f, 1f, 0.06f)));
		}
		for (int i = 0; i < buckets.Length; i++)
		{
			float height = size.Y * (buckets[i] / top);
			Vector2 min = new Vector2(origin.X + (float)i * barWidth, origin.Y + size.Y - height);
			Vector2 max = new Vector2(min.X + MathF.Max(1f, barWidth - 1f), origin.Y + size.Y);
			Vector4 color = (((double)buckets[i] > result.Dps) ? Theme.Accent : new Vector4(Theme.Accent.X, Theme.Accent.Y, Theme.Accent.Z, 0.45f));
			((ImDrawListPtr)(ref drawList)).AddRectFilled(min, max, ImGui.GetColorU32(color), 1.5f);
		}
		float averageY = origin.Y + size.Y - size.Y * ((float)result.Dps / top);
		((ImDrawListPtr)(ref drawList)).AddLine(new Vector2(origin.X, averageY), new Vector2(origin.X + size.X, averageY), ImGui.GetColorU32(new Vector4(1f, 1f, 1f, 0.35f)));
		ImGui.InvisibleButton(ImU8String.op_Implicit("##burstchart"), size, (ImGuiButtonFlags)0);
		if (ImGui.IsItemHovered())
		{
			ImGuiIOPtr iO = ImGui.GetIO();
			int index = (int)((((ImGuiIOPtr)(ref iO)).MousePos.X - origin.X) / barWidth);
			if (index >= 0 && index < buckets.Length)
			{
				double from = (double)index * 10.0;
				ImU8String tooltip = default(ImU8String);
				((ImU8String)(ref tooltip))._002Ector(8, 3);
				((ImU8String)(ref tooltip)).AppendFormatted<string>(PotionTimings.Format(from));
				((ImU8String)(ref tooltip)).AppendLiteral(" - ");
				((ImU8String)(ref tooltip)).AppendFormatted<string>(PotionTimings.Format(from + 10.0));
				((ImU8String)(ref tooltip)).AppendLiteral("\n");
				((ImU8String)(ref tooltip)).AppendFormatted<float>(buckets[index], "N0");
				((ImU8String)(ref tooltip)).AppendLiteral(" DPS");
				ImGui.SetTooltip(tooltip);
			}
		}
	}

	private void DrawCompareTab()
	{
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_015c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0161: Unknown result type (might be due to invalid IL or missing references)
		//IL_0171: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_020b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0234: Unknown result type (might be due to invalid IL or missing references)
		//IL_0286: Unknown result type (might be due to invalid IL or missing references)
		//IL_029a: Unknown result type (might be due to invalid IL or missing references)
		IJobSim job;
		FoodDef food;
		if (Config.HasBaseline)
		{
			StatPreset baseline = Config.BaselineStats;
			if (baseline != null)
			{
				ImGui.Spacing();
				job = JobRegistry.ForOrDefault(Config.SelectedJobId).CreateSim();
				food = GameData.FoodById(Config.FoodItemId);
				PlayerStats fromStats = ToStats(baseline);
				PlayerStats stats = ToStats(Config.Stats);
				AutoCritProfile compareProfile = JobRegistry.AutoCritProfileFor(Config.SelectedJobId);
				double fromIndex = MeldOptimiser.DamageIndex(fromStats, compareProfile);
				double toIndex = MeldOptimiser.DamageIndex(stats, compareProfile);
				double change = ((fromIndex > 0.0) ? (toIndex / fromIndex - 1.0) : 0.0);
				Vector4 colour = ((change > 0.0001) ? Theme.Accent : ((change < -0.0001) ? Theme.Warning : Theme.TextDim));
				string verdict = ((change > 0.0001) ? "better than your gear" : ((change < -0.0001) ? "WORSE than your gear" : "the same as your gear"));
				using (plugin.Fonts.Numeric.PushSafe())
				{
					ImU8String val = new ImU8String(0, 1);
					((ImU8String)(ref val)).AppendFormatted<double>(change, "+0.00%;-0.00%;0.00%");
					ImGui.TextColored(ref colour, val);
				}
				ImGui.SameLine();
				ImGui.AlignTextToFramePadding();
				ImU8String val2 = default(ImU8String);
				((ImU8String)(ref val2))._002Ector(17, 1);
				((ImU8String)(ref val2)).AppendLiteral("expected damage, ");
				((ImU8String)(ref val2)).AppendFormatted<string>(verdict);
				ImGui.TextColored(ref Theme.TextDim, val2);
				ImGui.Spacing();
				ImU8String val3 = default(ImU8String);
				((ImU8String)(ref val3))._002Ector(23, 2);
				((ImU8String)(ref val3)).AppendLiteral("Baseline: ");
				((ImU8String)(ref val3)).AppendFormatted<string>(baseline.Name);
				((ImU8String)(ref val3)).AppendLiteral("    Current: ");
				((ImU8String)(ref val3)).AppendFormatted<string>(Config.Stats.Name);
				ImGui.TextColored(ref Theme.TextDim, val3);
				if (Config.ModelError.Count > 0)
				{
					ImGui.Spacing();
					ImGui.TextColored(ref Theme.Warning, ImU8String.op_Implicit("Model check failed - rebuilding your own gear doesn't match your character sheet:"));
					ImGui.TextColored(ref Theme.Warning, ImU8String.op_Implicit("   " + string.Join(", ", Config.ModelError.Select<KeyValuePair<string, int>, string>((KeyValuePair<string, int> kv) => $"{kv.Key} {kv.Value:+#;-#}"))));
					ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("   Substat caps are the usual cause. Until this reads zero, treat built sets as approximate."));
				}
				ImGui.Spacing();
				DrawStatComparison(baseline);
				ImGui.Spacing();
				DrawSlotComparison();
				return;
			}
		}
		ImGui.Spacing();
		ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("Press \"My Gear\" first - that becomes the baseline everything is compared against."));
		PlayerStats ToStats(StatPreset preset)
		{
			return preset.ToPlayerStats(job, Config.PartyBonus, food, Config.Potion);
		}
	}

	private void DrawStatComparison(StatPreset baseline)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0105: Unknown result type (might be due to invalid IL or missing references)
		//IL_010a: Unknown result type (might be due to invalid IL or missing references)
		//IL_011f: Unknown result type (might be due to invalid IL or missing references)
		//IL_013f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0167: Unknown result type (might be due to invalid IL or missing references)
		//IL_016c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0181: Unknown result type (might be due to invalid IL or missing references)
		int tableStyle = Theme.PushTableStyle();
		if (!ImGui.BeginTable(ImU8String.op_Implicit("##statdiff"), 4, (ImGuiTableFlags)24768, default(Vector2), 0f))
		{
			Theme.PopTableStyle(tableStyle);
			return;
		}
		ImGui.TableSetupColumn(ImU8String.op_Implicit("Stat"), (ImGuiTableColumnFlags)4, 1.6f, 0u);
		ImGui.TableSetupColumn(ImU8String.op_Implicit("Your Gear"), (ImGuiTableColumnFlags)4, 1f, 0u);
		ImGui.TableSetupColumn(ImU8String.op_Implicit("This Set"), (ImGuiTableColumnFlags)4, 1f, 0u);
		ImGui.TableSetupColumn(ImU8String.op_Implicit("Change"), (ImGuiTableColumnFlags)4, 1f, 0u);
		ImGui.TableHeadersRow();
		foreach (StatDiff stat in GearDiff.CompareStats(baseline, Config.Stats))
		{
			ImGui.TableNextRow();
			ImGui.TableNextColumn();
			ImGui.TextUnformatted(ImU8String.op_Implicit(stat.Name));
			ImGui.TableNextColumn();
			ImU8String val = new ImU8String(0, 1);
			((ImU8String)(ref val)).AppendFormatted<int>(stat.From, "N0");
			ImGui.TextColored(ref Theme.TextDim, val);
			ImGui.TableNextColumn();
			ImU8String val2 = new ImU8String(0, 1);
			((ImU8String)(ref val2)).AppendFormatted<int>(stat.To, "N0");
			ImGui.TextUnformatted(val2);
			ImGui.TableNextColumn();
			if (stat.Delta == 0)
			{
				ImGui.TextColored(ref Theme.TextDisabled, ImU8String.op_Implicit("-"));
				continue;
			}
			Vector4 vector = ((stat.Delta > 0) ? Theme.Accent : Theme.Warning);
			ImU8String val3 = new ImU8String(0, 1);
			((ImU8String)(ref val3)).AppendFormatted<int>(stat.Delta, "+#,##0;-#,##0");
			ImGui.TextColored(ref vector, val3);
		}
		ImGui.EndTable();
		Theme.PopTableStyle(tableStyle);
	}

	private void DrawSlotComparison()
	{
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		//IL_0122: Unknown result type (might be due to invalid IL or missing references)
		//IL_0138: Unknown result type (might be due to invalid IL or missing references)
		//IL_014e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0191: Unknown result type (might be due to invalid IL or missing references)
		List<SlotDiff> changed = (from d in GearDiff.Compare(Config.BaselineGear, Config.BaselineMateria, Config.GearSelection, Config.MateriaSelection, RelicSubstats(Config.BaselineRelicStats), CurrentRelicSubstats())
			where d.AnyChange
			select d).ToList();
		if (changed.Count == 0)
		{
			ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("No gear or materia differences."));
			return;
		}
		ImU8String val = default(ImU8String);
		((ImU8String)(ref val))._002Ector(19, 1);
		((ImU8String)(ref val)).AppendFormatted<int>(changed.Count);
		((ImU8String)(ref val)).AppendLiteral(" slot(s) to change:");
		ImGui.TextColored(ref Theme.TextDim, val);
		ImGui.Spacing();
		int tableStyle = Theme.PushTableStyle();
		float height = Math.Max(ImGui.GetContentRegionAvail().Y - 8f, ImGui.GetFrameHeight() * 3f);
		if (!ImGui.BeginTable(ImU8String.op_Implicit("##slotdiff"), 3, (ImGuiTableFlags)33579200, new Vector2(0f, height), 0f))
		{
			Theme.PopTableStyle(tableStyle);
			return;
		}
		ImGui.TableSetupScrollFreeze(0, 1);
		ImGui.TableSetupColumn(ImU8String.op_Implicit("Slot"), (ImGuiTableColumnFlags)4, 0.9f, 0u);
		ImGui.TableSetupColumn(ImU8String.op_Implicit("Your Gear"), (ImGuiTableColumnFlags)4, 2f, 0u);
		ImGui.TableSetupColumn(ImU8String.op_Implicit("Change To"), (ImGuiTableColumnFlags)4, 2f, 0u);
		ImGui.TableHeadersRow();
		foreach (SlotDiff diff in changed)
		{
			ImGui.TableNextRow();
			ImGui.TableNextColumn();
			ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit(diff.Slot));
			ImGui.TableNextColumn();
			DrawDiffSide(diff.From, diff.FromMelds, diff.FromRelic, Theme.TextDim);
			ImGui.TableNextColumn();
			DrawDiffSide(diff.To, diff.ToMelds, diff.ToRelic, diff.ItemChanged ? Theme.Accent : Theme.Text);
		}
		ImGui.EndTable();
		Theme.PopTableStyle(tableStyle);
	}

	private static void DrawDiffSide(GearPiece? piece, string melds, string relic, Vector4 colour)
	{
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		IDalamudTextureWrap icon = GameData.Icon(piece?.IconId ?? 0);
		if (icon != null)
		{
			ImGui.Image(icon.Handle, new Vector2(22f, 22f));
		}
		else
		{
			ImGui.Dummy(new Vector2(22f, 22f));
		}
		ImGui.SameLine();
		ImGui.BeginGroup();
		ImGui.TextColored(ref colour, ImU8String.op_Implicit(piece?.Name ?? "-"));
		ImGui.TextColored(ref Theme.TextDisabled, ImU8String.op_Implicit(string.IsNullOrEmpty(melds) ? "no materia" : melds));
		if (!string.IsNullOrEmpty(relic))
		{
			ImGui.TextColored(ref Theme.TextDisabled, ImU8String.op_Implicit(relic));
		}
		ImGui.EndGroup();
	}

	private static void LogRelicSources(IReadOnlyDictionary<SubStat, int> direct, IReadOnlyDictionary<SubStat, int> inferred)
	{
		if (direct.Count == 0)
		{
			Plugin.Log.Information("EchoSim: relic read directly reported nothing; using inference - " + Describe(inferred) + ".", Array.Empty<object>());
			return;
		}
		if (direct.Count == inferred.Count && direct.All((KeyValuePair<SubStat, int> kv) => inferred.TryGetValue(kv.Key, out var value) && value == kv.Value))
		{
			Plugin.Log.Information("EchoSim: relic read directly - " + Describe(direct) + " (inference agrees).", Array.Empty<object>());
			return;
		}
		Plugin.Log.Warning($"EchoSim: relic readings disagree. Direct: {Describe(direct)}. Inferred: {Describe(inferred)}. " + "Using the direct read - check the gear model line below, which compares the total against the character sheet.", Array.Empty<object>());
		static string Describe(IReadOnlyDictionary<SubStat, int> values)
		{
			if (values.Count != 0)
			{
				return string.Join(", ", from kv in values
					orderby kv.Key
					select $"{kv.Key} +{kv.Value}");
			}
			return "nothing";
		}
	}

	private static Dictionary<SubStat, int>? RelicSubstats(IReadOnlyDictionary<string, int> stored)
	{
		if (stored.Count == 0)
		{
			return null;
		}
		Dictionary<SubStat, int> result = new Dictionary<SubStat, int>();
		foreach (var (name, value) in stored)
		{
			if (SubStats.TryParse(name, out var stat))
			{
				result[stat] = value;
			}
		}
		return result;
	}

	private Dictionary<SubStat, int>? CurrentRelicSubstats()
	{
		if (Config.InferredRelicStats.Count > 0)
		{
			return RelicSubstats(Config.InferredRelicStats);
		}
		if (!Config.Relic.AnySet)
		{
			return null;
		}
		Dictionary<SubStat, int> result = new Dictionary<SubStat, int>();
		foreach (var item in Config.Relic.Entries())
		{
			SubStat stat = item.Stat;
			int value = item.Value;
			result[stat] = result.GetValueOrDefault(stat) + value;
		}
		return result;
	}

	private void DrawOpenerTab()
	{
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0108: Unknown result type (might be due to invalid IL or missing references)
		//IL_0328: Unknown result type (might be due to invalid IL or missing references)
		//IL_0214: Unknown result type (might be due to invalid IL or missing references)
		//IL_0237: Unknown result type (might be due to invalid IL or missing references)
		//IL_029d: Unknown result type (might be due to invalid IL or missing references)
		//IL_02fc: Unknown result type (might be due to invalid IL or missing references)
		ImGui.Spacing();
		ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("The standard 7.55 opener. Off-GCDs are indented under the GCD they weave into."));
		ImGui.Spacing();
		ImGui.BeginChild(ImU8String.op_Implicit("##openerscroll"), new Vector2(0f, ImGui.GetContentRegionAvail().Y - 4f), false, (ImGuiWindowFlags)0);
		(string Timing, string Action, string Why)[] prePullSteps = JobRegistry.ForOrDefault(Config.SelectedJobId).PrePullSteps;
		if (prePullSteps.Length != 0)
		{
			SectionHeader("PRE-PULL");
		}
		(string, string, string)[] array = prePullSteps;
		ImU8String val = default(ImU8String);
		for (int i = 0; i < array.Length; i++)
		{
			(string, string, string) tuple = array[i];
			string timing = tuple.Item1;
			string action = tuple.Item2;
			string why = tuple.Item3;
			Vector4 accent = Theme.Accent;
			((ImU8String)(ref val))._002Ector(0, 1);
			((ImU8String)(ref val)).AppendFormatted<string>(timing, 5);
			ImGui.TextColored(ref accent, val);
			ImGui.SameLine(64f);
			ImGui.TextColored(ref Theme.Text, ImU8String.op_Implicit(action));
			ImGui.Dummy(new Vector2(64f, 0f));
			ImGui.SameLine();
			ImGui.PushTextWrapPos(ImGui.GetContentRegionAvail().X - 12f);
			ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit(why));
			ImGui.PopTextWrapPos();
			ImGui.Spacing();
		}
		SectionHeader("OPENER");
		List<TimelineEntry> timeline = result?.Timeline;
		IReadOnlyList<string> steps = JobRegistry.ForOrDefault(Config.SelectedJobId).OpenerSteps;
		int gcdNumber = 0;
		ImU8String val2 = default(ImU8String);
		for (int j = 0; j < steps.Count; j++)
		{
			string name = steps[j];
			ActionDef def;
			bool isGcd = (JobRegistry.ForOrDefault(Config.SelectedJobId).CreateSim().Actions.TryGetValue(name, out def) ? def : null)?.IsGcd ?? false;
			if (isGcd)
			{
				gcdNumber++;
			}
			if (!isGcd)
			{
				ImGui.Dummy(new Vector2(30f, 0f));
				ImGui.SameLine(0f, 0f);
			}
			ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit(isGcd ? $"{gcdNumber,2}." : "  "));
			ImGui.SameLine();
			IDalamudTextureWrap icon = GameData.Icon(GameData.ActionIcon(name));
			if (icon != null)
			{
				ImGui.Image(icon.Handle, new Vector2(26f, 26f));
			}
			else
			{
				ImGui.Dummy(new Vector2(26f, 26f));
			}
			ImGui.SameLine();
			ImGui.SetCursorPosY(ImGui.GetCursorPosY() + (26f - ImGui.GetTextLineHeight()) / 2f);
			Vector4 accent = (isGcd ? Theme.Text : Theme.TextDim);
			ImGui.TextColored(ref accent, ImU8String.op_Implicit(name));
			if (timeline != null && j < timeline.Count)
			{
				ImGui.SameLine();
				((ImU8String)(ref val2))._002Ector(4, 1);
				((ImU8String)(ref val2)).AppendLiteral("   ");
				((ImU8String)(ref val2)).AppendFormatted<double>(timeline[j].Time, "F2");
				((ImU8String)(ref val2)).AppendLiteral("s");
				ImGui.TextColored(ref Theme.TextDisabled, val2);
			}
		}
		if (timeline == null)
		{
			ImGui.Spacing();
			ImGui.TextColored(ref Theme.TextDisabled, ImU8String.op_Implicit("Run a simulation to see the timings for your own GCD."));
		}
		ImGui.EndChild();
	}

	private static Dictionary<int, FightLabel> BuildFightLabels(LogReportInfo report)
	{
		Dictionary<int, FightLabel> labels = new Dictionary<int, FightLabel>();
		foreach (IGrouping<(string, string), LogFightSummary> item in from f in report.Fights
			group f by (Name: f.Name, Difficulty: f.Difficulty))
		{
			List<LogFightSummary> pulls = item.OrderBy((LogFightSummary f) => f.StartTime).ToList();
			int kills = pulls.Count((LogFightSummary f) => f.Kill);
			int killIndex = 0;
			for (int i = 0; i < pulls.Count; i++)
			{
				LogFightSummary fight = pulls[i];
				if (fight.Kill)
				{
					killIndex++;
				}
				object obj;
				if (!fight.Kill)
				{
					double? bossPercentage = fight.BossPercentage;
					if (bossPercentage.HasValue)
					{
						double percent = bossPercentage.GetValueOrDefault();
						obj = $"wipe at {percent:F1}%";
					}
					else
					{
						obj = "wipe";
					}
				}
				else
				{
					obj = ((kills > 1) ? $"kill {killIndex} of {kills}" : "kill");
				}
				string outcome = (string)obj;
				string prefix = ((pulls.Count > 1) ? $"Pull {i + 1}  -  " : string.Empty);
				string name = $"{prefix}{fight.Name} ({fight.Difficulty}) - {outcome}";
				labels[fight.Id] = new FightLabel(name, name + "  [" + Clock(fight.Duration) + "]");
			}
		}
		return labels;
	}

	private FightLabel LabelFor(LogFightSummary fight)
	{
		if (!fightLabels.TryGetValue(fight.Id, out var label))
		{
			return new FightLabel(fight.Name, fight.Name);
		}
		return label;
	}

	private static string Clock(double seconds)
	{
		int whole = (int)Math.Max(0.0, seconds);
		return $"{whole / 60}:{whole % 60:00}";
	}

	private static string JobDisplayName(string logJobName)
	{
		return JobRegistry.ByName(logJobName)?.Name ?? logJobName;
	}

	private void DrawAnalysisTab()
	{
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		//IL_0116: Unknown result type (might be due to invalid IL or missing references)
		ImGui.Spacing();
		ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("Paste an FFLogs report link or code. Public reports only."));
		ImGui.Spacing();
		string loadLabel = (logBusy ? "Loading..." : "Load Report");
		Vector2 loadSize = EchoButton.Measure(loadLabel, (FontAwesomeIcon)62337, new Vector2(140f, 26f));
		float x = loadSize.X;
		ImGuiStylePtr style = ImGui.GetStyle();
		ImGui.SetNextItemWidth(0f - (x + ((ImGuiStylePtr)(ref style)).ItemSpacing.X));
		string pasted = logInput;
		if (ImGui.InputTextWithHint(ImU8String.op_Implicit("##logurl"), ImU8String.op_Implicit("https://www.fflogs.com/reports/..."), ref pasted, 200, (ImGuiInputTextFlags)0, (ImGuiInputTextCallbackDelegate)null))
		{
			logInput = pasted;
		}
		ImGui.SameLine();
		Vector2 size = loadSize;
		FontAwesomeIcon? icon = (FontAwesomeIcon)62337;
		IFontHandle icon2 = plugin.Fonts.Icon;
		bool enabled = !logBusy;
		if (EchoButton.Draw("##fetchlog", loadLabel, size, null, icon2, icon, selected: false, enabled))
		{
			LoadReport();
		}
		if (!string.IsNullOrEmpty(logStatus))
		{
			ImGui.Spacing();
			ImGui.TextColored(ref logStatusColor, ImU8String.op_Implicit(logStatus));
		}
		if (loadedReport != null)
		{
			ImGui.Spacing();
			ImGui.Separator();
			ImGui.Spacing();
			DrawFightPicker();
		}
		if (analysedFight != null)
		{
			ImGui.Spacing();
			ImGui.Separator();
			DrawFindings();
		}
	}

	private void DrawFightPicker()
	{
		LogReportInfo report = loadedReport;
		FieldLabel("Fight");
		LogFightSummary fight = report.Fights.FirstOrDefault((LogFightSummary f) => f.Id == selectedFightId);
		string fightLabel = ((fight == null) ? "Choose a fight" : LabelFor(fight).Short);
		if (EchoCombo.Begin("##fightpick", fightLabel, UiHelpers.S(380f)))
		{
			foreach (LogFightSummary option in report.Fights.OrderByDescending((LogFightSummary f) => f.StartTime))
			{
				if (EchoCombo.Item(LabelFor(option).Full, option.Id == selectedFightId))
				{
					selectedFightId = option.Id;
					selectedPlayerId = GuessPlayer(option);
					analysedFight = null;
				}
			}
			EchoCombo.End();
		}
		if (fight == null)
		{
			return;
		}
		FieldLabel("Player");
		LogPlayer player = fight.Players.FirstOrDefault((LogPlayer p) => p.Id == selectedPlayerId);
		if (EchoCombo.Begin("##playerpick", (player == null) ? "Choose a player" : (player.Name + " (" + JobDisplayName(player.Job) + ")"), UiHelpers.S(380f)))
		{
			foreach (LogPlayer option2 in from p in fight.Players
				orderby JobDisplayName(p.Job), p.Name
				select p)
			{
				if (EchoCombo.Item(option2.Name + " (" + JobDisplayName(option2.Job) + ")", option2.Id == selectedPlayerId))
				{
					selectedPlayerId = option2.Id;
					analysedFight = null;
				}
			}
			EchoCombo.End();
		}
		ImGui.Spacing();
		FieldLabel(string.Empty);
		string label = (logBusy ? "Working..." : "Analyse Fight");
		Vector2 size = new Vector2(160f, 28f);
		FontAwesomeIcon? icon = (FontAwesomeIcon)61442;
		IFontHandle icon2 = plugin.Fonts.Icon;
		bool enabled = !logBusy && selectedPlayerId >= 0;
		if (EchoButton.Draw("##analyse", label, size, null, icon2, icon, selected: false, enabled))
		{
			AnalyseFight();
		}
	}

	private int GuessPlayer(LogFightSummary fight)
	{
		IPlayerCharacter localPlayer = Plugin.ObjectTable.LocalPlayer;
		string me = ((localPlayer != null) ? ((IGameObject)localPlayer).Name.TextValue : null);
		if (!string.IsNullOrEmpty(me))
		{
			LogPlayer mine = fight.Players.FirstOrDefault((LogPlayer p) => string.Equals(p.Name, me, StringComparison.OrdinalIgnoreCase));
			if (mine != null)
			{
				return mine.Id;
			}
		}
		JobDefinition selected = JobRegistry.For(Config.SelectedJobId);
		if ((object)selected != null)
		{
			LogPlayer match = fight.Players.FirstOrDefault((LogPlayer p) => JobRegistry.ByName(p.Job)?.ClassJobId == selected.ClassJobId);
			if (match != null)
			{
				return match.Id;
			}
		}
		return fight.Players.FirstOrDefault((LogPlayer p) => (object)JobRegistry.ByName(p.Job) != null)?.Id ?? (-1);
	}

	private static void TextWrappedColored(Vector4 colour, string text)
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		ImGui.PushStyleColor((ImGuiCol)0, colour);
		ImGui.TextWrapped(ImU8String.op_Implicit(text));
		ImGui.PopStyleColor();
	}

	private void DrawParse()
	{
		//IL_01b0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_021c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0221: Unknown result type (might be due to invalid IL or missing references)
		//IL_0249: Unknown result type (might be due to invalid IL or missing references)
		//IL_024e: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_030e: Unknown result type (might be due to invalid IL or missing references)
		//IL_037e: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_03f7: Unknown result type (might be due to invalid IL or missing references)
		double? num = analysedParse;
		if (!num.HasValue)
		{
			return;
		}
		double percent = num.GetValueOrDefault();
		(double, string, byte, byte, byte) band = ParseBands.For(percent);
		Vector4 baseColour = new Vector4((float)(int)band.Item3 / 255f, (float)(int)band.Item4 / 255f, (float)(int)band.Item5 / 255f, 1f);
		float time = (float)ImGui.GetTime();
		float age = time - parseShownAt;
		double shown = ((age < 0.6f) ? (percent * (double)(age / 0.6f)) : percent);
		Vector4 colour = baseColour;
		float scale = 1f;
		if (percent >= 95.0)
		{
			float speed = ((percent >= 100.0) ? 3.4f : ((percent >= 99.0) ? 2.8f : 2.2f));
			float pulse = (MathF.Sin(time * speed) + 1f) * 0.5f;
			float lift = ((percent >= 100.0) ? 0.35f : ((percent >= 99.0) ? 0.25f : 0.18f));
			colour = new Vector4(Math.Min(1f, baseColour.X + pulse * lift), Math.Min(1f, baseColour.Y + pulse * lift), Math.Min(1f, baseColour.Z + pulse * lift), 1f);
			if (percent >= 100.0)
			{
				scale = 1f + pulse * 0.04f;
			}
		}
		string label = ((age < 0.6f) ? $"{shown:F0}" : Ordinal((int)percent));
		float fontSize = 42f * scale;
		ImFontPtr font = ImGui.GetFont();
		Vector2 numberSize;
		Vector2 restingSize;
		using (plugin.Fonts.Display.PushSafe())
		{
			font = ImGui.GetFont();
			Vector2 vector = ImGui.CalcTextSize(ImU8String.op_Implicit(label), false, -1f);
			numberSize = vector * (fontSize / 52f);
			restingSize = vector * (21f / 26f);
		}
		float num2 = ImGui.GetTextLineHeight() * 2f;
		ImGuiStylePtr style = ImGui.GetStyle();
		float captionHeight = num2 + ((ImGuiStylePtr)(ref style)).ItemSpacing.Y;
		float rowHeight = MathF.Max(restingSize.Y, captionHeight);
		Vector2 origin = ImGui.GetCursorScreenPos();
		ImDrawListPtr draw = ImGui.GetWindowDrawList();
		ImGui.BeginGroup();
		Vector2 pos = new Vector2(origin.X + (restingSize.X - numberSize.X) * 0.5f, origin.Y + (rowHeight - numberSize.Y) * 0.5f);
		if (percent >= 95.0)
		{
			Vector4 vector2 = colour;
			vector2.W = 0.25f;
			Vector4 glow = vector2;
			Vector2[] glowOffsets = GlowOffsets;
			foreach (Vector2 offset in glowOffsets)
			{
				((ImDrawListPtr)(ref draw)).AddText(font, fontSize, pos + offset, ImGui.ColorConvertFloat4ToU32(glow), ImU8String.op_Implicit(label), 0f);
			}
		}
		((ImDrawListPtr)(ref draw)).AddText(font, fontSize, pos, ImGui.ColorConvertFloat4ToU32(colour), ImU8String.op_Implicit(label), 0f);
		ImGui.Dummy(new Vector2(restingSize.X, rowHeight));
		ImGui.SameLine(0f, 12f);
		ImGui.SetCursorPosY(ImGui.GetCursorPosY() + (rowHeight - captionHeight) * 0.5f);
		ImGui.BeginGroup();
		ImU8String val = default(ImU8String);
		((ImU8String)(ref val))._002Ector(6, 1);
		((ImU8String)(ref val)).AppendFormatted<string>(band.Item2);
		((ImU8String)(ref val)).AppendLiteral(" parse");
		ImGui.TextColored(ref colour, val);
		num = analysedRankedDps;
		object obj;
		if (num.HasValue)
		{
			double rdps = num.GetValueOrDefault();
			obj = $"{rdps:N0} rDPS";
		}
		else
		{
			obj = "ranked damage";
		}
		ImGui.TextColored(ref Theme.TextDisabled, ImU8String.op_Implicit((string)obj));
		ImGui.EndGroup();
		ImGui.EndGroup();
		if (ImGui.IsItemHovered())
		{
			ImGui.SetTooltip(ImU8String.op_Implicit("Your FFLogs percentile for this fight - the share of logged parses on this job and\nencounter that you beat. It's based on rDPS, which credits the damage your buffs\ngave the party and removes what theirs gave you."));
		}
		ImGui.Spacing();
	}

	private static string Ordinal(int value)
	{
		int num = value % 100;
		string text = ((num < 11 || num > 13) ? ((value % 10) switch
		{
			1 => "st", 
			2 => "nd", 
			3 => "rd", 
			_ => "th", 
		}) : "th");
		string suffix = text;
		return $"{value}{suffix}";
	}

	private void DrawFindings()
	{
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_02e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_032f: Unknown result type (might be due to invalid IL or missing references)
		//IL_044f: Unknown result type (might be due to invalid IL or missing references)
		//IL_046d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0472: Unknown result type (might be due to invalid IL or missing references)
		//IL_04ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_04e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_04e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0500: Unknown result type (might be due to invalid IL or missing references)
		//IL_0519: Unknown result type (might be due to invalid IL or missing references)
		CombatTimeline fight = analysedFight;
		ImGui.Spacing();
		DrawParse();
		ImU8String val = default(ImU8String);
		((ImU8String)(ref val))._002Ector(42, 4);
		((ImU8String)(ref val)).AppendFormatted<string>(fight.Source);
		((ImU8String)(ref val)).AppendLiteral("   -   ");
		((ImU8String)(ref val)).AppendFormatted<string>(Clock(fight.Duration));
		((ImU8String)(ref val)).AppendLiteral(" ");
		((ImU8String)(ref val)).AppendLiteral("(");
		((ImU8String)(ref val)).AppendFormatted<double>(fight.UptimeSeconds, "F0");
		((ImU8String)(ref val)).AppendLiteral("s on target, ");
		((ImU8String)(ref val)).AppendFormatted<int>(fight.Downtime.Count);
		((ImU8String)(ref val)).AppendLiteral(" downtime window(s))");
		ImGui.TextColored(ref Theme.TextDim, val);
		if (fight.Downtime.Count > 0)
		{
			TextWrappedColored(Theme.TextDisabled, "Downtime is when nothing at all could be damaged, so it's an estimate. Fighting adds isn't downtime - that damage counts toward your parse. Anything it covers isn't counted against you.");
		}
		if (analysisUnmapped.Count > 0)
		{
			TextWrappedColored(Theme.TextDisabled, $"Skipped {analysisUnmapped.Count} unrecognised action(s), usually items: " + string.Join(", ", analysisUnmapped.Take(6)) + ((analysisUnmapped.Count > 6) ? ", ..." : string.Empty));
		}
		ImGui.Spacing();
		if ((object)analysedJob == null)
		{
			ImGui.Spacing();
			TextWrappedColored(Theme.Warning, "That player was " + JobDisplayName(fight.JobName) + ", which EchoSim has no simulation for yet. The parse above is still theirs - it comes from FFLogs rather than from here - but there's no modelled rotation to measure their cooldowns against.");
			return;
		}
		if (analysedJob.ClassJobId != Config.SelectedJobId)
		{
			TextWrappedColored(Theme.TextDisabled, "Paced against " + analysedJob.Name + "'s rotation on reference gear, since that's the job they played rather than the one EchoSim is set to. Switch to it on the job bar to use your own gear instead.");
		}
		else if (analysisOnReferenceGear)
		{
			TextWrappedColored(Theme.TextDisabled, "Paced against reference gear, because there's no gear set up on the Setup tab yet. Fill that in to have these measured against your own stats - it changes both the GCD the pacing assumes and what a point of potency is worth in damage.");
		}
		if (analysisFindings.Count == 0)
		{
			Vector4 accent = Theme.Accent;
			ImGui.TextColored(ref accent, ImU8String.op_Implicit("Nothing worth flagging - that's a clean parse."));
			return;
		}
		double damagePerPotency = EstimateDamagePerPotency(analysisReference ?? result);
		double total = analysisFindings.Sum((AnalysisFinding f) => f.PotencyLost);
		ImGui.TextColored(ref Theme.Text, ImU8String.op_Implicit((damagePerPotency > 0.0) ? $"About {total:N0} potency lost, roughly {total * damagePerPotency / fight.Duration:N0} DPS." : $"About {total:N0} potency lost."));
		if (analysisFindings.Any((AnalysisFinding f) => !f.IsPriced))
		{
			TextWrappedColored(Theme.TextDisabled, "Findings shown without a damage figure are cooldowns that do no damage themselves - buffs and resource tools. They're real losses, but what they're worth lands on other actions or on the rest of the party, so they aren't counted in the total above.");
		}
		ImGui.Spacing();
		ImGui.BeginChild(ImU8String.op_Implicit("##findings"), new Vector2(0f, ImGui.GetContentRegionAvail().Y - 4f), false, (ImGuiWindowFlags)0);
		float wrapAt = ImGui.GetContentRegionAvail().X - 38f;
		foreach (AnalysisFinding finding in analysisFindings)
		{
			string cost = ((!finding.IsPriced) ? $"{finding.UsesMissed} missed" : ((damagePerPotency > 0.0) ? $"~{finding.DpsCost(damagePerPotency, fight.Duration):N0} DPS" : $"~{finding.PotencyLost:N0} potency"));
			float body = ImGui.CalcTextSize(ImU8String.op_Implicit(finding.Explanation), false, wrapAt).Y;
			float num = 12f + ImGui.GetTextLineHeight();
			ImGuiStylePtr style = ImGui.GetStyle();
			float height = num + ((ImGuiStylePtr)(ref style)).ItemSpacing.Y + body + 12f;
			Theme.BeginCard("##finding" + finding.Title, new Vector2(-1f, height), Theme.Warning);
			ImGui.TextColored(ref Theme.Warning, ImU8String.op_Implicit(finding.Title));
			ImGui.SameLine();
			ImU8String val2 = new ImU8String(3, 1);
			((ImU8String)(ref val2)).AppendLiteral("   ");
			((ImU8String)(ref val2)).AppendFormatted<string>(cost);
			ImGui.TextColored(ref Theme.TextDim, val2);
			ImGui.PushTextWrapPos(wrapAt);
			ImGui.TextColored(ref Theme.Text, ImU8String.op_Implicit(finding.Explanation));
			ImGui.PopTextWrapPos();
			Theme.EndCard();
			ImGui.Spacing();
		}
		ImGui.EndChild();
	}

	private static double EstimateDamagePerPotency(SimResult? run)
	{
		if (run == null || run.Timeline.Count == 0)
		{
			return 0.0;
		}
		double totalPotency = run.Damage.Sum((DamageEvent d) => d.Potency);
		if (!(totalPotency > 0.0))
		{
			return 0.0;
		}
		return run.TotalDamage / totalPotency;
	}

	private void LoadReport()
	{
		string code = LogClient.ParseReportCode(logInput);
		if (code == null)
		{
			logStatus = "That doesn't look like an FFLogs report link or code.";
			logStatusColor = Theme.Warning;
			return;
		}
		logBusy = true;
		logStatus = "Fetching report...";
		logStatusColor = Theme.TextDim;
		Task.Run(async delegate
		{
			try
			{
				LogReportInfo report = await LogClient.GetReportAsync(code, CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
				loadedReport = report;
				fightLabels = BuildFightLabels(report);
				selectedFightId = -1;
				selectedPlayerId = -1;
				analysedFight = null;
				logStatus = $"{report.Title} - {report.Fights.Count} fight(s).";
				logStatusColor = Theme.Accent;
			}
			catch (Exception ex)
			{
				loadedReport = null;
				logStatus = ex.Message;
				logStatusColor = Theme.Warning;
			}
			finally
			{
				logBusy = false;
			}
		});
	}

	private PlayerStats AnalysisStats(JobDefinition definition)
	{
		if (definition.ClassJobId == Config.SelectedJobId)
		{
			PlayerStats own = BuildStats();
			if (own.WeaponDamage > 0)
			{
				analysisOnReferenceGear = false;
				return own;
			}
		}
		analysisOnReferenceGear = true;
		return definition.ReferenceGear().ToPlayerStats(definition.CreateSim(), partyBonus: false, FoodDef.None, PotionDef.Grade4);
	}

	private static SimResult? ReferenceRun(JobDefinition definition, PlayerStats stats, double duration)
	{
		try
		{
			return new Simulator().Run(definition.CreateSim(), definition.CreateRotation(Array.Empty<double>()), stats, duration);
		}
		catch (Exception ex)
		{
			Plugin.Log.Warning(ex, "Reference run for the log analysis failed", Array.Empty<object>());
			return null;
		}
	}

	private void AnalyseFight()
	{
		string code = loadedReport?.Code;
		if (code == null)
		{
			return;
		}
		int fightId = selectedFightId;
		int sourceId = selectedPlayerId;
		logBusy = true;
		logStatus = "Fetching fight...";
		logStatusColor = Theme.TextDim;
		Task.Run(async delegate
		{
			_ = 1;
			try
			{
				LogFightDetail detail = await LogClient.GetFightAsync(code, fightId, sourceId, CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
				await Plugin.Framework.RunOnFrameworkThread((Action)delegate
				{
					List<string> unmapped;
					CombatTimeline combatTimeline = LogTimelineBuilder.Build(detail, out unmapped);
					JobDefinition jobDefinition = JobRegistry.ByName(combatTimeline.JobName);
					analysedFight = combatTimeline;
					analysisUnmapped = unmapped;
					analysedJob = jobDefinition;
					PlayerStats playerStats = (((object)jobDefinition == null) ? null : AnalysisStats(jobDefinition));
					analysisReference = (((object)jobDefinition == null || playerStats == null) ? null : ReferenceRun(jobDefinition, playerStats, combatTimeline.Duration));
					analysisFindings = (((object)jobDefinition == null || playerStats == null) ? new List<AnalysisFinding>() : RotationAnalysis.Analyse(combatTimeline, playerStats.Gcd, jobDefinition.CreateSim(), analysisReference, playerStats));
					SimResult simResult = analysisReference ?? result;
					Plugin.Log.Information($"EchoSim: analysis rate - source {((analysisReference != null) ? "reference" : ((simResult != null) ? "breakdown" : "none"))}, {EstimateDamagePerPotency(simResult):F3} dmg/potency over {combatTimeline.Duration:F0}s, {simResult?.Damage.Count ?? 0} damage events, {simResult?.Damage.Sum((DamageEvent x) => x.Potency) ?? 0.0:N0} potency, {simResult?.TotalDamage ?? 0.0:N0} damage.", Array.Empty<object>());
					analysedParse = detail.ParsePercent;
					analysedRankedDps = detail.RankedDps;
					parseShownAt = (float)ImGui.GetTime();
				}).ConfigureAwait(continueOnCapturedContext: false);
				logStatus = "Analysed " + detail.FightName + ".";
				logStatusColor = Theme.Accent;
			}
			catch (Exception ex)
			{
				analysedFight = null;
				logStatus = ex.Message;
				logStatusColor = Theme.Warning;
			}
			finally
			{
				logBusy = false;
			}
		});
	}

	private PlayerStats BuildStats()
	{
		IJobSim job = JobRegistry.ForOrDefault(Config.SelectedJobId).CreateSim();
		return Config.Stats.ToPlayerStats(job, Config.PartyBonus, GameData.FoodById(Config.FoodItemId), Config.Potion);
	}

	private void RunSimulation()
	{
		try
		{
			JobDefinition definition = JobRegistry.ForOrDefault(Config.SelectedJobId);
			IJobSim job = definition.CreateSim();
			PlayerStats stats = BuildStats();
			List<ScheduledBuff> partyBuffs = (Config.UsePartyBuffs ? PartyBuffs.Schedule(Config.PartyJobs, Config.DancePartner, Config.AlignPartyBuffs, Config.FightDuration, Config.CardTarget) : null);
			result = new Simulator().RunBest(job, () => definition.CreateRotation(Config.PotionTimes), stats, Config.FightDuration, partyBuffs, Config.Targets, Config.AssumePositionals ? int.MaxValue : 3);
			buckets = result.DpsBuckets();
			previousFigures = currentFigures;
			currentFigures = new CardFigures(result.Dps, result.TotalDamage, result.GcdCount, result.TotalGcdDelay);
			resultGeneration++;
			GameData.LogMissingIcons(from b in result.Breakdown()
				select b.Name);
			statusMessage = $"Simulated {Config.FightDuration:F0}s, {result.Timeline.Count} actions.";
			statusColor = Theme.Accent;
		}
		catch (Exception ex)
		{
			Plugin.Log.Error(ex, "Simulation failed", Array.Empty<object>());
			statusMessage = "Simulation failed: " + ex.Message;
			statusColor = Theme.Warning;
			result = null;
		}
	}

	private void DrawProfileTab()
	{
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		ImGui.Spacing();
		(string, string)? target = profileTarget ?? LocalCharacter();
		if (target.HasValue)
		{
			(string, string) who = target.GetValueOrDefault();
			string key = who.Item1 + "|" + who.Item2;
			if (key != profileLoadedFor && !profileLoading)
			{
				LoadProfile(who.Item1, who.Item2, key);
			}
			if (profileFromBoard)
			{
				DrawBackToBoard();
			}
			if (profileLoading && profile == null)
			{
				ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("Loading..."));
				return;
			}
			string error = profileError;
			if (error != null)
			{
				ImGui.TextColored(ref Theme.Warning, ImU8String.op_Implicit(error));
				return;
			}
			if (profile == null)
			{
				DrawEmptyProfile(who);
				return;
			}
			DrawProfileHeader(profile);
			ImGui.Spacing();
			ImGui.Spacing();
			Theme.SectionHeader(Seasons.Label(profile.Season));
			ImGui.Spacing();
			DrawProfileScores(profile);
		}
		else
		{
			ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit("Log in to a character to see your profile, or open one from a leaderboard."));
		}
	}

	private void DrawBackToBoard()
	{
		//IL_0074: Unknown result type (might be due to invalid IL or missing references)
		Vector2 size = new Vector2(UiHelpers.S(34f), ImGui.GetFrameHeight());
		FontAwesomeIcon? icon = (FontAwesomeIcon)61536;
		IFontHandle icon2 = plugin.Fonts.Icon;
		if (EchoButton.Draw("##profileback", null, size, null, icon2, icon, selected: false, enabled: true, "Back to the leaderboard"))
		{
			ReturnToBoard();
		}
		ImGui.SameLine(0f, 8f);
		ImGui.AlignTextToFramePadding();
		ImGui.TextColored(ref Theme.TextDisabled, ImU8String.op_Implicit("Leaderboards"));
		ImGui.Spacing();
		ImGui.Separator();
		ImGui.Spacing();
	}

	private void DrawEmptyProfile((string Character, string World) who)
	{
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		LeaderboardProfile obj = new LeaderboardProfile
		{
			Character = who.Character,
			World = who.World
		};
		(string, string)? tuple = profileTarget;
		obj.IsYou = !tuple.HasValue;
		DrawProfileHeader(obj);
		ImGui.Spacing();
		tuple = profileTarget;
		ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit((!tuple.HasValue) ? "No scores yet. Clear one of the ranked fights with sharing on and it'll appear here." : "This player has no ranked scores this season."));
	}

	private void DrawProfileHeader(LeaderboardProfile shown)
	{
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e6: Unknown result type (might be due to invalid IL or missing references)
		float height = PortraitSize + ProfileCardPad * 2f;
		Theme.BeginCard("##profileheader", new Vector2(ImGui.GetContentRegionAvail().X, height));
		DrawPortrait(shown);
		ImGui.SameLine(0f, 14f);
		ImGui.BeginGroup();
		using (plugin.Fonts.Header.PushSafe())
		{
			Vector4 vector = (shown.IsYou ? Theme.Accent : Theme.Text);
			ImGui.TextColored(ref vector, ImU8String.op_Implicit(shown.Character));
		}
		ImGui.TextColored(ref Theme.TextDisabled, ImU8String.op_Implicit(shown.World));
		ImGui.Spacing();
		ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit(JobRegistry.For(Config.SelectedJobId)?.Name ?? string.Empty));
		ImGui.EndGroup();
		Theme.EndCard();
	}

	private void DrawPortrait(LeaderboardProfile shown)
	{
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_0055: Unknown result type (might be due to invalid IL or missing references)
		Vector2 size = new Vector2(PortraitSize, PortraitSize);
		IDalamudTextureWrap texture = Portraits.Get(shown.Character, shown.World);
		if (texture != null)
		{
			ImGui.Image(texture.Handle, size);
			return;
		}
		IDalamudTextureWrap icon = GameData.Icon(62800 + Config.SelectedJobId);
		if (icon == null)
		{
			ImGui.Dummy(size);
		}
		else
		{
			ImGui.Image(icon.Handle, size, Vector2.Zero, Vector2.One, Theme.TextDim);
		}
	}

	private void DrawProfileScores(LeaderboardProfile shown)
	{
		uint jobId = Config.SelectedJobId;
		List<LeaderboardProfileEntry> entries = shown.Entries.Where((LeaderboardProfileEntry e) => e.JobId == jobId).ToList();
		if (entries.Count == 0)
		{
			DrawNoScoresForJob(shown, jobId);
			return;
		}
		List<LeaderboardProfileEntry> podium = entries.Where((LeaderboardProfileEntry e) => e.Verified && e.Rank <= 3).ToList();
		float minWidth = MinFightCardWidth;
		foreach (LeaderboardProfileEntry entry in podium)
		{
			minWidth = Math.Max(minWidth, TitleWidth(entry));
		}
		float available = ImGui.GetContentRegionAvail().X;
		int perRow = Math.Max(1, (int)((available + FightCardGap) / (minWidth + FightCardGap)));
		float width = (available - FightCardGap * (float)(perRow - 1)) / (float)perRow - 1f;
		float height = FightCardHeight(podium.Count > 0);
		for (int i = 0; i < entries.Count; i++)
		{
			if (i % perRow != 0)
			{
				ImGui.SameLine(0f, FightCardGap);
			}
			DrawFightCard(entries[i], width, height, podium.Count > 0, shown.IsYou);
		}
	}

	private static float TitleWidth(LeaderboardProfileEntry entry)
	{
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		return ImGui.CalcTextSize(ImU8String.op_Implicit(PodiumTitles.For(entry.JobId, entry.Rank)), false, -1f).X + ImGui.GetFrameHeight() + PodiumIconGap + ProfileCardPad * 2f;
	}

	private void DrawNoScoresForJob(LeaderboardProfile shown, uint jobId)
	{
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		string job = JobRegistry.For(jobId)?.Name ?? "this job";
		ImGui.TextColored(ref Theme.TextDim, ImU8String.op_Implicit(shown.IsYou ? ("No " + job + " scores this season.") : ("Nothing on " + job + " this season.")));
		List<string> elsewhere = (from id in shown.Entries.Select((LeaderboardProfileEntry e) => e.JobId).Distinct()
			select JobRegistry.For(id)?.Name into name
			where !string.IsNullOrEmpty(name)
			select name).ToList();
		if (elsewhere.Count != 0)
		{
			ImGui.Spacing();
			TextWrappedColored(Theme.TextDisabled, "Scores on " + string.Join(", ", elsewhere) + " - switch job at the top of the window to see them.");
		}
	}

	private void DrawFightCard(LeaderboardProfileEntry entry, float width, float height, bool reserveMedalRow, bool isYou)
	{
		//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f6: Unknown result type (might be due to invalid IL or missing references)
		//IL_010a: Unknown result type (might be due to invalid IL or missing references)
		//IL_017b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0165: Unknown result type (might be due to invalid IL or missing references)
		//IL_01be: Unknown result type (might be due to invalid IL or missing references)
		EncounterDef encounter = Encounters.ByKey(entry.EncounterKey);
		(double, string, byte, byte, byte) band = ParseBands.For(entry.Score);
		Vector4 colour = new Vector4((float)(int)band.Item3 / 255f, (float)(int)band.Item4 / 255f, (float)(int)band.Item5 / 255f, 1f);
		bool podium = entry.Verified && entry.Rank <= 3;
		Theme.BeginCard("##fight" + entry.EncounterKey, new Vector2(width, height), colour, colour);
		ImGui.TextColored(ref Theme.Text, ImU8String.op_Implicit(encounter?.Short ?? entry.EncounterKey));
		if ((object)encounter != null && ImGui.IsItemHovered())
		{
			ImGui.SetTooltip(ImU8String.op_Implicit(encounter.Name));
		}
		if (reserveMedalRow)
		{
			DrawFightMedal(entry, podium);
		}
		using (plugin.Fonts.Numeric.PushSafe())
		{
			ImU8String val = new ImU8String(0, 1);
			((ImU8String)(ref val)).AppendFormatted<double>(entry.Score, "F2");
			ImGui.TextColored(ref colour, val);
		}
		if (entry.Verified)
		{
			ImU8String val2 = default(ImU8String);
			((ImU8String)(ref val2))._002Ector(4, 2);
			((ImU8String)(ref val2)).AppendFormatted<string>(Ordinal(entry.Rank));
			((ImU8String)(ref val2)).AppendLiteral(" of ");
			((ImU8String)(ref val2)).AppendFormatted<int>(entry.TotalEntries, "N0");
			ImGui.TextColored(ref Theme.TextDim, val2);
		}
		else
		{
			ImGui.TextColored(ref Theme.TextDisabled, ImU8String.op_Implicit("unranked"));
			if (isYou)
			{
				ImGui.SameLine(0f, 6f);
				using (plugin.Fonts.Icon.PushSafe())
				{
					ImGui.TextColored(ref Theme.Warning, ImU8String.op_Implicit(FontAwesomeExtensions.ToIconString((FontAwesomeIcon)61546)));
				}
			}
			if (ImGui.IsItemHovered())
			{
				UiHelpers.WrappedTooltip("Not confirmed against an FFLogs report yet, so it isn't on the board.\n\n" + Ordinal(entry.Rank) + " is where this would place once it is.");
			}
		}
		Theme.EndCard();
	}

	private void DrawFightMedal(LeaderboardProfileEntry entry, bool podium)
	{
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		float cursorPosY = ImGui.GetCursorPosY();
		float reserved = ImGui.GetFrameHeight();
		if (podium)
		{
			Vector4 medal = MedalFor(entry.Rank);
			DrawJobMedal(entry.JobId, medal);
			ImGui.SameLine(0f, PodiumIconGap);
			ImGui.AlignTextToFramePadding();
			ImGui.TextColored(ref medal, ImU8String.op_Implicit(PodiumTitles.For(entry.JobId, entry.Rank)));
		}
		ImGui.SetCursorPosY(cursorPosY + reserved);
	}

	private float FightCardHeight(bool withMedalRow)
	{
		//IL_002d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		float numeric;
		using (plugin.Fonts.Numeric.PushSafe())
		{
			numeric = ImGui.GetTextLineHeight();
		}
		float textLineHeight = ImGui.GetTextLineHeight();
		ImGuiStylePtr style = ImGui.GetStyle();
		float spacing = ((ImGuiStylePtr)(ref style)).ItemSpacing.Y;
		float medal = (withMedalRow ? (ImGui.GetFrameHeight() + spacing) : 0f);
		return textLineHeight * 2f + numeric + medal + spacing * 2f + ProfileCardPad * 2f;
	}

	private static (string Character, string World)? LocalCharacter()
	{
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0044: Unknown result type (might be due to invalid IL or missing references)
		IPlayerCharacter player = Plugin.ObjectTable.LocalPlayer;
		if (player == null)
		{
			return null;
		}
		World? valueNullable = player.HomeWorld.ValueNullable;
		object obj;
		if (!valueNullable.HasValue)
		{
			obj = null;
		}
		else
		{
			World valueOrDefault = valueNullable.GetValueOrDefault();
			ReadOnlySeString name = ((World)(ref valueOrDefault)).Name;
			obj = ((ReadOnlySeString)(ref name)).ExtractText();
		}
		string world = (string)obj;
		if (!string.IsNullOrEmpty(world))
		{
			return (((IGameObject)player).Name.TextValue, world);
		}
		return null;
	}

	private void OpenProfile(string character, string world)
	{
		profileTarget = (character, world);
		profileFromBoard = true;
		mainTabs.SetImmediate(8);
	}

	private void ReturnToBoard()
	{
		profileTarget = null;
		profileFromBoard = false;
		mainTabs.SetImmediate(7);
	}

	private void LoadProfile(string character, string world, string key)
	{
		profileLoading = true;
		profileError = null;
		profileLoadedFor = key;
		string ownerKey = plugin.OwnerKey();
		Task.Run(async delegate
		{
			try
			{
				LeaderboardProfile leaderboardProfile = await LeaderboardClient.GetProfileAsync(character, world, ownerKey, CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
				profile = leaderboardProfile;
				profileError = null;
			}
			catch (Exception ex)
			{
				profile = null;
				profileError = ex.Message;
			}
			finally
			{
				profileLoading = false;
			}
		});
	}
}
