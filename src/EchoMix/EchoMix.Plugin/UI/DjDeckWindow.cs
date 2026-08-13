using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Bindings.ImGui;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Interface;
using Dalamud.Interface.ImGuiFileDialog;
using Dalamud.Interface.ManagedFontAtlas;
using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Interface.Windowing;
using EchoMix.Plugin.Audio;
using EchoMix.Plugin.Integrations;
using EchoMix.Plugin.Ipc;
using EchoMix.Plugin.UI.Controls;
using EchoMix.Shared;

namespace EchoMix.Plugin.UI;

public sealed class DjDeckWindow : Window, IDisposable
{
	private enum ViewMode
	{
		Deck,
		Settings,
		Listener,
		Welcome,
		JoinShow,
		BrowseShows,
		DjList,
		DjProfile,
		DjProfileEdit
	}

	private readonly Plugin plugin;

	private readonly PlaylistPanel playlistPanel;

	private readonly TabStrip settingsTabStrip = new TabStrip();

	private readonly TabStrip liveShowsTabStrip = new TabStrip(selfContained: false);

	private readonly FileDialogManager soundPadFileDialogManager = new FileDialogManager();

	private readonly FileDialogManager showImageFileDialogManager = new FileDialogManager();

	private readonly ImageCropDialog imageCropDialog = new ImageCropDialog();

	private float scrollToTopVisibility;

	private bool scrollToTopAnimating;

	private readonly string[] padLabelEditBuffers = Enumerable.Repeat(string.Empty, 8).ToArray();

	private readonly float[] padLoopIntervalBuffers = new float[8];

	private readonly float[] padVolumeBuffers = new float[8];

	private readonly Dictionary<string, float> trackGainEditBuffers = new Dictionary<string, float>();

	private readonly Dictionary<string, float> trackBpmEditBuffers = new Dictionary<string, float>();

	private string? selectedPlaylistName;

	private static readonly string[] ListenerVisualizerStyleNames = new string[7] { "Bars", "Smooth Line", "Filled Area", "Mirrored Bars", "Mirrored Filled Area", "Dots", "Blocks" };

	private const float ViewFadeSeconds = 0.18f;

	private ViewMode currentView;

	private ViewMode? pendingView;

	private float contentAlpha = 1f;

	private ViewMode lastNonSettingsView;

	private ViewMode viewBeforeBrowseShows;

	private ViewMode viewBeforeDjProfileEdit = ViewMode.DjList;

	private bool wasListening;

	private float welcomeViewSeconds;

	private bool hasClearedWelcomeThisSession;

	private string broadcastDjNameBuffer = string.Empty;

	private string broadcastPasswordBuffer = string.Empty;

	private string broadcastHostPasswordBuffer = string.Empty;

	private string broadcastRoomCodeBuffer = string.Empty;

	private string connectRoomCodeBuffer = string.Empty;

	private string connectPasswordBuffer = string.Empty;

	private bool joinShowBlankRoomCodeHint;

	private string publicShowNameBuffer = string.Empty;

	private string venueNameBuffer = string.Empty;

	private string venueDataCenterBuffer = string.Empty;

	private string venueWorldBuffer = string.Empty;

	private string venueHousingAreaBuffer = string.Empty;

	private string venueWardBuffer = string.Empty;

	private string venuePlotBuffer = string.Empty;

	private bool venueIsApartmentBuffer;

	private bool venueSubdivisionBuffer;

	private List<SavedVenueDto>? ownSavedVenuesCache;

	private bool ownSavedVenuesRequestSent;

	private bool ownSavedVenuesDetailRequestSent;

	private IDalamudTextureWrap? showImagePreview;

	private string? showImageError;

	private string? stagedShowImagePath;

	private bool wasBroadcastLiveLastFrame;

	private string? visitError;

	private float browseShowCardHeight = 340f;

	private float measuredBrowseShowCardHeight;

	private string reportShowReasonBuffer = string.Empty;

	private bool reportShowSending;

	private ReportShowResultMessage? reportShowSendResult;

	private string joinPasswordBuffer = string.Empty;

	private string? lastAttemptedJoinRoomCode;

	private readonly object publicShowImageGate = new object();

	private readonly Dictionary<string, IDalamudTextureWrap?> publicShowImageCache = new Dictionary<string, IDalamudTextureWrap>();

	private readonly HashSet<string> publicShowImageLoading = new HashSet<string>();

	private float djListCardHeight = 220f;

	private float measuredDjListCardHeight;

	private readonly object djProfileImageGate = new object();

	private readonly Dictionary<string, IDalamudTextureWrap?> djProfileAvatarCache = new Dictionary<string, IDalamudTextureWrap>();

	private readonly HashSet<string> djProfileAvatarLoading = new HashSet<string>();

	private IDalamudTextureWrap? djProfileBannerTexture;

	private string? djProfileBannerTextureForId;

	private bool djProfileBannerLoading;

	private string djProfileReportReasonBuffer = string.Empty;

	private bool djProfileReportSending;

	private DjProfileReportAckMessage? djProfileReportSendResult;

	private bool djProfileDeleteSending;

	private DjProfileDeleteResultMessage? djProfileDeleteResult;

	private double? djProfileNumberCopiedAt;

	private readonly HashSet<string> djProfileLikePending = new HashSet<string>();

	private readonly HashSet<string> djProfileFollowPending = new HashSet<string>();

	private readonly Dictionary<string, float> djProfileCardGlow = new Dictionary<string, float>();

	private readonly Dictionary<string, float> publicShowCardGlow = new Dictionary<string, float>();

	private string djListGenreFilter = string.Empty;

	private string liveShowsGenreFilter = string.Empty;

	private object? liveShowsGenreFilterOptionsSource;

	private List<string> liveShowsGenreFilterOptions = new List<string>();

	private object? djListGenreFilterOptionsSource;

	private List<string> djListGenreFilterOptions = new List<string>();

	private string djListNameSearchBuffer = string.Empty;

	private static readonly string[] DjFrameStyleOptions = new string[12]
	{
		"Solid", "Dashed", "Dotted", "Double", "Corners", "Gradient", "Glow", "Pulse", "Chase", "Spin",
		"Rainbow", "Sparkle"
	};

	private static readonly string[] DjNameEffectOptions = new string[9] { "None", "Gradient", "Glow", "Pulse", "Rainbow", "Wave", "Shimmer", "Chase", "Flicker" };

	private string? editingDjProfileId;

	private string? pendingEditProfileIdOnDetailLoad;

	private string djEditDjNameBuffer = string.Empty;

	private string djEditBioBuffer = string.Empty;

	private readonly List<SavedVenueDto> djEditSavedVenues = new List<SavedVenueDto>();

	private string djEditVenueNameBuffer = string.Empty;

	private string djEditVenueDataCenterBuffer = string.Empty;

	private string djEditVenueWorldBuffer = string.Empty;

	private string djEditVenueHousingAreaBuffer = string.Empty;

	private string djEditVenueWardBuffer = string.Empty;

	private string djEditVenuePlotBuffer = string.Empty;

	private bool djEditVenueIsApartment;

	private bool djEditVenueSubdivision;

	private readonly List<string> djEditGenres = new List<string>();

	private string djEditGenreEntryBuffer = string.Empty;

	private readonly List<DjAvailabilityDayDto> djEditAvailability = (from _ in Enumerable.Range(0, 7)
		select new DjAvailabilityDayDto()).ToList();

	private Vector3 djEditFrameColor = new Vector3(0.25f, 0.85f, 0.95f);

	private string djEditFrameStyle = "Solid";

	private string djEditNameEffect = "None";

	private Vector3 djEditNameColor = new Vector3(0.25f, 0.85f, 0.95f);

	private string djEditAetherphoneNumber = string.Empty;

	private readonly FileDialogManager djProfileImageFileDialogManager = new FileDialogManager();

	private IDalamudTextureWrap? djEditAvatarPreview;

	private string? djEditAvatarUploadPath;

	private IDalamudTextureWrap? djEditBannerPreview;

	private string? djEditBannerUploadPath;

	private string? djEditImageError;

	private bool djProfileSaveSending;

	private DjProfileSaveResultMessage? djProfileSaveResult;

	private ViewMode? pendingDjProfileEditExit;

	private float djEditPreviewCardHeight = 210f;

	private Vector2 settingsPanelPos;

	private float settingsPanelWidth;

	private const float SettingsPanelPad = 14f;

	private const float SettingsPanelWidth = 480f;

	private float djProfileSaveElapsed;

	private const float DjProfileSaveTimeoutSeconds = 20f;

	private string songRequestNameBuffer = string.Empty;

	private const string ReportBugPopupId = "##reportBugPopup";

	private string reportBugDescriptionBuffer = string.Empty;

	private string reportBugDiscordNameBuffer = string.Empty;

	private bool reportBugSending;

	private BugReportResultMessage? reportBugSendResult;

	private const string ListenerVolumePopupId = "##listenerVolumePopup";

	private bool showingSongRequests;

	private bool? pendingShowingSongRequests;

	private float playlistSectionAlpha = 1f;

	private const float PlaylistSectionFadeSeconds = 0.15f;

	private bool joinAsDjMode;

	private string connectHostPasswordBuffer = string.Empty;

	private string connectDjNameBuffer = string.Empty;

	private bool isMinimized;

	private bool miniBoxDraggedThisPress;

	private Vector2? expandedPosition;

	private Vector2? minimizedPosition;

	private bool wasMinimizedLastFrame;

	private Vector2? positionAnimTarget;

	private bool awaitingToggleClickRelease;

	private float glowA;

	private float glowB;

	private float crossfaderCurveGlowC;

	private float crossfaderCurveGlowP;

	private float crossfaderCurveGlowL;

	private float? pendingSeekA;

	private float? pendingSeekB;

	private float knobUnitHeightCache = 64f;

	private float displayTopYOffsetCache = 48f;

	private float tempoBarScreenY;

	private DeckId? mirrorGainDragDeck;

	private float mirrorGainDragSelfBaseline;

	private float mirrorGainDragOtherBaseline;

	private float deckColumnHeightCache = 480f;

	private static readonly Vector2 BaseSize = new Vector2(1072f, 880f);

	private static readonly Vector2 ListenerSize = new Vector2(340f, 460f);

	private static readonly Vector2 WelcomeSize = new Vector2(460f, 380f);

	private static readonly Vector2 MinimizedDeckSize = new Vector2(220f, 190f);

	private static readonly Vector2 MinimizedListenerSize = new Vector2(220f, 190f);

	private Vector2 currentSize = BaseSize;

	private const float ResizeLerpSpeed = 10f;

	private int themeColorCount;

	private static readonly string[] LiveShowsTabLabels = new string[2] { "Live Shows", "DJ List" };

	private const int LiveShowsColumns = 3;

	private const int DjListColumns = 4;

	private const float ShowImageRounding = 12f;

	private static readonly string[] DjAvailabilityDayLabels = new string[7] { "Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat" };

	private const float ScrollToTopShowAfterY = 40f;

	private const float ScrollToTopFadeSpeed = 10f;

	private const float ScrollToTopAnimSpeed = 9f;

	private const float ScrollToTopDiameter = 40f;

	private const float ShowcaseHeight = 235f;

	private const float ShowcaseCenterOffsetY = 108f;

	private const float ShowcaseOrbitRadiusX = 150f;

	private const float ShowcaseOrbitRadiusY = 22f;

	private const float ShowcaseAngularSpeed = 0.22f;

	private const float ShowcaseBobAmplitude = 6f;

	private const float ShowcaseBobSpeed = 1.1f;

	private const int ShowcaseTrailDots = 4;

	private const float ShowcaseTrailStep = 0.11f;

	private const int GenreChipMaxLines = 2;

	private static readonly string[] SettingsTabLabels = new string[6] { "General", "Library", "Broadcast", "Listen", "Spotify", "Changelog" };

	private const int SettingsChangelogTabIndex = 5;

	private static readonly string[] HousingAreaOptions = new string[5] { "The Lavender Beds", "Mist", "The Goblet", "Shirogane", "Empyreum" };

	private static readonly string[] WardOptions = (from n in Enumerable.Range(1, 30)
		select n.ToString()).ToArray();

	private static readonly string[] PlotOptions = (from n in Enumerable.Range(1, 60)
		select n.ToString()).ToArray();

	private static readonly string[] ApartmentOptions = (from n in Enumerable.Range(1, 90)
		select n.ToString()).ToArray();

	private static readonly string[] VenueTypeLabels = new string[2] { "House", "Apartment" };

	private static readonly (string DataCenter, string[] Worlds)[] DataCenters = new(string, string[])[7]
	{
		("Aether", new string[8] { "Adamantoise", "Cactuar", "Faerie", "Gilgamesh", "Jenova", "Midgardsormr", "Sargatanas", "Siren" }),
		("Crystal", new string[8] { "Balmung", "Brynhildr", "Coeurl", "Diabolos", "Goblin", "Malboro", "Mateus", "Zalera" }),
		("Dynamis", new string[4] { "Halicarnassus", "Maduin", "Marilith", "Seraph" }),
		("Primal", new string[8] { "Behemoth", "Excalibur", "Exodus", "Famfrit", "Hyperion", "Lamia", "Leviathan", "Ultros" }),
		("Chaos", new string[8] { "Cerberus", "Louisoix", "Moogle", "Omega", "Phantom", "Ragnarok", "Sagittarius", "Spriggan" }),
		("Light", new string[8] { "Alpha", "Lich", "Odin", "Phoenix", "Raiden", "Shiva", "Twintania", "Zodiark" }),
		("Materia", new string[5] { "Bismarck", "Ravana", "Sephirot", "Sophia", "Zurvan" })
	};

	private static readonly string[] DataCenterOptions = DataCenters.Select(((string DataCenter, string[] Worlds) dc) => dc.DataCenter).ToArray();

	private const int MaxSavedVenues = 10;

	private static readonly (ToastAnchor Anchor, string Label, string FullName)[] ToastAnchorGrid = new(ToastAnchor, string, string)[9]
	{
		(ToastAnchor.TopLeft, "TL", "Top Left"),
		(ToastAnchor.TopCenter, "TC", "Top Center"),
		(ToastAnchor.TopRight, "TR", "Top Right"),
		(ToastAnchor.MiddleLeft, "ML", "Middle Left"),
		(ToastAnchor.MiddleCenter, "MC", "Middle Center"),
		(ToastAnchor.MiddleRight, "MR", "Middle Right"),
		(ToastAnchor.BottomLeft, "BL", "Bottom Left"),
		(ToastAnchor.BottomCenter, "BC", "Bottom Center"),
		(ToastAnchor.BottomRight, "BR", "Bottom Right")
	};

	private static readonly string[] SongRequestAccessModeLabels = new string[3] { "Anyone", "Whitelist", "Blacklist" };

	private static readonly string[] LineInSourceModeLabels = new string[2] { "Device", "Application" };

	private static readonly string[] ListenJoinModeLabels = new string[2] { "Listen", "Join as DJ" };

	private static readonly Vector4 LiveGreen = new Vector4(0.35f, 0.85f, 0.4f, 1f);

	private static readonly Vector4 DiscordBlurple = new Vector4(0.345f, 0.396f, 0.949f, 1f);

	private static readonly Vector4 SpotifyGreen = new Vector4(0.118f, 0.843f, 0.376f, 1f);

	private const string DiscordInviteUrl = "https://discord.gg/nJauXrNWx3";

	private const int PadsPerDeck = 4;

	private const float TempoSliderRangePercent = 16f;

	private float MinimizedMirrorCenterOffset => 10f * Scale;

	private static string LastShowImagePath => Path.Combine(Plugin.PluginInterface.GetPluginConfigDirectory(), "last-show-image.jpg");

	private float Scale => Math.Clamp(plugin.Configuration.UiScale, 0.75f, 1.5f);

	public Vector2 WindowScreenPosition { get; private set; }

	public Vector2 CurrentWindowSize => currentSize;

	private bool HasUnseenChangelog => plugin.Configuration.LastSeenChangelogVersion != ChangelogData.LatestVersion;

	private float ListenerVisualizerHeight => 260f * Scale;

	private float DeckGap => 12f * Scale;

	private float MasterColumnWidth => 140f * Scale;

	private float PeakColumnHeight => 420f * Scale;

	private float CrossfaderHeight => 26f * Scale;

	private float CrossfaderCurveToggleDiameter => 16f * Scale;

	private float CrossfaderCurveToggleGap => 8f * Scale;

	private float PeakCardWidth => 100f * Scale;

	private float FaderWidth => 30f * Scale;

	private float DisplayHeight => 360f * Scale;

	private float ElementGap => 12f * Scale;

	private float PadGap => 8f * Scale;

	private float PadHeight => 50f * Scale;

	private float TransportButtonSize => 40f * Scale;

	private float TempoSliderHeight => 26f * Scale;

	private float QueueColumnWidth => 230f * Scale;

	private float BottomSectionPadding => 10f * Scale;

	public DjDeckWindow(Plugin plugin)
		: base("EchoMix###echomix-main")
	{
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Expected O, but got Unknown
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Expected O, but got Unknown
		//IL_02ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_0309: Expected O, but got Unknown
		this.plugin = plugin;
		playlistPanel = new PlaylistPanel(plugin);
		broadcastDjNameBuffer = plugin.Configuration.HostDisplayName ?? string.Empty;
		broadcastRoomCodeBuffer = plugin.Configuration.LastVanityRoomCode ?? string.Empty;
		connectRoomCodeBuffer = plugin.Configuration.LastRoomCode ?? string.Empty;
		publicShowNameBuffer = plugin.Configuration.LastShowName ?? string.Empty;
		venueNameBuffer = plugin.Configuration.LastVenueName ?? string.Empty;
		venueDataCenterBuffer = plugin.Configuration.LastVenueDataCenter ?? string.Empty;
		venueWorldBuffer = plugin.Configuration.LastVenueWorld ?? string.Empty;
		venueHousingAreaBuffer = plugin.Configuration.LastVenueHousingArea ?? string.Empty;
		venueWardBuffer = plugin.Configuration.LastVenueWard ?? string.Empty;
		venuePlotBuffer = plugin.Configuration.LastVenuePlot ?? string.Empty;
		venueIsApartmentBuffer = plugin.Configuration.LastVenueIsApartment;
		venueSubdivisionBuffer = plugin.Configuration.LastVenueSubdivision;
		if (!plugin.Configuration.ShowWelcomeOnEnable && plugin.Configuration.LastChosenRole.HasValue)
		{
			hasClearedWelcomeThisSession = true;
			currentView = ((plugin.Configuration.LastChosenRole.Value == UserRole.Listener) ? ViewMode.JoinShow : ViewMode.Deck);
		}
		else
		{
			currentView = ViewMode.Welcome;
		}
		currentSize = TargetSizeFor(currentView);
		LoadLastShowImagePreview();
	}

	public void Dispose()
	{
		((IDisposable)showImagePreview)?.Dispose();
		lock (publicShowImageGate)
		{
			foreach (IDalamudTextureWrap value in publicShowImageCache.Values)
			{
				((IDisposable)value)?.Dispose();
			}
			publicShowImageCache.Clear();
			publicShowImageLoading.Clear();
		}
		((IDisposable)djProfileBannerTexture)?.Dispose();
		((IDisposable)djEditAvatarPreview)?.Dispose();
		((IDisposable)djEditBannerPreview)?.Dispose();
		lock (djProfileImageGate)
		{
			foreach (IDalamudTextureWrap value2 in djProfileAvatarCache.Values)
			{
				((IDisposable)value2)?.Dispose();
			}
			djProfileAvatarCache.Clear();
			djProfileAvatarLoading.Clear();
		}
	}

	private Vector2 TargetSizeFor(ViewMode view)
	{
		switch (view)
		{
		case ViewMode.Settings:
		case ViewMode.BrowseShows:
		case ViewMode.DjList:
		case ViewMode.DjProfile:
		case ViewMode.DjProfileEdit:
			return BaseSize * Scale;
		case ViewMode.Welcome:
		case ViewMode.JoinShow:
			return WelcomeSize * Scale;
		default:
			if (isMinimized)
			{
				return ((view == ViewMode.Listener) ? MinimizedListenerSize : MinimizedDeckSize) * Scale;
			}
			return ((view == ViewMode.Listener) ? ListenerSize : BaseSize) * Scale;
		}
	}

	public override void PreDraw()
	{
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_010d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0114: Unknown result type (might be due to invalid IL or missing references)
		themeColorCount = Theme.Push();
		Vector2 targetSize = TargetSizeFor(pendingView ?? currentView);
		ImGuiIOPtr iO = ImGui.GetIO();
		float dt = ((ImGuiIOPtr)(ref iO)).DeltaTime;
		currentSize = new Vector2(UiHelpers.Lerp(currentSize.X, targetSize.X, 10f, dt), UiHelpers.Lerp(currentSize.Y, targetSize.Y, 10f, dt));
		((Window)this).Size = currentSize * UiHelpers.WindowSizeCompensation;
		((Window)this).SizeCondition = (ImGuiCond)1;
		((Window)this).Flags = (ImGuiWindowFlags)3;
		if (plugin.Configuration.IsWindowLocked)
		{
			((Window)this).Flags = (ImGuiWindowFlags)(((Window)this).Flags | 4);
		}
		bool isGrowingIntoView = currentSize.Y < targetSize.Y - 1f;
		if (currentView == ViewMode.Listener || pendingView == ViewMode.Listener || isMinimized || isGrowingIntoView)
		{
			((Window)this).Flags = (ImGuiWindowFlags)(((Window)this).Flags | 0x18);
		}
	}

	public override void PostDraw()
	{
		Theme.Pop(themeColorCount);
	}

	public void ShowDeckImmediately()
	{
		currentView = ViewMode.Deck;
		pendingView = null;
		contentAlpha = 1f;
		currentSize = TargetSizeFor(ViewMode.Deck);
	}

	public void ShowSettingsImmediately()
	{
		currentView = ViewMode.Settings;
		pendingView = null;
		contentAlpha = 1f;
		currentSize = TargetSizeFor(ViewMode.Settings);
	}

	public void ShowWelcomeImmediately()
	{
		currentView = ViewMode.Welcome;
		pendingView = null;
		contentAlpha = 1f;
		welcomeViewSeconds = 0f;
		currentSize = TargetSizeFor(ViewMode.Welcome);
	}

	public void ShowListenerImmediately()
	{
		currentView = ViewMode.Listener;
		pendingView = null;
		contentAlpha = 1f;
		currentSize = TargetSizeFor(ViewMode.Listener);
	}

	public void ShowJoinShowImmediately()
	{
		currentView = ViewMode.JoinShow;
		pendingView = null;
		contentAlpha = 1f;
		currentSize = TargetSizeFor(ViewMode.JoinShow);
	}

	public void ShowListenerView()
	{
		if (plugin.AudioHostClient.LatestStatus.Broadcast.IsListening)
		{
			ShowListenerImmediately();
		}
		else
		{
			ShowJoinShowImmediately();
		}
	}

	public void ShowInitialView()
	{
		if (!hasClearedWelcomeThisSession || !plugin.Configuration.LastChosenRole.HasValue)
		{
			ShowWelcomeImmediately();
		}
		else if (plugin.Configuration.LastChosenRole.Value == UserRole.Listener)
		{
			if (plugin.AudioHostClient.LatestStatus.Broadcast.IsListening)
			{
				ShowListenerImmediately();
			}
			else
			{
				ShowJoinShowImmediately();
			}
		}
		else
		{
			ShowDeckImmediately();
		}
	}

	public void ToggleSettingsView()
	{
		if (currentView == ViewMode.Settings || pendingView == ViewMode.Settings)
		{
			pendingView = lastNonSettingsView;
			return;
		}
		lastNonSettingsView = currentView;
		pendingView = ViewMode.Settings;
	}

	public override void Draw()
	{
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		WindowScreenPosition = ImGui.GetWindowPos();
		UpdateMinimizePosition();
		DrawWindowChrome();
		soundPadFileDialogManager.Draw();
		showImageFileDialogManager.Draw();
		djProfileImageFileDialogManager.Draw();
		imageCropDialog.Draw(Scale);
		ImGui.SetWindowFontScale(Scale);
		ImGuiIOPtr iO = ImGui.GetIO();
		float dt = ((ImGuiIOPtr)(ref iO)).DeltaTime;
		MixerStatusMessage status = plugin.AudioHostClient.LatestStatus;
		glowA = UiHelpers.Lerp(glowA, status.DeckA.IsPlaying ? 1f : 0f, 6f, dt);
		glowB = UiHelpers.Lerp(glowB, status.DeckB.IsPlaying ? 1f : 0f, 6f, dt);
		UpdateViewTransition(dt);
		UpdateListenerViewTransition(status.Broadcast);
		if (isMinimized && (currentView == ViewMode.Deck || currentView == ViewMode.Listener))
		{
			if (currentView == ViewMode.Listener)
			{
				DrawMinimizedListenerBody(status.Broadcast);
			}
			else
			{
				DrawMinimizedDeckBody(status);
			}
			return;
		}
		DrawHeader();
		ImGui.Spacing();
		if (currentView == ViewMode.BrowseShows)
		{
			DrawLiveShowsHeaderRow(isDjList: false);
		}
		else if (currentView == ViewMode.DjList)
		{
			DrawLiveShowsHeaderRow(isDjList: true);
		}
		ImGui.PushStyleVar((ImGuiStyleVar)0, contentAlpha);
		if (currentView == ViewMode.Deck)
		{
			DrawDeckBody(status);
		}
		else if (currentView == ViewMode.Settings)
		{
			DrawSettingsBody();
		}
		else if (currentView == ViewMode.Welcome)
		{
			DrawWelcomeBody();
		}
		else if (currentView == ViewMode.JoinShow)
		{
			DrawJoinShowBody(status.Broadcast);
		}
		else if (currentView == ViewMode.BrowseShows)
		{
			DrawBrowseShowsBody();
		}
		else if (currentView == ViewMode.DjList)
		{
			DrawDjListBody();
		}
		else if (currentView == ViewMode.DjProfile)
		{
			DrawDjProfileBody();
		}
		else if (currentView == ViewMode.DjProfileEdit)
		{
			DrawDjProfileEditBody();
		}
		else
		{
			DrawListenerBody(status.Broadcast);
		}
		ImGui.PopStyleVar();
	}

	private void UpdateMinimizePosition()
	{
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		if (isMinimized != wasMinimizedLastFrame)
		{
			positionAnimTarget = (isMinimized ? minimizedPosition : expandedPosition);
			wasMinimizedLastFrame = isMinimized;
			awaitingToggleClickRelease = true;
		}
		if (awaitingToggleClickRelease && !ImGui.IsMouseDown((ImGuiMouseButton)0))
		{
			awaitingToggleClickRelease = false;
		}
		if (positionAnimTarget.HasValue && !awaitingToggleClickRelease && !plugin.Configuration.IsWindowLocked && ImGui.IsWindowFocused() && ImGui.IsMouseDragging((ImGuiMouseButton)0))
		{
			positionAnimTarget = null;
		}
		if (positionAnimTarget.HasValue)
		{
			ImGuiIOPtr iO = ImGui.GetIO();
			float dt = ((ImGuiIOPtr)(ref iO)).DeltaTime;
			Vector2 current = ImGui.GetWindowPos();
			Vector2 target = positionAnimTarget.Value;
			Vector2 vector = new Vector2(UiHelpers.Lerp(current.X, target.X, 10f, dt), UiHelpers.Lerp(current.Y, target.Y, 10f, dt));
			ImGui.SetWindowPos(vector, (ImGuiCond)0);
			if (Vector2.Distance(vector, target) < 0.5f)
			{
				positionAnimTarget = null;
			}
		}
		if (!positionAnimTarget.HasValue)
		{
			if (isMinimized)
			{
				minimizedPosition = ImGui.GetWindowPos();
			}
			else
			{
				expandedPosition = ImGui.GetWindowPos();
			}
		}
	}

	private void UpdateViewTransition(float dt)
	{
		float fadeStep = dt / 0.18f;
		if (pendingView.HasValue)
		{
			contentAlpha = MathF.Max(0f, contentAlpha - fadeStep);
			if (contentAlpha <= 0f)
			{
				currentView = pendingView.Value;
				pendingView = null;
				if (currentView == ViewMode.Welcome)
				{
					welcomeViewSeconds = 0f;
				}
			}
		}
		else if (contentAlpha < 1f)
		{
			contentAlpha = MathF.Min(1f, contentAlpha + fadeStep);
		}
		if (currentView == ViewMode.Welcome)
		{
			welcomeViewSeconds += dt;
		}
	}

	private void UpdateListenerViewTransition(BroadcastStatusMessage broadcast)
	{
		if (broadcast.IsListening && !wasListening && currentView != ViewMode.Listener)
		{
			isMinimized = false;
			pendingView = ViewMode.Listener;
		}
		else if (!broadcast.IsListening && !broadcast.IsListenerReconnecting && wasListening && (currentView == ViewMode.Listener || pendingView == ViewMode.Listener))
		{
			pendingView = ViewMode.JoinShow;
		}
		wasListening = broadcast.IsListening;
	}

	private void DrawWelcomeBody()
	{
		float cardWidth = 150f * Scale;
		float cardHeight = 130f * Scale;
		float cardGap = 40f * Scale;
		Vector2 avail = ImGui.GetContentRegionAvail();
		float groupWidth = cardWidth * 2f + cardGap;
		Vector2 offset = new Vector2(MathF.Max(0f, (avail.X - groupWidth) / 2f), MathF.Max(0f, (avail.Y - cardHeight) / 2f));
		ImGui.SetCursorPos(ImGui.GetCursorPos() + offset);
		if (DrawWelcomeChoiceCard("##welcomeDj", (FontAwesomeIcon)63705, "DJ", Theme.CyanAccent, cardWidth, cardHeight))
		{
			plugin.Configuration.LastChosenRole = UserRole.Dj;
			plugin.Configuration.Save();
			hasClearedWelcomeThisSession = true;
			pendingView = ViewMode.Deck;
		}
		ImGui.SameLine(0f, cardGap);
		if (DrawWelcomeChoiceCard("##welcomeListener", (FontAwesomeIcon)61477, "Listener", Theme.OrangeAccent, cardWidth, cardHeight))
		{
			plugin.Configuration.LastChosenRole = UserRole.Listener;
			plugin.Configuration.Save();
			hasClearedWelcomeThisSession = true;
			pendingView = ViewMode.JoinShow;
		}
	}

	private bool DrawWelcomeChoiceCard(string id, FontAwesomeIcon icon, string label, Vector4 accent, float cardWidth, float cardHeight)
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0191: Unknown result type (might be due to invalid IL or missing references)
		//IL_019b: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ed: Unknown result type (might be due to invalid IL or missing references)
		Vector2 pos = ImGui.GetCursorScreenPos();
		Vector2 size = new Vector2(cardWidth, cardHeight);
		bool clicked = ImGui.InvisibleButton(ImU8String.op_Implicit(id), size, (ImGuiButtonFlags)0);
		bool hovered = ImGui.IsItemHovered();
		bool active = ImGui.IsItemActive();
		float pressOffset = (active ? (2f * Scale) : 0f);
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		Vector2 faceMin = pos + new Vector2(0f, pressOffset);
		Vector2 faceMax = faceMin + size;
		float rounding = 10f * Scale;
		float shadowScale = (active ? 0.4f : 1f);
		for (int i = 3; i >= 1; i--)
		{
			Vector2 shadowOffset = new Vector2(0f, (float)i * 1.5f * shadowScale);
			float shadowAlpha = 0.05f * (float)i;
			((ImDrawListPtr)(ref drawList)).AddRectFilled(pos + shadowOffset, pos + size + shadowOffset, ImGui.GetColorU32(new Vector4(0f, 0f, 0f, shadowAlpha)), rounding);
		}
		((ImDrawListPtr)(ref drawList)).AddRectFilled(faceMin, faceMax, ImGui.GetColorU32(Theme.Panel), rounding);
		Vector4 ringColor = ((hovered || active) ? accent : new Vector4(accent.X, accent.Y, accent.Z, 0.4f));
		((ImDrawListPtr)(ref drawList)).AddRect(faceMin, faceMax, ImGui.GetColorU32(ringColor), rounding, (ImDrawFlags)0, hovered ? 2.5f : 1.5f);
		Vector4 glyphColor = ((hovered || active) ? Vector4.Lerp(accent, Vector4.One, 0.2f) : accent);
		using (plugin.Fonts.IconLarge.PushSafe())
		{
			string glyph = FontAwesomeExtensions.ToIconString(icon);
			Vector2 glyphSize = ImGui.CalcTextSize(ImU8String.op_Implicit(glyph), false, -1f);
			Vector2 glyphPos = new Vector2(faceMin.X + (cardWidth - glyphSize.X) / 2f, faceMin.Y + 16f * Scale);
			((ImDrawListPtr)(ref drawList)).AddText(glyphPos, ImGui.GetColorU32(glyphColor), ImU8String.op_Implicit(glyph));
		}
		using (plugin.Fonts.Header.PushSafe())
		{
			float labelY = faceMax.Y - 14f * Scale - ImGui.GetFontSize();
			DrawWelcomeCardLabel(label, faceMin.X, cardWidth, labelY, accent, hovered || active);
			return clicked;
		}
	}

	private void DrawWelcomeCardLabel(string text, float cardLeftX, float cardWidth, float y, Vector4 accent, bool lit)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_015b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0172: Unknown result type (might be due to invalid IL or missing references)
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		Span<float> widths = stackalloc float[text.Length];
		float totalWidth = 0f;
		for (int i = 0; i < text.Length; i++)
		{
			widths[i] = ImGui.CalcTextSize(ImU8String.op_Implicit(text[i].ToString()), false, -1f).X;
			totalWidth += widths[i];
		}
		Vector4 baseColor = (lit ? Vector4.Lerp(accent, Vector4.One, 0.25f) : accent);
		float x = cardLeftX + (cardWidth - totalWidth) / 2f;
		for (int j = 0; j < text.Length; j++)
		{
			string ch = text[j].ToString();
			float letterStart = (float)j * 0.035f;
			float letterT = Math.Clamp((welcomeViewSeconds - letterStart) / 0.28f, 0f, 1f);
			if (letterT > 0f)
			{
				Vector4 color = baseColor;
				color.W *= letterT;
				float yOffset = (1f - letterT) * 10f;
				Vector2 letterPos = new Vector2(x, y + yOffset);
				Vector4 shadow = new Vector4(0f, 0f, 0f, 0.4f * letterT);
				((ImDrawListPtr)(ref drawList)).AddText(letterPos + new Vector2(0f, 1.5f), ImGui.GetColorU32(shadow), ImU8String.op_Implicit(ch));
				((ImDrawListPtr)(ref drawList)).AddText(letterPos, ImGui.GetColorU32(color), ImU8String.op_Implicit(ch));
			}
			x += widths[j];
		}
	}

	private static void CenterNextItem(float itemWidth, float availWidth)
	{
		float offset = (availWidth - itemWidth) / 2f;
		if (offset > 0f)
		{
			ImGui.SetCursorPosX(ImGui.GetCursorPosX() + offset);
		}
	}

	private void DrawJoinShowBody(BroadcastStatusMessage broadcast)
	{
		//IL_0131: Unknown result type (might be due to invalid IL or missing references)
		//IL_0157: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_027d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0287: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_02be: Unknown result type (might be due to invalid IL or missing references)
		//IL_0473: Unknown result type (might be due to invalid IL or missing references)
		//IL_04c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_04a0: Unknown result type (might be due to invalid IL or missing references)
		float cardWidth = 300f * Scale;
		float fieldWidth = 220f * Scale;
		if (!string.IsNullOrWhiteSpace(connectRoomCodeBuffer))
		{
			joinShowBlankRoomCodeHint = false;
		}
		bool autoJoin = plugin.Configuration.ListenerAutoJoinNearbyShows;
		bool hasError = !autoJoin && (!string.IsNullOrEmpty(broadcast.ListenError) || joinShowBlankRoomCodeHint);
		float cardHeight = (autoJoin ? 268f : (hasError ? 356f : 320f)) * Scale;
		float innerWidth = cardWidth - 28f * Scale;
		Vector2 avail = ImGui.GetContentRegionAvail();
		Vector2 offset = new Vector2(MathF.Max(0f, (avail.X - cardWidth) / 2f), MathF.Max(0f, (avail.Y - cardHeight) / 2f));
		ImGui.SetCursorPos(ImGui.GetCursorPos() + offset);
		Vector2 size = new Vector2(cardWidth, cardHeight);
		float scale = Scale;
		Theme.BeginCard("##joinShowCard", size, 0f, null, scale);
		using (plugin.Fonts.Header.PushSafe())
		{
			CenterNextItem(ImGui.CalcTextSize(ImU8String.op_Implicit("Join a Show"), false, -1f).X, innerWidth);
			ImGui.TextColored(ref Theme.NeutralAccent, ImU8String.op_Implicit("Join a Show"));
		}
		ImGui.Spacing();
		ImGui.Separator();
		ImGui.Spacing();
		ImGui.Spacing();
		if (autoJoin)
		{
			DrawAutoJoinStatusLine(innerWidth);
			ImGui.Spacing();
			ImGui.Spacing();
		}
		else
		{
			CenterNextItem(ImGui.CalcTextSize(ImU8String.op_Implicit("Enter the room code the DJ gave you."), false, -1f).X, innerWidth);
			ImGui.TextDisabled(ImU8String.op_Implicit("Enter the room code the DJ gave you."));
			ImGui.Spacing();
			ImGui.Spacing();
			ImGui.PushStyleVar((ImGuiStyleVar)12, 1f);
			ImGui.PushStyleColor((ImGuiCol)7, Theme.Background);
			ImGui.PushStyleColor((ImGuiCol)8, new Vector4(0.16f, 0.16f, 0.2f, 1f));
			ImGui.PushStyleColor((ImGuiCol)9, new Vector4(Theme.NeutralAccent.X, Theme.NeutralAccent.Y, Theme.NeutralAccent.Z, 0.25f));
			ImGui.PushStyleColor((ImGuiCol)5, new Vector4(Theme.NeutralAccent.X, Theme.NeutralAccent.Y, Theme.NeutralAccent.Z, 0.6f));
			CenterNextItem(fieldWidth, innerWidth);
			ImGui.SetNextItemWidth(fieldWidth);
			ImGui.InputTextWithHint(ImU8String.op_Implicit("##joinShowRoomCode"), ImU8String.op_Implicit("Room code"), ref connectRoomCodeBuffer, 16, (ImGuiInputTextFlags)0, (ImGuiInputTextCallbackDelegate)null);
			ImGui.Spacing();
			CenterNextItem(fieldWidth, innerWidth);
			ImGui.SetNextItemWidth(fieldWidth);
			ImGui.InputTextWithHint(ImU8String.op_Implicit("##joinShowPassword"), ImU8String.op_Implicit("Password (if set)"), ref connectPasswordBuffer, 32, (ImGuiInputTextFlags)32768, (ImGuiInputTextCallbackDelegate)null);
			ImGui.PopStyleColor(4);
			ImGui.PopStyleVar();
			ImGui.Spacing();
			ImGui.Spacing();
			Vector2 connectButtonSize = new Vector2(160f, 32f) * Scale;
			CenterNextItem(connectButtonSize.X, innerWidth);
			if (PanelButton.Draw("##joinShowConnect", plugin.Fonts.Icon, (FontAwesomeIcon)62198, "Connect", connectButtonSize, Theme.NeutralAccent))
			{
				if (string.IsNullOrWhiteSpace(connectRoomCodeBuffer))
				{
					joinShowBlankRoomCodeHint = true;
				}
				else
				{
					joinShowBlankRoomCodeHint = false;
					ConnectToRoom(connectRoomCodeBuffer.Trim(), connectPasswordBuffer);
				}
			}
			ImGui.Spacing();
		}
		Vector2 buttonSize = new Vector2(160f, 32f) * Scale;
		CenterNextItem(buttonSize.X, innerWidth);
		if (PanelButton.Draw("##viewLiveShows", plugin.Fonts.Icon, (FontAwesomeIcon)61612, "View Live Shows", buttonSize, Theme.CyanAccent))
		{
			viewBeforeBrowseShows = currentView;
			pendingView = ViewMode.BrowseShows;
			plugin.AudioHostClient.Send("RequestPublicShows", new object());
		}
		ImGui.Spacing();
		ImGui.Spacing();
		if (SettingsToggle.Draw("##joinShowAutoJoin", "Auto-Join Nearby Shows (Beta)", ref autoJoin, "Joins a live, public, Proximity-mode show automatically once you're in range, and leaves again once you walk out - one show at a time. While this is on, it overrides manual joining entirely; switch it off to go back to joining shows yourself."))
		{
			plugin.Configuration.ListenerAutoJoinNearbyShows = autoJoin;
			plugin.Configuration.Save();
		}
		if (hasError)
		{
			string errorText = (joinShowBlankRoomCodeHint ? "Enter a room code first." : broadcast.ListenError);
			ImGui.Spacing();
			float errorWidth = ImGui.CalcTextSize(ImU8String.op_Implicit(errorText), false, -1f).X;
			if (errorWidth <= innerWidth)
			{
				CenterNextItem(errorWidth, innerWidth);
				ImGui.TextColored(ref Theme.OrangeAccent, ImU8String.op_Implicit(errorText));
			}
			else
			{
				ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + innerWidth);
				ImGui.TextColored(ref Theme.OrangeAccent, ImU8String.op_Implicit(errorText));
				ImGui.PopTextWrapPos();
			}
		}
		Theme.EndCard();
	}

	private void ConnectToRoom(string roomCode, string password)
	{
		if (!plugin.Configuration.ListenerAutoJoinNearbyShows)
		{
			plugin.Configuration.LastRoomCode = roomCode;
			plugin.Configuration.Save();
			AudioHostClient audioHostClient = plugin.AudioHostClient;
			ConnectToRemoteCommand obj = new ConnectToRemoteCommand
			{
				RoomCode = roomCode,
				Password = password
			};
			IPlayerCharacter localPlayer = Plugin.ObjectTable.LocalPlayer;
			obj.CharacterName = ((localPlayer != null) ? ((IGameObject)localPlayer).Name.TextValue : null) ?? string.Empty;
			audioHostClient.Send("ConnectToRemote", obj);
		}
	}

	private void DrawLiveShowsNavToggle(bool isDjList)
	{
		if (!pendingView.HasValue)
		{
			liveShowsTabStrip.Sync(isDjList ? 1 : 0);
		}
		using (plugin.Fonts.Header.PushSafe())
		{
			liveShowsTabStrip.Draw("##liveShowsTabs", LiveShowsTabLabels);
		}
		if (liveShowsTabStrip.JustClicked == 0 && isDjList)
		{
			pendingView = ViewMode.BrowseShows;
			plugin.AudioHostClient.Send("RequestPublicShows", new object());
		}
		else if (liveShowsTabStrip.JustClicked == 1 && !isDjList)
		{
			pendingView = ViewMode.DjList;
			AudioHostClient audioHostClient = plugin.AudioHostClient;
			RequestDjProfilesMessage requestDjProfilesMessage = new RequestDjProfilesMessage();
			IPlayerCharacter localPlayer = Plugin.ObjectTable.LocalPlayer;
			requestDjProfilesMessage.RequesterCharacterName = ((localPlayer != null) ? ((IGameObject)localPlayer).Name.TextValue : null) ?? string.Empty;
			audioHostClient.Send("RequestDjProfiles", requestDjProfilesMessage);
		}
	}

	private void DrawLiveShowsHeaderRow(bool isDjList)
	{
		DrawLiveShowsNavToggle(isDjList);
		if (!isDjList)
		{
			Vector2 refreshSize = new Vector2(110f, 26f) * Scale;
			ImGui.SameLine(ImGui.GetContentRegionAvail().X - refreshSize.X + ImGui.GetCursorPosX());
			if (PanelButton.Draw("##refreshLiveShows", plugin.Fonts.Icon, (FontAwesomeIcon)62193, "Refresh", refreshSize, Theme.NeutralAccent))
			{
				lock (publicShowImageGate)
				{
					foreach (IDalamudTextureWrap value in publicShowImageCache.Values)
					{
						((IDisposable)value)?.Dispose();
					}
					publicShowImageCache.Clear();
					publicShowImageLoading.Clear();
				}
				plugin.AudioHostClient.Send("RequestPublicShows", new object());
			}
		}
		else
		{
			DjProfilesSnapshotMessage? latestDjProfiles = plugin.AudioHostClient.LatestDjProfiles;
			if (latestDjProfiles == null || !latestDjProfiles.Profiles.Any((DjProfileSummaryDto p) => p.IsOwnProfile))
			{
				Vector2 addSize = new Vector2(130f, 26f) * Scale;
				ImGui.SameLine(ImGui.GetContentRegionAvail().X - addSize.X + ImGui.GetCursorPosX());
				if (PanelButton.Draw("##addDjListing", plugin.Fonts.Icon, (FontAwesomeIcon)61543, "Add Listing", addSize, Theme.NeutralAccent))
				{
					ResetDjEditBuffersForNewProfile();
					viewBeforeDjProfileEdit = ViewMode.DjList;
					pendingView = ViewMode.DjProfileEdit;
				}
			}
		}
		ImGui.Spacing();
		ImGui.Spacing();
	}

	private void DrawInlineIcon(FontAwesomeIcon icon, Vector4 color)
	{
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		string glyph;
		Vector2 glyphSize;
		using (plugin.Fonts.Icon.PushSafe())
		{
			glyph = FontAwesomeExtensions.ToIconString(icon);
			glyphSize = ImGui.CalcTextSize(ImU8String.op_Implicit(glyph), false, -1f);
		}
		float rowHeight = MathF.Max(ImGui.GetTextLineHeight(), glyphSize.Y);
		Vector2 pos = ImGui.GetCursorScreenPos() + new Vector2(0f, (rowHeight - glyphSize.Y) / 2f);
		using (plugin.Fonts.Icon.PushSafe())
		{
			ImDrawListPtr windowDrawList = ImGui.GetWindowDrawList();
			((ImDrawListPtr)(ref windowDrawList)).AddText(pos, ImGui.GetColorU32(color), ImU8String.op_Implicit(glyph));
		}
		ImGui.Dummy(new Vector2(glyphSize.X, rowHeight));
	}

	private void DrawIconMetaRow(FontAwesomeIcon icon, Vector4 iconColor, string text, Vector4 textColor, float maxTextWidth, float? columnWidth = null)
	{
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_00af: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0103: Unknown result type (might be due to invalid IL or missing references)
		//IL_0149: Unknown result type (might be due to invalid IL or missing references)
		string glyph;
		Vector2 glyphSize;
		using (plugin.Fonts.Icon.PushSafe())
		{
			glyph = FontAwesomeExtensions.ToIconString(icon);
			glyphSize = ImGui.CalcTextSize(ImU8String.op_Implicit(glyph), false, -1f);
		}
		float gap = 6f * Scale;
		float iconColumnWidth = columnWidth ?? glyphSize.X;
		string truncatedText = TruncateToWidth(text, MathF.Max(0f, maxTextWidth - iconColumnWidth - gap));
		Vector2 textSize = ImGui.CalcTextSize(ImU8String.op_Implicit(truncatedText), false, -1f);
		float rowHeight = MathF.Max(textSize.Y, glyphSize.Y);
		Vector2 origin = ImGui.GetCursorScreenPos();
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		Vector2 iconPos = origin + new Vector2((iconColumnWidth - glyphSize.X) / 2f, (rowHeight - glyphSize.Y) / 2f);
		using (plugin.Fonts.Icon.PushSafe())
		{
			((ImDrawListPtr)(ref drawList)).AddText(iconPos, ImGui.GetColorU32(iconColor), ImU8String.op_Implicit(glyph));
		}
		Vector2 textPos = origin + new Vector2(iconColumnWidth + gap, (rowHeight - textSize.Y) / 2f);
		((ImDrawListPtr)(ref drawList)).AddText(textPos, ImGui.GetColorU32(textColor), ImU8String.op_Implicit(truncatedText));
		ImGui.Dummy(new Vector2(iconColumnWidth + gap + textSize.X, rowHeight));
	}

	private void DrawEmptyState(FontAwesomeIcon icon, string message)
	{
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_014b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0194: Unknown result type (might be due to invalid IL or missing references)
		Vector2 avail = ImGui.GetContentRegionAvail();
		float areaHeight = MathF.Max(160f * Scale, avail.Y);
		string glyph;
		Vector2 glyphSize;
		using (plugin.Fonts.IconLarge.PushSafe())
		{
			glyph = FontAwesomeExtensions.ToIconString(icon);
			glyphSize = ImGui.CalcTextSize(ImU8String.op_Implicit(glyph), false, -1f);
		}
		Vector2 messageSize = ImGui.CalcTextSize(ImU8String.op_Implicit(message), false, -1f);
		float gap = 12f * Scale;
		float blockTop = MathF.Max(0f, (areaHeight - glyphSize.Y - gap - messageSize.Y) / 2f);
		Vector2 origin = ImGui.GetCursorScreenPos();
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		uint iconColor = ImGui.GetColorU32(new Vector4(Theme.NeutralAccent.X, Theme.NeutralAccent.Y, Theme.NeutralAccent.Z, 0.28f));
		uint textColor = ImGui.GetColorU32(new Vector4(Theme.Text.X, Theme.Text.Y, Theme.Text.Z, 0.55f));
		using (plugin.Fonts.IconLarge.PushSafe())
		{
			((ImDrawListPtr)(ref drawList)).AddText(origin + new Vector2((avail.X - glyphSize.X) / 2f, blockTop), iconColor, ImU8String.op_Implicit(glyph));
		}
		((ImDrawListPtr)(ref drawList)).AddText(origin + new Vector2((avail.X - messageSize.X) / 2f, blockTop + glyphSize.Y + gap), textColor, ImU8String.op_Implicit(message));
		ImGui.Dummy(new Vector2(avail.X, areaHeight));
	}

	private void DrawBrowseShowsBody()
	{
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_0113: Unknown result type (might be due to invalid IL or missing references)
		//IL_0143: Unknown result type (might be due to invalid IL or missing references)
		//IL_0148: Unknown result type (might be due to invalid IL or missing references)
		PublicShowsSnapshotMessage snapshot = plugin.AudioHostClient.LatestPublicShows;
		if (!string.IsNullOrEmpty(visitError))
		{
			ImGui.TextColored(ref Theme.OrangeAccent, ImU8String.op_Implicit(visitError));
		}
		if (snapshot == null)
		{
			DrawEmptyState((FontAwesomeIcon)61774, "Looking for live shows...");
			return;
		}
		if (!string.IsNullOrEmpty(snapshot.Error))
		{
			DrawEmptyState((FontAwesomeIcon)61553, "Couldn't reach the relay: " + snapshot.Error);
			return;
		}
		if (snapshot.Shows.Count == 0)
		{
			DrawEmptyState((FontAwesomeIcon)61441, "No shows are currently live - check back later, or hit Refresh.");
			return;
		}
		ImGui.PushStyleColor((ImGuiCol)14, new Vector4(0f, 0f, 0f, 0f));
		ImGui.PushStyleColor((ImGuiCol)15, new Vector4(0f, 0f, 0f, 0f));
		ImGui.PushStyleColor((ImGuiCol)16, new Vector4(0f, 0f, 0f, 0f));
		ImGui.PushStyleColor((ImGuiCol)17, new Vector4(0f, 0f, 0f, 0f));
		ImGui.BeginChild(ImU8String.op_Implicit("##browseShowsScroll"), new Vector2(0f, ImGui.GetContentRegionAvail().Y), false, (ImGuiWindowFlags)16512);
		ImGui.SetWindowFontScale(Scale);
		ImGuiStylePtr style = ImGui.GetStyle();
		float scrollbarInset = ((ImGuiStylePtr)(ref style)).ScrollbarSize;
		ImGui.Indent(scrollbarInset);
		DrawInlineIcon((FontAwesomeIcon)61616, new Vector4(Theme.NeutralAccent.X, Theme.NeutralAccent.Y, Theme.NeutralAccent.Z, 0.7f));
		ImGui.SameLine(0f, 6f * Scale);
		if (liveShowsGenreFilterOptionsSource != snapshot)
		{
			liveShowsGenreFilterOptionsSource = snapshot;
			liveShowsGenreFilterOptions = ComputeGenreFilterOptions(snapshot.Shows.Select((PublicShowEntryDto s) => s.Genres));
		}
		liveShowsGenreFilter = DrawGenreFilter("##liveShowsGenreFilter", liveShowsGenreFilterOptions, liveShowsGenreFilter, 180f * Scale);
		ImGui.Spacing();
		List<PublicShowEntryDto> shows = (string.IsNullOrEmpty(liveShowsGenreFilter) ? snapshot.Shows : snapshot.Shows.Where((PublicShowEntryDto s) => s.Genres.Any((string g) => string.Equals(g, liveShowsGenreFilter, StringComparison.OrdinalIgnoreCase))).ToList());
		if (shows.Count == 0)
		{
			DrawEmptyState((FontAwesomeIcon)61616, "No live shows under \"" + liveShowsGenreFilter + "\" right now.");
		}
		else
		{
			float gap = 12f * Scale;
			float cardWidth = (ImGui.GetContentRegionAvail().X - gap * 2f) / 3f;
			Vector2 cardSize = new Vector2(cardWidth, browseShowCardHeight * Scale);
			measuredBrowseShowCardHeight = 0f;
			for (int i = 0; i < shows.Count; i++)
			{
				if (i % 3 != 0)
				{
					ImGui.SameLine(0f, gap);
				}
				else if (i > 0)
				{
					ImGui.Spacing();
				}
				DrawPublicShowCard(shows[i], cardSize);
			}
			if (measuredBrowseShowCardHeight > 0f)
			{
				browseShowCardHeight = measuredBrowseShowCardHeight;
			}
		}
		DrawScrollToTopButton();
		ImGui.Unindent(scrollbarInset);
		ImGui.EndChild();
		ImGui.PopStyleColor(4);
	}

	private void DrawPublicShowCard(PublicShowEntryDto show, Vector2 cardSize)
	{
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0082: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_0146: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_02c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0329: Unknown result type (might be due to invalid IL or missing references)
		//IL_0491: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_055e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0591: Unknown result type (might be due to invalid IL or missing references)
		//IL_05c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_05e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_05ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_0510: Unknown result type (might be due to invalid IL or missing references)
		//IL_063d: Unknown result type (might be due to invalid IL or missing references)
		//IL_07b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_07bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_086f: Unknown result type (might be due to invalid IL or missing references)
		//IL_085a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0894: Unknown result type (might be due to invalid IL or missing references)
		//IL_08a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_08b2: Unknown result type (might be due to invalid IL or missing references)
		//IL_08c6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0979: Unknown result type (might be due to invalid IL or missing references)
		//IL_09c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0af9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b3b: Unknown result type (might be due to invalid IL or missing references)
		ImGui.PushID(ImU8String.op_Implicit(show.RoomCode));
		float innerWidth = cardSize.X - 28f * Scale;
		Vector4 accentColor = (show.IsVenueShow ? Theme.FixedOrange : Theme.FixedCyan);
		float currentGlow = (publicShowCardGlow.TryGetValue(show.RoomCode, out var existingGlow) ? existingGlow : 0f);
		float current = currentGlow;
		ImGuiIOPtr iO = ImGui.GetIO();
		currentGlow = UiHelpers.Lerp(current, 1f, 10f, ((ImGuiIOPtr)(ref iO)).DeltaTime);
		publicShowCardGlow[show.RoomCode] = currentGlow;
		Theme.BeginCard("##publicShowCard", cardSize, currentGlow, accentColor, Scale, accentColor);
		float contentStartY = ImGui.GetCursorPosY();
		Vector2 cardContentPos = ImGui.GetCursorPos();
		DrawPublicShowImage(show, innerWidth);
		ImGui.Spacing();
		string displayName = (string.IsNullOrWhiteSpace(show.ShowName) ? (show.DjName + "'s Show") : show.ShowName);
		using (plugin.Fonts.Header.PushSafe())
		{
			ImGui.TextColored(ref Theme.CyanAccent, ImU8String.op_Implicit(TruncateToWidth(displayName, innerWidth)));
		}
		Vector4 mutedMeta = new Vector4(Theme.Text.X, Theme.Text.Y, Theme.Text.Z, 0.5f);
		float metaIconColumnWidth;
		using (plugin.Fonts.Icon.PushSafe())
		{
			metaIconColumnWidth = MathF.Max(ImGui.CalcTextSize(ImU8String.op_Implicit(FontAwesomeExtensions.ToIconString((FontAwesomeIcon)61463)), false, -1f).X, MathF.Max(ImGui.CalcTextSize(ImU8String.op_Implicit(FontAwesomeExtensions.ToIconString((FontAwesomeIcon)62405)), false, -1f).X, ImGui.CalcTextSize(ImU8String.op_Implicit(FontAwesomeExtensions.ToIconString((FontAwesomeIcon)61477)), false, -1f).X));
		}
		DrawIconMetaRow((FontAwesomeIcon)61463, mutedMeta, show.DjName + " - " + FormatElapsed(DateTime.UtcNow - show.LiveSinceUtc), mutedMeta, innerWidth, metaIconColumnWidth);
		var (addressLine1, addressLine2) = FormatVenueAddressLines(show);
		if (addressLine1 != null)
		{
			DrawIconMetaRow((FontAwesomeIcon)62405, mutedMeta, addressLine1, mutedMeta, innerWidth, metaIconColumnWidth);
			if (addressLine2 != null)
			{
				float indent = metaIconColumnWidth + 6f * Scale;
				ImGui.SetCursorPosX(ImGui.GetCursorPosX() + indent);
				ImGui.TextDisabled(ImU8String.op_Implicit(TruncateToWidth(addressLine2, innerWidth - indent)));
			}
		}
		DrawIconMetaRow((FontAwesomeIcon)61477, mutedMeta, $"{show.ListenerCount} listening", mutedMeta, innerWidth, metaIconColumnWidth);
		FontAwesomeIcon joinIcon = (FontAwesomeIcon)(show.HasPassword ? 61475 : 62198);
		ImGui.Spacing();
		if (show.IsVenueShow && LifestreamIntegration.HasVisitableLocation(show.VenueWorld, show.VenueHousingArea, show.VenueWard, show.VenuePlot))
		{
			float buttonGap = 8f * Scale;
			Vector2 halfSize = new Vector2((innerWidth - buttonGap) / 2f, 26f * Scale);
			if (PanelButton.Draw("##joinPublicShow", plugin.Fonts.Icon, joinIcon, "Join", halfSize, Theme.NeutralAccent))
			{
				TryJoinShow();
			}
			ImGui.SameLine(0f, buttonGap);
			if (PanelButton.Draw("##visitPublicShow", plugin.Fonts.Icon, (FontAwesomeIcon)62405, "Visit", halfSize, Theme.OrangeAccent))
			{
				visitError = LifestreamIntegration.TryVisit(show.VenueWorld, show.VenueHousingArea, show.VenueWard, show.VenuePlot, show.VenueIsApartment, show.VenueSubdivision);
			}
		}
		else if (PanelButton.Draw(size: new Vector2(innerWidth, 26f * Scale), id: "##joinPublicShow", iconFont: plugin.Fonts.Icon, icon: joinIcon, text: "Join", accent: Theme.NeutralAccent))
		{
			TryJoinShow();
		}
		string listenError = plugin.AudioHostClient.LatestStatus.Broadcast.ListenError;
		if (!show.HasPassword && lastAttemptedJoinRoomCode == show.RoomCode && !string.IsNullOrEmpty(listenError))
		{
			ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + innerWidth);
			ImGui.TextColored(ref Theme.OrangeAccent, ImU8String.op_Implicit(listenError));
			ImGui.PopTextWrapPos();
		}
		ImGui.PushStyleVar((ImGuiStyleVar)9, 1.5f);
		ImGui.PushStyleColor((ImGuiCol)5, new Vector4(Theme.CyanAccent.X, Theme.CyanAccent.Y, Theme.CyanAccent.Z, 0.7f));
		if (ImGui.BeginPopup(ImU8String.op_Implicit("##joinPasswordPopup"), (ImGuiWindowFlags)0))
		{
			ImGui.SetWindowFontScale(Scale);
			float popupContentWidth = 240f * Scale;
			ImGui.TextColored(ref Theme.CyanAccent, ImU8String.op_Implicit("Password Required"));
			ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + popupContentWidth);
			ImU8String val = default(ImU8String);
			((ImU8String)(ref val))._002Ector(26, 1);
			((ImU8String)(ref val)).AppendFormatted<string>(displayName);
			((ImU8String)(ref val)).AppendLiteral(" needs a password to join.");
			ImGui.TextDisabled(val);
			ImGui.PopTextWrapPos();
			ImGui.Spacing();
			ImGui.SetNextItemWidth(popupContentWidth);
			bool enterPressed = ImGui.InputTextWithHint(ImU8String.op_Implicit("##joinPasswordInput"), ImU8String.op_Implicit("Password"), ref joinPasswordBuffer, 32, (ImGuiInputTextFlags)32800, (ImGuiInputTextCallbackDelegate)null);
			if (lastAttemptedJoinRoomCode == show.RoomCode && !string.IsNullOrEmpty(listenError))
			{
				ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + popupContentWidth);
				ImGui.TextColored(ref Theme.OrangeAccent, ImU8String.op_Implicit(listenError));
				ImGui.PopTextWrapPos();
			}
			ImGui.Spacing();
			if (PanelButton.Draw("##joinPasswordConfirm", plugin.Fonts.Icon, (FontAwesomeIcon)62198, "Connect", new Vector2(popupContentWidth, 28f * Scale), Theme.NeutralAccent) || enterPressed)
			{
				lastAttemptedJoinRoomCode = show.RoomCode;
				ConnectToRoom(show.RoomCode, joinPasswordBuffer);
			}
			ImGui.EndPopup();
		}
		ImGui.PopStyleColor();
		ImGui.PopStyleVar();
		Vector2 cursorPos = ImGui.GetCursorPos();
		float overlayMargin = 6f * Scale;
		string venueBadgeText = TruncateToWidth((!show.IsVenueShow) ? "Global" : (string.IsNullOrWhiteSpace(show.VenueName) ? "Venue" : show.VenueName), innerWidth * 0.55f);
		ImGui.SetCursorPos(cardContentPos + new Vector2(overlayMargin, overlayMargin));
		DrawSingleChip(venueBadgeText, show.IsVenueShow ? Theme.FixedOrange : Theme.FixedCyan, 8f * Scale, 3f * Scale);
		float reportIconSize = 20f * Scale;
		ImGui.SetCursorPos(cardContentPos + new Vector2(innerWidth - reportIconSize - 4f * Scale, 4f * Scale));
		Vector2 reportIconScreenPos = ImGui.GetCursorScreenPos();
		ImDrawListPtr windowDrawList = ImGui.GetWindowDrawList();
		((ImDrawListPtr)(ref windowDrawList)).AddCircleFilled(reportIconScreenPos + new Vector2(reportIconSize / 2f, reportIconSize / 2f), reportIconSize / 2f + 3f * Scale, ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.45f)));
		if (DrawIconOnlyButton("##reportShow", plugin.Fonts.Icon, (FontAwesomeIcon)61476, "Report this show", reportIconSize, Theme.OrangeAccent, active: false))
		{
			reportShowReasonBuffer = string.Empty;
			reportShowSendResult = null;
			ImGui.OpenPopup(ImU8String.op_Implicit("##reportShowPopup"), (ImGuiPopupFlags)0);
		}
		ImGui.SetCursorPos(cursorPos);
		if (ImGui.BeginPopup(ImU8String.op_Implicit("##reportShowPopup"), (ImGuiWindowFlags)0))
		{
			ImGui.SetWindowFontScale(Scale);
			ImGui.TextColored(ref Theme.OrangeAccent, ImU8String.op_Implicit("Report This Show"));
			ImGui.TextDisabled(ImU8String.op_Implicit("Sends the room code and your character name to the developer -"));
			ImGui.TextDisabled(ImU8String.op_Implicit("only use this for actual abuse, not to grief another DJ."));
			ImGui.Spacing();
			ImGui.TextDisabled(ImU8String.op_Implicit("What's wrong? (required)"));
			ImGui.PushStyleVar((ImGuiStyleVar)12, 1f);
			ImGui.PushStyleColor((ImGuiCol)7, Theme.Background);
			ImGui.PushStyleColor((ImGuiCol)8, new Vector4(0.16f, 0.16f, 0.2f, 1f));
			ImGui.PushStyleColor((ImGuiCol)9, new Vector4(Theme.NeutralAccent.X, Theme.NeutralAccent.Y, Theme.NeutralAccent.Z, 0.25f));
			ImGui.PushStyleColor((ImGuiCol)5, new Vector4(Theme.NeutralAccent.X, Theme.NeutralAccent.Y, Theme.NeutralAccent.Z, 0.6f));
			ImGui.SetNextItemWidth(280f * Scale);
			ImGui.InputTextMultiline(ImU8String.op_Implicit("##reportShowReason"), ref reportShowReasonBuffer, 500, new Vector2(280f, 60f) * Scale, (ImGuiInputTextFlags)0, (ImGuiInputTextCallbackDelegate)null);
			ImGui.PopStyleColor(3);
			ImGui.PopStyleVar();
			ImGui.Spacing();
			if (reportShowSending)
			{
				ImGui.TextDisabled(ImU8String.op_Implicit("Sending..."));
			}
			else if (PanelButton.Draw("##reportShowSend", null, null, "Send Report", new Vector2(160f, 28f) * Scale, Theme.OrangeAccent))
			{
				if (string.IsNullOrWhiteSpace(reportShowReasonBuffer))
				{
					reportShowSendResult = new ReportShowResultMessage
					{
						Success = false,
						Error = "Please describe what's wrong first."
					};
				}
				else
				{
					reportShowSending = true;
					reportShowSendResult = null;
					AudioHostClient audioHostClient = plugin.AudioHostClient;
					ReportShowCommand obj = new ReportShowCommand
					{
						RoomCode = show.RoomCode,
						ShowName = show.ShowName,
						DjName = show.DjName,
						Reason = reportShowReasonBuffer
					};
					IPlayerCharacter localPlayer = Plugin.ObjectTable.LocalPlayer;
					obj.ReporterCharacterName = ((localPlayer != null) ? ((IGameObject)localPlayer).Name.TextValue : null) ?? string.Empty;
					audioHostClient.Send("ReportShow", obj);
				}
			}
			if (reportShowSendResult != null)
			{
				ImGui.Spacing();
				if (reportShowSendResult.Success)
				{
					ImGui.TextColored(ref Theme.CyanAccent, ImU8String.op_Implicit("Reported - thank you."));
				}
				else
				{
					ImU8String val2 = default(ImU8String);
					((ImU8String)(ref val2))._002Ector(15, 1);
					((ImU8String)(ref val2)).AppendLiteral("Couldn't send: ");
					((ImU8String)(ref val2)).AppendFormatted<string>(reportShowSendResult.Error ?? "unknown error");
					ImGui.TextColored(ref Theme.OrangeAccent, val2);
				}
			}
			ImGui.EndPopup();
		}
		float contentHeight = ImGui.GetCursorPosY() - contentStartY + 20f;
		measuredBrowseShowCardHeight = Math.Max(measuredBrowseShowCardHeight, contentHeight / Math.Max(Scale, 0.01f));
		Theme.EndCard();
		ImGui.PopID();
		void TryJoinShow()
		{
			//IL_001d: Unknown result type (might be due to invalid IL or missing references)
			if (show.HasPassword)
			{
				joinPasswordBuffer = string.Empty;
				ImGui.OpenPopup(ImU8String.op_Implicit("##joinPasswordPopup"), (ImGuiPopupFlags)0);
			}
			else
			{
				lastAttemptedJoinRoomCode = show.RoomCode;
				ConnectToRoom(show.RoomCode, string.Empty);
			}
		}
	}

	private void DrawPublicShowImage(PublicShowEntryDto show, float innerWidth)
	{
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0122: Unknown result type (might be due to invalid IL or missing references)
		//IL_0178: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ce: Unknown result type (might be due to invalid IL or missing references)
		float imageHeight = innerWidth * 0.5625f;
		Vector2 imageSize = new Vector2(innerWidth, imageHeight);
		Vector2 origin = ImGui.GetCursorScreenPos();
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		if (!string.IsNullOrEmpty(show.ImageBase64))
		{
			bool shouldStartLoad = false;
			bool hasEntry;
			IDalamudTextureWrap texture;
			lock (publicShowImageGate)
			{
				hasEntry = publicShowImageCache.TryGetValue(show.RoomCode, out texture);
				if (!hasEntry)
				{
					shouldStartLoad = publicShowImageLoading.Add(show.RoomCode);
				}
			}
			if (shouldStartLoad)
			{
				LoadPublicShowImageAsync(show.RoomCode, show.ImageBase64);
			}
			if (hasEntry && texture != null)
			{
				((ImDrawListPtr)(ref drawList)).AddImageRounded(texture.Handle, origin, origin + imageSize, Vector2.Zero, Vector2.One, ImGui.GetColorU32(Vector4.One), 12f, (ImDrawFlags)48);
				DrawShowImageDepth(drawList, origin, imageSize);
				ImGui.Dummy(imageSize);
				return;
			}
		}
		((ImDrawListPtr)(ref drawList)).AddRectFilled(origin, origin + imageSize, ImGui.GetColorU32(Theme.Background), 12f, (ImDrawFlags)48);
		using (plugin.Fonts.IconLarge.PushSafe())
		{
			string glyph = FontAwesomeExtensions.ToIconString((FontAwesomeIcon)61502);
			Vector2 glyphSize = ImGui.CalcTextSize(ImU8String.op_Implicit(glyph), false, -1f);
			((ImDrawListPtr)(ref drawList)).AddText(origin + (imageSize - glyphSize) / 2f, ImGui.GetColorU32(Theme.NeutralAccent * new Vector4(1f, 1f, 1f, 0.4f)), ImU8String.op_Implicit(glyph));
		}
		ImGui.Dummy(imageSize);
	}

	private static void DrawShowImageDepth(ImDrawListPtr drawList, Vector2 origin, Vector2 imageSize)
	{
		float topFadeBottom = origin.Y + imageSize.Y * 0.35f;
		((ImDrawListPtr)(ref drawList)).AddRectFilledMultiColor(origin, new Vector2(origin.X + imageSize.X, topFadeBottom), ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.5f)), ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.5f)), 0u, 0u);
		float bottomFadeTop = origin.Y + imageSize.Y * 0.72f;
		((ImDrawListPtr)(ref drawList)).AddRectFilledMultiColor(new Vector2(origin.X, bottomFadeTop), origin + imageSize, 0u, 0u, ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.4f)), ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.4f)));
	}

	private async Task LoadPublicShowImageAsync(string roomCode, string imageBase64)
	{
		IDalamudTextureWrap wrap = null;
		try
		{
			byte[] bytes = Convert.FromBase64String(imageBase64);
			wrap = await Plugin.TextureProvider.CreateFromImageAsync((ReadOnlyMemory<byte>)bytes, (string)null, default(CancellationToken));
		}
		catch
		{
		}
		lock (publicShowImageGate)
		{
			publicShowImageCache[roomCode] = wrap;
			publicShowImageLoading.Remove(roomCode);
		}
	}

	private static (string? Line1, string? Line2) FormatVenueAddressLines(PublicShowEntryDto show)
	{
		if (!show.IsVenueShow)
		{
			return (Line1: null, Line2: null);
		}
		List<string> line1Parts = new List<string>();
		string server = string.Join(" - ", new string[2] { show.VenueDataCenter, show.VenueWorld }.Where((string s) => !string.IsNullOrWhiteSpace(s)));
		if (!string.IsNullOrWhiteSpace(server))
		{
			line1Parts.Add(server);
		}
		if (!string.IsNullOrWhiteSpace(show.VenueHousingArea))
		{
			line1Parts.Add(show.VenueHousingArea);
		}
		string item = ((line1Parts.Count > 0) ? string.Join(", ", line1Parts) : null);
		List<string> line2Parts = new List<string>();
		if (!string.IsNullOrWhiteSpace(show.VenueWard))
		{
			line2Parts.Add("Ward " + show.VenueWard + ((show.VenueIsApartment && show.VenueSubdivision) ? " (Subdivision)" : ""));
		}
		if (!string.IsNullOrWhiteSpace(show.VenuePlot))
		{
			line2Parts.Add(show.VenueIsApartment ? ("Apartment " + show.VenuePlot) : ("Plot " + show.VenuePlot));
		}
		string line2 = ((line2Parts.Count > 0) ? string.Join(", ", line2Parts) : null);
		return (Line1: item, Line2: line2);
	}

	private void DrawDjListBody()
	{
		//IL_0116: Unknown result type (might be due to invalid IL or missing references)
		//IL_0146: Unknown result type (might be due to invalid IL or missing references)
		//IL_014b: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d3: Unknown result type (might be due to invalid IL or missing references)
		//IL_02dd: Unknown result type (might be due to invalid IL or missing references)
		DjProfilesSnapshotMessage snapshot = plugin.AudioHostClient.LatestDjProfiles;
		IPlayerCharacter localPlayer = Plugin.ObjectTable.LocalPlayer;
		string characterName = ((localPlayer != null) ? ((IGameObject)localPlayer).Name.TextValue : null) ?? string.Empty;
		if (snapshot == null)
		{
			DrawEmptyState((FontAwesomeIcon)61774, "Looking for DJ profiles...");
			return;
		}
		if (!string.IsNullOrEmpty(snapshot.Error))
		{
			DrawEmptyState((FontAwesomeIcon)61553, "Couldn't reach the relay: " + snapshot.Error);
			return;
		}
		if (snapshot.Profiles.Count == 0)
		{
			DrawEmptyState((FontAwesomeIcon)61632, "No DJ profiles yet - be the first to add one!");
			return;
		}
		ImGui.PushStyleColor((ImGuiCol)14, new Vector4(0f, 0f, 0f, 0f));
		ImGui.PushStyleColor((ImGuiCol)15, new Vector4(0f, 0f, 0f, 0f));
		ImGui.PushStyleColor((ImGuiCol)16, new Vector4(0f, 0f, 0f, 0f));
		ImGui.PushStyleColor((ImGuiCol)17, new Vector4(0f, 0f, 0f, 0f));
		ImGui.BeginChild(ImU8String.op_Implicit("##djListScroll"), new Vector2(0f, ImGui.GetContentRegionAvail().Y), false, (ImGuiWindowFlags)16512);
		ImGui.SetWindowFontScale(Scale);
		ImGuiStylePtr style = ImGui.GetStyle();
		float scrollbarInset = ((ImGuiStylePtr)(ref style)).ScrollbarSize;
		ImGui.Indent(scrollbarInset);
		DrawTopLiveDjsShowcase(snapshot.Profiles, characterName);
		float filterRowStartX = ImGui.GetCursorPosX();
		float filterRowAvail = ImGui.GetContentRegionAvail().X;
		DjProfileSummaryDto ownProfile = snapshot.Profiles.FirstOrDefault((DjProfileSummaryDto p) => p.IsOwnProfile);
		DrawInlineIcon((FontAwesomeIcon)61616, new Vector4(Theme.NeutralAccent.X, Theme.NeutralAccent.Y, Theme.NeutralAccent.Z, 0.7f));
		ImGui.SameLine(0f, 6f * Scale);
		if (djListGenreFilterOptionsSource != snapshot)
		{
			djListGenreFilterOptionsSource = snapshot;
			djListGenreFilterOptions = ComputeGenreFilterOptions(snapshot.Profiles.Select((DjProfileSummaryDto p) => p.Genres));
		}
		djListGenreFilter = DrawGenreFilter("##djListGenreFilter", djListGenreFilterOptions, djListGenreFilter, 180f * Scale);
		ImGui.SameLine(0f, 12f * Scale);
		DrawInlineIcon((FontAwesomeIcon)61442, new Vector4(Theme.NeutralAccent.X, Theme.NeutralAccent.Y, Theme.NeutralAccent.Z, 0.7f));
		ImGui.SameLine(0f, 6f * Scale);
		ImGui.SetNextItemWidth(180f * Scale);
		ImGui.InputTextWithHint(ImU8String.op_Implicit("##djListNameSearch"), ImU8String.op_Implicit("Search DJ name..."), ref djListNameSearchBuffer, 32, (ImGuiInputTextFlags)0, (ImGuiInputTextCallbackDelegate)null);
		if (ownProfile != null)
		{
			Vector2 editButtonSize = new Vector2(100f, 24f) * Scale;
			ImGui.SameLine(filterRowStartX + filterRowAvail - editButtonSize.X);
			if (PanelButton.Draw("##editOwnDjProfileFromList", plugin.Fonts.Icon, (FontAwesomeIcon)61508, "Edit", editButtonSize, Theme.NeutralAccent))
			{
				pendingEditProfileIdOnDetailLoad = ownProfile.Id;
				plugin.AudioHostClient.Send("GetDjProfileDetail", new GetDjProfileDetailMessage
				{
					Id = ownProfile.Id,
					RequesterCharacterName = characterName
				});
			}
		}
		ImGui.Spacing();
		List<DjProfileSummaryDto> profiles = (from p in snapshot.Profiles
			where string.IsNullOrEmpty(djListGenreFilter) || p.Genres.Any((string g) => string.Equals(g, djListGenreFilter, StringComparison.OrdinalIgnoreCase))
			where string.IsNullOrWhiteSpace(djListNameSearchBuffer) || p.DjName.Contains(djListNameSearchBuffer.Trim(), StringComparison.OrdinalIgnoreCase)
			orderby p.IsLiveNow descending
			select p).ToList();
		if (profiles.Count == 0)
		{
			string noMatchLabel = ((!string.IsNullOrEmpty(djListGenreFilter) && !string.IsNullOrWhiteSpace(djListNameSearchBuffer)) ? $"No DJ profiles named \"{djListNameSearchBuffer.Trim()}\" under \"{djListGenreFilter}\"." : ((!string.IsNullOrEmpty(djListGenreFilter)) ? ("No DJ profiles listed under \"" + djListGenreFilter + "\".") : ("No DJ profiles named \"" + djListNameSearchBuffer.Trim() + "\".")));
			DrawEmptyState((FontAwesomeIcon)61616, noMatchLabel);
		}
		else
		{
			float gap = 12f * Scale;
			float cardWidth = (ImGui.GetContentRegionAvail().X - gap * 3f) / 4f;
			Vector2 cardSize = new Vector2(cardWidth, djListCardHeight * Scale);
			measuredDjListCardHeight = 0f;
			for (int i = 0; i < profiles.Count; i++)
			{
				if (i % 4 != 0)
				{
					ImGui.SameLine(0f, gap);
				}
				else if (i > 0)
				{
					ImGui.Spacing();
				}
				DrawDjProfileCard(profiles[i], cardSize, characterName);
			}
			if (measuredDjListCardHeight > 0f)
			{
				djListCardHeight = measuredDjListCardHeight;
			}
		}
		DrawScrollToTopButton();
		ImGui.Unindent(scrollbarInset);
		ImGui.EndChild();
		ImGui.PopStyleColor(4);
	}

	private void DrawScrollToTopButton()
	{
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_010f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0114: Unknown result type (might be due to invalid IL or missing references)
		//IL_0156: Unknown result type (might be due to invalid IL or missing references)
		//IL_015b: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0329: Unknown result type (might be due to invalid IL or missing references)
		float scrollY = ImGui.GetScrollY();
		ImGuiIOPtr iO;
		if (scrollToTopAnimating)
		{
			float current = scrollY;
			iO = ImGui.GetIO();
			scrollY = UiHelpers.Lerp(current, 0f, 9f, ((ImGuiIOPtr)(ref iO)).DeltaTime);
			if (scrollY < 0.5f)
			{
				scrollY = 0f;
				scrollToTopAnimating = false;
			}
			ImGui.SetScrollY(scrollY);
		}
		float targetVisibility = ((scrollY > 40f * Scale || scrollToTopAnimating) ? 1f : 0f);
		float current2 = scrollToTopVisibility;
		iO = ImGui.GetIO();
		scrollToTopVisibility = UiHelpers.Lerp(current2, targetVisibility, 10f, ((ImGuiIOPtr)(ref iO)).DeltaTime);
		if (!(scrollToTopVisibility < 0.01f))
		{
			Vector2 windowPos = ImGui.GetWindowPos();
			float windowWidth = ImGui.GetWindowSize().X;
			float diameter = 40f * Scale;
			float slideOffset = (1f - scrollToTopVisibility) * 10f * Scale;
			Vector2 center = new Vector2(windowPos.X + windowWidth / 2f, windowPos.Y + 10f * Scale - slideOffset + diameter / 2f);
			iO = ImGui.GetIO();
			bool hovered = Vector2.Distance(((ImGuiIOPtr)(ref iO)).MousePos, center) <= diameter / 2f;
			bool active = hovered && ImGui.IsMouseDown((ImGuiMouseButton)0);
			bool clicked = hovered && ImGui.IsMouseClicked((ImGuiMouseButton)0);
			ImDrawListPtr drawList = ImGui.GetForegroundDrawList();
			float a = scrollToTopVisibility;
			((ImDrawListPtr)(ref drawList)).AddCircleFilled(center + new Vector2(0f, 2f * Scale), diameter / 2f, ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.35f * a)));
			float glowAlpha = (hovered ? 0.4f : 0.24f) * a;
			((ImDrawListPtr)(ref drawList)).AddCircleFilled(center, diameter / 2f + 7f * Scale, ImGui.GetColorU32(new Vector4(Theme.NeutralAccent.X, Theme.NeutralAccent.Y, Theme.NeutralAccent.Z, glowAlpha)));
			Vector4 bodyColor = (active ? Theme.NeutralAccentActive : (hovered ? Theme.NeutralAccentHover : Theme.NeutralAccent));
			((ImDrawListPtr)(ref drawList)).AddCircleFilled(center, diameter / 2f, ImGui.GetColorU32(new Vector4(bodyColor.X, bodyColor.Y, bodyColor.Z, a)));
			((ImDrawListPtr)(ref drawList)).AddCircle(center, diameter / 2f, ImGui.GetColorU32(new Vector4(1f, 1f, 1f, 0.3f * a)), 0, 1.5f * Scale);
			using (plugin.Fonts.Icon.PushSafe())
			{
				UiHelpers.DrawScaledIcon(drawList, (FontAwesomeIcon)61538, center + new Vector2(0f, active ? (1.5f * Scale) : 0f), ImGui.GetColorU32(new Vector4(Theme.Background.X, Theme.Background.Y, Theme.Background.Z, a)));
			}
			if (hovered)
			{
				ImGui.SetTooltip(ImU8String.op_Implicit("Back to top"));
			}
			if (clicked)
			{
				scrollToTopAnimating = true;
			}
		}
	}

	private void DrawTopLiveDjsShowcase(List<DjProfileSummaryDto> allProfiles, string requesterCharacterName)
	{
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Unknown result type (might be due to invalid IL or missing references)
		//IL_0554: Unknown result type (might be due to invalid IL or missing references)
		//IL_0563: Unknown result type (might be due to invalid IL or missing references)
		//IL_0659: Unknown result type (might be due to invalid IL or missing references)
		//IL_069a: Unknown result type (might be due to invalid IL or missing references)
		//IL_05d2: Unknown result type (might be due to invalid IL or missing references)
		//IL_05d7: Unknown result type (might be due to invalid IL or missing references)
		//IL_07b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_081d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0636: Unknown result type (might be due to invalid IL or missing references)
		List<DjProfileSummaryDto> topLive = (from djProfileSummaryDto in allProfiles
			where djProfileSummaryDto.IsLiveNow
			orderby djProfileSummaryDto.ListenerCount descending
			select djProfileSummaryDto).Take(3).ToList();
		if (topLive.Count == 0)
		{
			return;
		}
		float avail = ImGui.GetContentRegionAvail().X;
		float height = 235f * Scale;
		Vector2 origin = ImGui.GetCursorScreenPos();
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		Vector4 accent = Theme.FixedOrange;
		((ImDrawListPtr)(ref drawList)).AddRectFilled(origin, origin + new Vector2(avail, height), ImGui.GetColorU32(new Vector4(accent.X, accent.Y, accent.Z, 0.07f)), 10f * Scale);
		((ImDrawListPtr)(ref drawList)).AddRect(origin, origin + new Vector2(avail, height), ImGui.GetColorU32(new Vector4(accent.X, accent.Y, accent.Z, 0.25f)), 10f * Scale, (ImDrawFlags)0, 1f);
		ImGui.SetCursorScreenPos(origin + new Vector2(16f * Scale, 12f * Scale));
		DrawDjProfileColumnLabel("LIVE NOW - TOP BY LISTENERS", accent);
		Vector2 center = origin + new Vector2(avail / 2f, 108f * Scale);
		float radiusX = 150f * Scale;
		float radiusY = 22f * Scale;
		for (int s = 0; s < 48; s += 2)
		{
			float a0 = (float)s / 48f * (float)Math.PI * 2f;
			float a1 = (float)(s + 1) / 48f * (float)Math.PI * 2f;
			Vector2 p0 = center + new Vector2(MathF.Cos(a0) * radiusX, MathF.Sin(a0) * radiusY);
			Vector2 p1 = center + new Vector2(MathF.Cos(a1) * radiusX, MathF.Sin(a1) * radiusY);
			((ImDrawListPtr)(ref drawList)).AddLine(p0, p1, ImGui.GetColorU32(new Vector4(accent.X, accent.Y, accent.Z, 0.12f)), 1f * Scale);
		}
		float time = (float)ImGui.GetTime();
		int count = topLive.Count;
		float labelBaselineY = center.Y + radiusY + 6f * Scale + 46f * Scale;
		List<(DjProfileSummaryDto, Vector2, float, float, float, float)> orbs = new List<(DjProfileSummaryDto, Vector2, float, float, float, float)>();
		for (int i = 0; i < count; i++)
		{
			DjProfileSummaryDto profile = topLive[i];
			float slotAngle = (float)i * ((float)Math.PI * 2f / (float)count);
			float angle = time * 0.22f + slotAngle;
			float bob = MathF.Sin(time * 1.1f + (float)i * 2.1f) * 6f * Scale;
			Vector2 pos = center + new Vector2(MathF.Cos(angle) * radiusX, MathF.Sin(angle) * radiusY + bob);
			float avatarSize = ((i == 0) ? 78f : 60f) * Scale;
			float glowStrength = ((topLive[0].ListenerCount > 0) ? ((float)profile.ListenerCount / (float)topLive[0].ListenerCount) : 1f);
			orbs.Add((profile, pos, avatarSize, 0.12f + 0.18f * glowStrength, angle, bob));
		}
		foreach (var item in orbs.OrderBy<(DjProfileSummaryDto, Vector2, float, float, float, float), float>(((DjProfileSummaryDto Profile, Vector2 Pos, float AvatarSize, float GlowAlpha, float Angle, float Bob) o) => o.Pos.Y))
		{
			DjProfileSummaryDto profile2 = item.Item1;
			Vector2 pos2 = item.Item2;
			float avatarSize2 = item.Item3;
			float glowAlpha = item.Item4;
			float angle2 = item.Item5;
			float bob2 = item.Item6;
			for (int t = 4; t >= 1; t--)
			{
				float trailAngle = angle2 - (float)t * 0.11f;
				Vector2 trailPos = center + new Vector2(MathF.Cos(trailAngle) * radiusX, MathF.Sin(trailAngle) * radiusY + bob2);
				float trailFade = (1f - (float)t / 5f) * glowAlpha;
				float trailRadius = MathF.Max(1.5f, avatarSize2 / 2f * 0.3f * (1f - (float)t * 0.15f));
				((ImDrawListPtr)(ref drawList)).AddCircleFilled(trailPos, trailRadius, ImGui.GetColorU32(new Vector4(accent.X, accent.Y, accent.Z, trailFade)));
			}
			((ImDrawListPtr)(ref drawList)).AddCircleFilled(pos2, avatarSize2 / 2f + 10f * Scale, ImGui.GetColorU32(new Vector4(accent.X, accent.Y, accent.Z, glowAlpha)));
			Vector2 cursorScreenPos = pos2 - new Vector2(avatarSize2 / 2f, avatarSize2 / 2f);
			Vector4 frameColor = new Vector4(profile2.FrameColorR, profile2.FrameColorG, profile2.FrameColorB, 1f);
			ImGui.SetCursorScreenPos(cursorScreenPos);
			DrawDjProfileAvatar(profile2.Id, profile2.AvatarBase64, avatarSize2, frameColor, profile2.FrameStyle);
			ImGui.SetCursorScreenPos(cursorScreenPos);
			ImGui.PushID(ImU8String.op_Implicit(profile2.Id));
			bool num = ImGui.InvisibleButton(ImU8String.op_Implicit("##showcaseAvatar"), new Vector2(avatarSize2, avatarSize2), (ImGuiButtonFlags)0);
			bool hovered = ImGui.IsItemHovered();
			ImGui.PopID();
			if (num)
			{
				plugin.AudioHostClient.Send("GetDjProfileDetail", new GetDjProfileDetailMessage
				{
					Id = profile2.Id,
					RequesterCharacterName = requesterCharacterName
				});
				viewBeforeBrowseShows = currentView;
				pendingView = ViewMode.DjProfile;
			}
			if (hovered)
			{
				ImU8String tooltip = new ImU8String(28, 3);
				((ImU8String)(ref tooltip)).AppendFormatted<string>(profile2.DjName);
				((ImU8String)(ref tooltip)).AppendLiteral(" - ");
				((ImU8String)(ref tooltip)).AppendFormatted<int>(profile2.ListenerCount);
				((ImU8String)(ref tooltip)).AppendLiteral(" listener");
				((ImU8String)(ref tooltip)).AppendFormatted<string>((profile2.ListenerCount == 1) ? "" : "s");
				((ImU8String)(ref tooltip)).AppendLiteral(" (click to view)");
				ImGui.SetTooltip(tooltip);
			}
			string nameText = TruncateToWidth(profile2.DjName, 110f * Scale);
			Vector2 nameSize = ImGui.CalcTextSize(ImU8String.op_Implicit(nameText), false, -1f);
			string countText = $"{profile2.ListenerCount} listening";
			Vector2 countSize = ImGui.CalcTextSize(ImU8String.op_Implicit(countText), false, -1f);
			float blockWidth = MathF.Max(nameSize.X, countSize.X) + 16f * Scale;
			float blockHeight = nameSize.Y + countSize.Y + 6f * Scale;
			Vector2 blockMin = new Vector2(pos2.X - blockWidth / 2f, labelBaselineY - 4f * Scale);
			((ImDrawListPtr)(ref drawList)).AddRectFilled(blockMin, blockMin + new Vector2(blockWidth, blockHeight), ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.28f)), 6f * Scale);
			Vector4 nameColor = (hovered ? Theme.Text : new Vector4(Theme.Text.X, Theme.Text.Y, Theme.Text.Z, 0.85f));
			((ImDrawListPtr)(ref drawList)).AddText(new Vector2(pos2.X - nameSize.X / 2f, labelBaselineY), ImGui.GetColorU32(nameColor), ImU8String.op_Implicit(nameText));
			((ImDrawListPtr)(ref drawList)).AddText(new Vector2(pos2.X - countSize.X / 2f, labelBaselineY + nameSize.Y + 2f * Scale), ImGui.GetColorU32(new Vector4(Theme.Text.X, Theme.Text.Y, Theme.Text.Z, 0.5f)), ImU8String.op_Implicit(countText));
		}
		ImGui.SetCursorScreenPos(origin + new Vector2(0f, height + 10f * Scale));
	}

	private void DrawDjProfileCard(DjProfileSummaryDto profile, Vector2 cardSize, string requesterCharacterName)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_009b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0160: Unknown result type (might be due to invalid IL or missing references)
		//IL_02da: Unknown result type (might be due to invalid IL or missing references)
		//IL_02fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0328: Unknown result type (might be due to invalid IL or missing references)
		//IL_034c: Unknown result type (might be due to invalid IL or missing references)
		ImGui.PushID(ImU8String.op_Implicit(profile.Id));
		float innerWidth = cardSize.X - 28f * Scale;
		Vector4 frameColor = new Vector4(profile.FrameColorR, profile.FrameColorG, profile.FrameColorB, 1f);
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		bool isHovered = ImGui.IsMouseHoveringRect(cursorScreenPos, cursorScreenPos + cardSize);
		float targetGlow = (profile.IsLiveNow ? 1f : (isHovered ? 0.55f : 0f));
		float currentGlow = (djProfileCardGlow.TryGetValue(profile.Id, out var existingGlow) ? existingGlow : 0f);
		float current = currentGlow;
		ImGuiIOPtr iO = ImGui.GetIO();
		currentGlow = UiHelpers.Lerp(current, targetGlow, 10f, ((ImGuiIOPtr)(ref iO)).DeltaTime);
		djProfileCardGlow[profile.Id] = currentGlow;
		Vector4 glowColor = (profile.IsLiveNow ? Theme.FixedOrange : frameColor);
		Theme.BeginCard("##djProfileCard", cardSize, currentGlow, glowColor, Scale, frameColor);
		float contentStartY = ImGui.GetCursorPosY();
		ImGui.Spacing();
		float avatarSize = 130f * Scale;
		CenterNextItem(avatarSize, innerWidth);
		DrawDjProfileAvatar(profile.Id, profile.AvatarBase64, avatarSize, frameColor, profile.FrameStyle);
		ImGui.Spacing();
		string nameText;
		using (plugin.Fonts.Header.PushSafe())
		{
			nameText = TruncateToWidth(profile.DjName, innerWidth);
			CenterNextItem(ImGui.CalcTextSize(ImU8String.op_Implicit(nameText), false, -1f).X, innerWidth);
		}
		Vector4 nameColor = new Vector4(profile.NameColorR, profile.NameColorG, profile.NameColorB, 1f);
		DrawDjName(nameText, nameColor, profile.NameEffect, 1f);
		if (profile.IsLiveNow)
		{
			DrawLiveBadge(innerWidth);
		}
		else
		{
			ImGui.Dummy(new Vector2(innerWidth, MeasureLiveBadgeHeight()));
		}
		float genreAreaStartY = ImGui.GetCursorPosY();
		if (profile.Genres.Count > 0)
		{
			List<string> displayGenres = profile.Genres.Select(CapitalizeFirstLetter).ToList();
			float totalChipWidth = MeasureChipRowWidth(displayGenres);
			if (totalChipWidth <= innerWidth)
			{
				CenterNextItem(totalChipWidth, innerWidth);
			}
			DrawCappedChipRow(displayGenres, innerWidth, Theme.FixedCyan);
		}
		float genreAreaHeight = MeasureCappedChipRowHeight();
		float genreAreaUsed = ImGui.GetCursorPosY() - genreAreaStartY;
		if (genreAreaUsed < genreAreaHeight)
		{
			ImGui.Dummy(new Vector2(innerWidth, genreAreaHeight - genreAreaUsed));
		}
		ImGui.Spacing();
		float toggleButtonSize = 28f * Scale;
		float toggleGap = 8f * Scale;
		float itemWidth = toggleButtonSize * 2f + toggleGap;
		CenterNextItem(itemWidth, innerWidth);
		DrawDjProfileLikeAndFollowToggles(profile.Id, profile.IsLikedByRequester, profile.IsFollowedByRequester, requesterCharacterName);
		CenterNextItem(itemWidth, innerWidth);
		float cursorPosX = ImGui.GetCursorPosX();
		string likeCountText = profile.LikeCount.ToString();
		ImGui.SetCursorPosX(cursorPosX + (toggleButtonSize - ImGui.CalcTextSize(ImU8String.op_Implicit(likeCountText), false, -1f).X) / 2f);
		ImGui.TextDisabled(ImU8String.op_Implicit(likeCountText));
		string followerCountText = profile.FollowerCount.ToString();
		ImGui.SameLine();
		ImGui.SetCursorPosX(cursorPosX + toggleButtonSize + toggleGap + (toggleButtonSize - ImGui.CalcTextSize(ImU8String.op_Implicit(followerCountText), false, -1f).X) / 2f);
		ImGui.TextDisabled(ImU8String.op_Implicit(followerCountText));
		ImGui.Spacing();
		if (PanelButton.Draw(size: new Vector2(innerWidth, 26f * Scale), id: "##viewDjProfile", iconFont: plugin.Fonts.Icon, icon: (FontAwesomeIcon)61447, text: profile.IsOwnProfile ? "View (You)" : "View Profile", accent: Theme.NeutralAccent))
		{
			plugin.AudioHostClient.Send("GetDjProfileDetail", new GetDjProfileDetailMessage
			{
				Id = profile.Id,
				RequesterCharacterName = requesterCharacterName
			});
			pendingView = ViewMode.DjProfile;
		}
		float contentHeight = ImGui.GetCursorPosY() - contentStartY + 20f;
		measuredDjListCardHeight = Math.Max(measuredDjListCardHeight, contentHeight / Math.Max(Scale, 0.01f));
		Theme.EndCard();
		ImGui.PopID();
	}

	private Vector2 MeasureLivePillSize()
	{
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		float padX = 10f * Scale;
		float padY = 3f * Scale;
		float num = 3f * Scale;
		float dotGap = 5f * Scale;
		Vector2 textSize = ImGui.CalcTextSize(ImU8String.op_Implicit("LIVE"), false, -1f);
		return new Vector2(num * 2f + dotGap + textSize.X + padX * 2f, textSize.Y + padY * 2f);
	}

	private float MeasureLiveBadgeHeight()
	{
		return MeasureLivePillSize().Y;
	}

	private void DrawLivePill()
	{
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c6: Unknown result type (might be due to invalid IL or missing references)
		float padX = 10f * Scale;
		float padY = 3f * Scale;
		float dotRadius = 3f * Scale;
		float dotGap = 5f * Scale;
		Vector2 textSize = ImGui.CalcTextSize(ImU8String.op_Implicit("LIVE"), false, -1f);
		Vector2 badgeSize = new Vector2(dotRadius * 2f + dotGap + textSize.X + padX * 2f, textSize.Y + padY * 2f);
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		Vector2 pos = ImGui.GetCursorScreenPos();
		Vector4 accent = Theme.FixedOrange;
		((ImDrawListPtr)(ref drawList)).AddRectFilled(pos, pos + badgeSize, ImGui.GetColorU32(new Vector4(accent.X, accent.Y, accent.Z, 0.2f)), badgeSize.Y / 2f);
		((ImDrawListPtr)(ref drawList)).AddRect(pos, pos + badgeSize, ImGui.GetColorU32(new Vector4(accent.X, accent.Y, accent.Z, 0.65f)), badgeSize.Y / 2f, (ImDrawFlags)0, 1.2f);
		Vector2 dotCenter = pos + new Vector2(padX + dotRadius, badgeSize.Y / 2f);
		float pulse = 0.6f + 0.4f * MathF.Sin((float)ImGui.GetTime() * 3f);
		((ImDrawListPtr)(ref drawList)).AddCircleFilled(dotCenter, dotRadius * 1.8f, ImGui.GetColorU32(new Vector4(accent.X, accent.Y, accent.Z, pulse * 0.3f)));
		((ImDrawListPtr)(ref drawList)).AddCircleFilled(dotCenter, dotRadius, ImGui.GetColorU32(accent));
		((ImDrawListPtr)(ref drawList)).AddText(pos + new Vector2(padX + dotRadius * 2f + dotGap, padY), ImGui.GetColorU32(accent), ImU8String.op_Implicit("LIVE"));
		ImGui.Dummy(badgeSize);
	}

	private void DrawLiveBadge(float innerWidth)
	{
		CenterNextItem(MeasureLivePillSize().X, innerWidth);
		DrawLivePill();
	}

	private float MeasureChipRowWidth(IReadOnlyList<string> items)
	{
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		float padX = 8f * Scale;
		float gap = 6f * Scale;
		float total = 0f;
		for (int i = 0; i < items.Count; i++)
		{
			total += ImGui.CalcTextSize(ImU8String.op_Implicit(items[i]), false, -1f).X + padX * 2f;
			if (i > 0)
			{
				total += gap;
			}
		}
		return total;
	}

	private void DrawDjProfileLikeAndFollowToggles(string profileId, bool isLikedByRequester, bool isFollowedByRequester, string requesterCharacterName)
	{
		//IL_0152: Unknown result type (might be due to invalid IL or missing references)
		Vector2 buttonSize = new Vector2(28f, 28f) * Scale;
		float gap = 8f * Scale;
		bool num = djProfileLikePending.Contains(profileId);
		Vector4 heartColor = (isLikedByRequester ? Theme.OrangeAccent : Theme.NeutralAccent);
		if (num)
		{
			ImGui.Dummy(buttonSize);
		}
		else if (PanelButton.Draw("##likeDjProfile", plugin.Fonts.Icon, (FontAwesomeIcon)61444, null, buttonSize, heartColor))
		{
			djProfileLikePending.Add(profileId);
			plugin.AudioHostClient.Send("ToggleDjProfileLike", new ToggleDjProfileLikeMessage
			{
				ProfileId = profileId,
				CharacterName = requesterCharacterName
			});
		}
		ImGui.SameLine(0f, gap);
		bool num2 = djProfileFollowPending.Contains(profileId);
		Vector4 bellColor = (isFollowedByRequester ? Theme.OrangeAccent : Theme.NeutralAccent);
		if (num2)
		{
			ImGui.Dummy(buttonSize);
			return;
		}
		if (PanelButton.Draw("##followDjProfile", plugin.Fonts.Icon, (FontAwesomeIcon)61683, null, buttonSize, bellColor))
		{
			djProfileFollowPending.Add(profileId);
			plugin.AudioHostClient.Send("ToggleDjProfileFollow", new ToggleDjProfileFollowMessage
			{
				ProfileId = profileId,
				CharacterName = requesterCharacterName
			});
		}
		if (ImGui.IsItemHovered())
		{
			ImGui.SetTooltip(ImU8String.op_Implicit(isFollowedByRequester ? "Following - notified when they go live" : "Follow - get notified when they go live"));
		}
	}

	private void DrawDjProfileAvatar(string cacheKey, string? avatarBase64, float size, Vector4 frameColor, string frameStyle, IDalamudTextureWrap? overrideTexture = null)
	{
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0218: Unknown result type (might be due to invalid IL or missing references)
		//IL_01bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0142: Unknown result type (might be due to invalid IL or missing references)
		Vector2 avatarSize = new Vector2(size, size);
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		Vector2 origin = ImGui.GetCursorScreenPos();
		float imageRounding = (IsSquareCorneredFrameStyle(frameStyle) ? 0f : 8f);
		for (int i = 3; i >= 1; i--)
		{
			Vector2 offset = new Vector2(0f, (float)i * 1.5f * Scale);
			((ImDrawListPtr)(ref drawList)).AddRectFilled(origin + offset, origin + avatarSize + offset, ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.06f * (float)i)), imageRounding);
		}
		bool hasImage = false;
		if (overrideTexture != null)
		{
			((ImDrawListPtr)(ref drawList)).AddImageRounded(overrideTexture.Handle, origin, origin + avatarSize, Vector2.Zero, Vector2.One, ImGui.GetColorU32(Vector4.One), imageRounding);
			ImGui.Dummy(avatarSize);
			hasImage = true;
		}
		else if (!string.IsNullOrEmpty(avatarBase64))
		{
			bool shouldStartLoad = false;
			bool hasEntry;
			IDalamudTextureWrap texture;
			lock (djProfileImageGate)
			{
				hasEntry = djProfileAvatarCache.TryGetValue(cacheKey, out texture);
				if (!hasEntry)
				{
					shouldStartLoad = djProfileAvatarLoading.Add(cacheKey);
				}
			}
			if (shouldStartLoad)
			{
				LoadDjProfileAvatarAsync(cacheKey, avatarBase64);
			}
			if (hasEntry && texture != null)
			{
				((ImDrawListPtr)(ref drawList)).AddImageRounded(texture.Handle, origin, origin + avatarSize, Vector2.Zero, Vector2.One, ImGui.GetColorU32(Vector4.One), imageRounding);
				ImGui.Dummy(avatarSize);
				hasImage = true;
			}
		}
		if (!hasImage)
		{
			((ImDrawListPtr)(ref drawList)).AddRectFilled(origin, origin + avatarSize, ImGui.GetColorU32(Theme.Background), imageRounding);
			using (plugin.Fonts.IconLarge.PushSafe())
			{
				float placeholderSize = MathF.Min(ImGui.GetFontSize(), size * 0.55f);
				UiHelpers.DrawScaledIcon(drawList, (FontAwesomeIcon)61447, origin + avatarSize / 2f, ImGui.GetColorU32(Theme.NeutralAccent * new Vector4(1f, 1f, 1f, 0.4f)), placeholderSize);
			}
			ImGui.Dummy(avatarSize);
		}
		DrawAvatarFrame(drawList, origin, avatarSize, 8f, frameColor, frameStyle);
	}

	private static bool IsSquareCorneredFrameStyle(string style)
	{
		if (style == "Corners" || style == "Gradient")
		{
			return true;
		}
		return false;
	}

	private void DrawAvatarFrame(ImDrawListPtr drawList, Vector2 origin, Vector2 size, float rounding, Vector4 color, string style)
	{
		//IL_0002: Unknown result type (might be due to invalid IL or missing references)
		//IL_0003: Unknown result type (might be due to invalid IL or missing references)
		float thickness = 3f * Scale;
		float outset = thickness / 2f;
		Vector2 outerMin = origin - new Vector2(outset);
		Vector2 outerMax = origin + size + new Vector2(outset);
		Vector2 outerSize = outerMax - outerMin;
		float r = MathF.Min(rounding + outset, MathF.Min(outerSize.X, outerSize.Y) / 2f);
		uint col = ImGui.GetColorU32(color);
		switch (style)
		{
		case "Dashed":
		{
			for (int m = 0; m < 20; m += 2)
			{
				Vector2 p2 = Theme.RoundedRectPerimeterPoint(outerMin, outerSize, r, (float)m / 20f);
				Vector2 p3 = Theme.RoundedRectPerimeterPoint(outerMin, outerSize, r, ((float)m + 0.6f) / 20f);
				((ImDrawListPtr)(ref drawList)).AddLine(p2, p3, col, thickness);
			}
			break;
		}
		case "Dotted":
		{
			for (int l = 0; l < 28; l++)
			{
				Vector2 pos3 = Theme.RoundedRectPerimeterPoint(outerMin, outerSize, r, (float)l / 28f);
				((ImDrawListPtr)(ref drawList)).AddCircleFilled(pos3, thickness * 0.6f, col);
			}
			break;
		}
		case "Double":
		{
			float farGap = 4f * Scale;
			((ImDrawListPtr)(ref drawList)).AddRect(outerMin, outerMax, col, r, (ImDrawFlags)0, 1.5f * Scale);
			((ImDrawListPtr)(ref drawList)).AddRect(outerMin - new Vector2(farGap), outerMax + new Vector2(farGap), col, r + farGap, (ImDrawFlags)0, 1.5f * Scale);
			break;
		}
		case "Corners":
		{
			float armLength = MathF.Min(outerSize.X, outerSize.Y) * 0.22f;
			DrawCorner(outerMin, new Vector2(1f, 0f), new Vector2(0f, 1f));
			DrawCorner(new Vector2(outerMax.X, outerMin.Y), new Vector2(-1f, 0f), new Vector2(0f, 1f));
			DrawCorner(outerMax, new Vector2(-1f, 0f), new Vector2(0f, -1f));
			DrawCorner(new Vector2(outerMin.X, outerMax.Y), new Vector2(1f, 0f), new Vector2(0f, -1f));
			break;
		}
		case "Gradient":
		{
			uint c1 = ImGui.GetColorU32(new Vector4(MathF.Min(1f, color.X + 0.35f), MathF.Min(1f, color.Y + 0.35f), MathF.Min(1f, color.Z + 0.35f), 1f));
			Vector2 topLeft = outerMin;
			Vector2 topRight = new Vector2(outerMax.X, outerMin.Y);
			Vector2 bottomRight = outerMax;
			Vector2 bottomLeft = new Vector2(outerMin.X, outerMax.Y);
			((ImDrawListPtr)(ref drawList)).AddLine(topLeft, topRight, c1, thickness);
			((ImDrawListPtr)(ref drawList)).AddLine(topRight, bottomRight, col, thickness);
			((ImDrawListPtr)(ref drawList)).AddLine(bottomRight, bottomLeft, c1, thickness);
			((ImDrawListPtr)(ref drawList)).AddLine(bottomLeft, topLeft, col, thickness);
			break;
		}
		case "Glow":
		{
			for (int i2 = 4; i2 >= 1; i2--)
			{
				float haloOutset = (float)i2 * 2.5f * Scale;
				float alpha2 = 0.16f / (float)i2;
				((ImDrawListPtr)(ref drawList)).AddRect(outerMin - new Vector2(haloOutset), outerMax + new Vector2(haloOutset), ImGui.GetColorU32(new Vector4(color.X, color.Y, color.Z, alpha2)), r + haloOutset, (ImDrawFlags)0, thickness);
			}
			((ImDrawListPtr)(ref drawList)).AddRect(outerMin, outerMax, col, r, (ImDrawFlags)0, thickness * 0.7f);
			break;
		}
		case "Pulse":
		{
			float pulse = 0.55f + 0.45f * MathF.Sin((float)ImGui.GetTime() * 2.2f);
			Vector4 pulseColor = new Vector4(color.X, color.Y, color.Z, MathF.Max(0.25f, pulse));
			((ImDrawListPtr)(ref drawList)).AddRect(outerMin, outerMax, ImGui.GetColorU32(pulseColor), r, (ImDrawFlags)0, thickness * 0.7f + pulse * thickness * 0.6f);
			break;
		}
		case "Chase":
		{
			((ImDrawListPtr)(ref drawList)).AddRect(outerMin, outerMax, ImGui.GetColorU32(new Vector4(color.X, color.Y, color.Z, 0.3f)), r, (ImDrawFlags)0, thickness * 0.6f);
			float headT = (float)(ImGui.GetTime() * 0.30000001192092896 % 1.0);
			for (int k = 0; k < 6; k++)
			{
				float t4 = headT - (float)k * 0.02f;
				float alpha = MathF.Pow(1f - (float)k / 6f, 1.5f);
				Vector2 pos2 = Theme.RoundedRectPerimeterPoint(outerMin, outerSize, r, t4);
				float dotRadius = MathF.Max(1.5f, 4f - (float)k * 0.4f) * Scale;
				((ImDrawListPtr)(ref drawList)).AddCircleFilled(pos2, dotRadius, ImGui.GetColorU32(new Vector4(color.X, color.Y, color.Z, alpha)));
			}
			break;
		}
		case "Spin":
		{
			float timeOffset = (float)(ImGui.GetTime() * 0.25 % 1.0);
			Vector4 tint = new Vector4(MathF.Min(1f, color.X + 0.4f), MathF.Min(1f, color.Y + 0.4f), MathF.Min(1f, color.Z + 0.4f), 1f);
			for (int j = 0; j < 40; j++)
			{
				float t2 = (float)j / 40f;
				float t3 = ((float)j + 1f) / 40f;
				float blend = (MathF.Sin((t2 + timeOffset) * (float)Math.PI * 2f) + 1f) / 2f;
				Vector4 segColor = Vector4.Lerp(color, tint, blend);
				Vector2 p0 = Theme.RoundedRectPerimeterPoint(outerMin, outerSize, r, t2);
				Vector2 p1 = Theme.RoundedRectPerimeterPoint(outerMin, outerSize, r, t3);
				((ImDrawListPtr)(ref drawList)).AddLine(p0, p1, ImGui.GetColorU32(segColor), thickness);
			}
			break;
		}
		case "Rainbow":
		{
			Vector3 rainbow = HsvToRgb((float)(ImGui.GetTime() * 0.15 % 1.0), 0.75f, 1f);
			((ImDrawListPtr)(ref drawList)).AddRect(outerMin, outerMax, ImGui.GetColorU32(new Vector4(rainbow.X, rainbow.Y, rainbow.Z, 1f)), r, (ImDrawFlags)0, thickness);
			break;
		}
		case "Sparkle":
		{
			((ImDrawListPtr)(ref drawList)).AddRect(outerMin, outerMax, ImGui.GetColorU32(new Vector4(color.X, color.Y, color.Z, 0.35f)), r, (ImDrawFlags)0, thickness * 0.6f);
			float time = (float)ImGui.GetTime();
			for (int i = 0; i < 8; i++)
			{
				float t = (float)i / 8f;
				float phase = time * 1.3f + (float)i * 1.7f;
				float twinkle = MathF.Max(0f, MathF.Sin(phase));
				if (!(twinkle <= 0.05f))
				{
					Vector2 pos = Theme.RoundedRectPerimeterPoint(outerMin, outerSize, r, t);
					float radius = (1.5f + twinkle * 2.5f) * Scale;
					((ImDrawListPtr)(ref drawList)).AddCircleFilled(pos, radius, ImGui.GetColorU32(new Vector4(1f, 1f, 1f, twinkle * 0.9f)));
					((ImDrawListPtr)(ref drawList)).AddCircleFilled(pos, radius * 0.5f, col);
				}
			}
			break;
		}
		default:
			((ImDrawListPtr)(ref drawList)).AddRect(outerMin, outerMax, col, r, (ImDrawFlags)0, thickness);
			break;
		}
	}

	private static Vector3 HsvToRgb(float h, float s, float v)
	{
		int i = (int)(h * 6f);
		float f = h * 6f - (float)i;
		float p = v * (1f - s);
		float q = v * (1f - f * s);
		float t = v * (1f - (1f - f) * s);
		return ((i % 6 + 6) % 6) switch
		{
			0 => new Vector3(v, t, p), 
			1 => new Vector3(q, v, p), 
			2 => new Vector3(p, v, t), 
			3 => new Vector3(p, q, v), 
			4 => new Vector3(t, p, v), 
			_ => new Vector3(v, p, q), 
		};
	}

	private async Task LoadDjProfileAvatarAsync(string profileId, string avatarBase64)
	{
		IDalamudTextureWrap wrap = null;
		try
		{
			byte[] bytes = Convert.FromBase64String(avatarBase64);
			wrap = await Plugin.TextureProvider.CreateFromImageAsync((ReadOnlyMemory<byte>)bytes, (string)null, default(CancellationToken));
		}
		catch
		{
		}
		lock (djProfileImageGate)
		{
			djProfileAvatarCache[profileId] = wrap;
			djProfileAvatarLoading.Remove(profileId);
		}
	}

	private void DrawDjProfileBanner(string profileId, string? bannerBase64, float width, float height)
	{
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		Vector2 bannerSize = new Vector2(width, height);
		bool shouldStartLoad = false;
		bool hasTexture;
		IDalamudTextureWrap texture;
		lock (djProfileImageGate)
		{
			hasTexture = djProfileBannerTextureForId == profileId;
			texture = djProfileBannerTexture;
			if (!string.IsNullOrEmpty(bannerBase64) && djProfileBannerTextureForId != profileId && !djProfileBannerLoading)
			{
				djProfileBannerLoading = true;
				shouldStartLoad = true;
			}
		}
		if (shouldStartLoad)
		{
			LoadDjProfileBannerAsync(profileId, bannerBase64);
		}
		if (hasTexture && texture != null)
		{
			ImGui.Image(texture.Handle, bannerSize);
			return;
		}
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		Vector2 origin = ImGui.GetCursorScreenPos();
		((ImDrawListPtr)(ref drawList)).AddRectFilled(origin, origin + bannerSize, ImGui.GetColorU32(Theme.Background), 4f);
		ImGui.Dummy(bannerSize);
	}

	private async Task LoadDjProfileBannerAsync(string profileId, string bannerBase64)
	{
		IDalamudTextureWrap wrap = null;
		try
		{
			byte[] bytes = Convert.FromBase64String(bannerBase64);
			wrap = await Plugin.TextureProvider.CreateFromImageAsync((ReadOnlyMemory<byte>)bytes, (string)null, default(CancellationToken));
		}
		catch
		{
		}
		lock (djProfileImageGate)
		{
			((IDisposable)djProfileBannerTexture)?.Dispose();
			djProfileBannerTexture = wrap;
			djProfileBannerTextureForId = profileId;
			djProfileBannerLoading = false;
		}
	}

	private void DrawAvailabilityStrip(List<DjAvailabilityDayDto> availability, bool readOnly)
	{
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_022c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0256: Unknown result type (might be due to invalid IL or missing references)
		//IL_012c: Unknown result type (might be due to invalid IL or missing references)
		float boxSize = 32f * Scale;
		float gap = 6f * Scale;
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		for (int i = 0; i < 7 && i < availability.Count; i++)
		{
			if (i > 0)
			{
				ImGui.SameLine(0f, gap);
			}
			DjAvailabilityDayDto day = availability[i];
			if (readOnly)
			{
				Vector2 pos = ImGui.GetCursorScreenPos();
				Vector2 boxVec = new Vector2(boxSize, boxSize);
				Vector4 color = (day.IsAvailable ? Theme.FixedCyan : new Vector4(Theme.Text.X, Theme.Text.Y, Theme.Text.Z, 0.2f));
				((ImDrawListPtr)(ref drawList)).AddRectFilled(pos, pos + boxVec, ImGui.GetColorU32(color), 4f);
				Vector2 labelSize = ImGui.CalcTextSize(ImU8String.op_Implicit(DjAvailabilityDayLabels[i]), false, -1f);
				((ImDrawListPtr)(ref drawList)).AddText(pos + (boxVec - labelSize) / 2f, ImGui.GetColorU32(Theme.Background), ImU8String.op_Implicit(DjAvailabilityDayLabels[i]));
				ImGui.Dummy(boxVec);
				if (day.IsAvailable && !string.IsNullOrWhiteSpace(day.TimeNote) && ImGui.IsItemHovered())
				{
					ImGui.SetTooltip(ImU8String.op_Implicit(day.TimeNote));
				}
			}
			else
			{
				ImGui.PushID((IntPtr)i);
				Vector4 accent = (day.IsAvailable ? Theme.CyanAccent : Theme.NeutralAccent);
				if (PanelButton.Draw("##dayToggle", null, null, DjAvailabilityDayLabels[i], new Vector2(boxSize, boxSize), accent))
				{
					day.IsAvailable = !day.IsAvailable;
				}
				ImGui.PopID();
			}
		}
		if (readOnly || !availability.Any((DjAvailabilityDayDto d) => d.IsAvailable))
		{
			return;
		}
		ImGui.Spacing();
		ImU8String val2 = default(ImU8String);
		for (int i2 = 0; i2 < 7 && i2 < availability.Count; i2++)
		{
			if (availability[i2].IsAvailable)
			{
				ImGui.PushID((IntPtr)i2);
				ImGui.SetNextItemWidth(200f * Scale);
				string note = availability[i2].TimeNote ?? string.Empty;
				ImU8String val = ImU8String.op_Implicit("##dayNote");
				((ImU8String)(ref val2))._002Ector(33, 1);
				((ImU8String)(ref val2)).AppendFormatted<string>(DjAvailabilityDayLabels[i2]);
				((ImU8String)(ref val2)).AppendLiteral(" time (optional, e.g. 8-10pm EST)");
				if (ImGui.InputTextWithHint(val, val2, ref note, 40, (ImGuiInputTextFlags)0, (ImGuiInputTextCallbackDelegate)null))
				{
					availability[i2].TimeNote = note;
				}
				ImGui.PopID();
			}
		}
	}

	private void DrawDjProfileBody()
	{
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00de: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0397: Unknown result type (might be due to invalid IL or missing references)
		//IL_056f: Unknown result type (might be due to invalid IL or missing references)
		DjProfileDetailSnapshotMessage detail = plugin.AudioHostClient.LatestDjProfileDetail;
		if (detail == null)
		{
			ImGui.TextDisabled(ImU8String.op_Implicit("Loading profile..."));
			return;
		}
		if (!string.IsNullOrEmpty(detail.Error) || detail.Profile == null)
		{
			ImGui.TextColored(ref Theme.OrangeAccent, ImU8String.op_Implicit(detail.Error ?? "That profile isn't available."));
			return;
		}
		DjProfileDetailDto profile = detail.Profile;
		float contentWidth = ImGui.GetContentRegionAvail().X;
		float bannerHeight = contentWidth * 0.19433594f;
		Vector4 detailFrameColor = new Vector4(profile.FrameColorR, profile.FrameColorG, profile.FrameColorB, 1f);
		float baseX = ImGui.GetCursorPosX();
		Vector2 beforeBannerPos = ImGui.GetCursorPos();
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		DrawDjProfileBanner(profile.Id, profile.BannerBase64, contentWidth, bannerHeight);
		Vector2 scrimTop = cursorScreenPos + new Vector2(0f, bannerHeight * 0.55f);
		Vector2 scrimBottom = cursorScreenPos + new Vector2(contentWidth, bannerHeight);
		ImDrawListPtr windowDrawList = ImGui.GetWindowDrawList();
		((ImDrawListPtr)(ref windowDrawList)).AddRectFilledMultiColor(scrimTop, scrimBottom, 0u, 0u, ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.55f)), ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.55f)));
		float avatarSize = 170f * Scale;
		float leftPad = 16f * Scale;
		float leftColumnX = beforeBannerPos.X + leftPad;
		float avatarTopY = beforeBannerPos.Y + bannerHeight - avatarSize / 2f;
		float avatarBottomY = avatarTopY + avatarSize;
		ImGui.SetCursorPos(new Vector2(leftColumnX, avatarTopY));
		Vector2 avatarScreenPos = ImGui.GetCursorScreenPos();
		DrawAvatarGlow(avatarScreenPos, avatarSize, detailFrameColor, profile.IsLiveNow);
		DrawDjProfileAvatar(profile.Id, profile.AvatarBase64, avatarSize, detailFrameColor, profile.FrameStyle);
		float columnGap = 20f * Scale;
		float rightColumnX = leftColumnX + avatarSize + columnGap;
		float rightColumnWidth = MathF.Max(120f * Scale, beforeBannerPos.X + contentWidth - rightColumnX);
		float nameLineHeight;
		using (plugin.Fonts.Header.PushSafe())
		{
			nameLineHeight = ImGui.GetFontSize() * 1.6f;
		}
		float nameRowY = avatarBottomY - nameLineHeight - 4f * Scale;
		ImGui.SetCursorPos(new Vector2(rightColumnX, nameRowY));
		DrawDjName(color: new Vector4(profile.NameColorR, profile.NameColorG, profile.NameColorB, 1f), text: profile.DjName, effect: profile.NameEffect, fontScale: 1.6f);
		float actionWidth = (profile.IsOwnProfile ? 228f : 110f) * Scale;
		ImGui.SameLine(baseX + contentWidth - actionWidth);
		ImGui.SetCursorPosY(nameRowY);
		DrawDjProfileActionButtons(profile);
		float num = rightColumnX - baseX;
		ImGui.SetCursorPos(new Vector2(rightColumnX, nameRowY + nameLineHeight + 4f * Scale));
		ImGui.Indent(num);
		IPlayerCharacter localPlayer = Plugin.ObjectTable.LocalPlayer;
		DrawDjProfileLikeAndFollowToggles(requesterCharacterName: ((localPlayer != null) ? ((IGameObject)localPlayer).Name.TextValue : null) ?? string.Empty, profileId: profile.Id, isLikedByRequester: profile.IsLikedByRequester, isFollowedByRequester: profile.IsFollowedByRequester);
		ImU8String val = default(ImU8String);
		((ImU8String)(ref val))._002Ector(17, 4);
		((ImU8String)(ref val)).AppendFormatted<int>(profile.LikeCount);
		((ImU8String)(ref val)).AppendLiteral(" like");
		((ImU8String)(ref val)).AppendFormatted<string>((profile.LikeCount == 1) ? "" : "s");
		((ImU8String)(ref val)).AppendLiteral(" · ");
		((ImU8String)(ref val)).AppendFormatted<int>(profile.FollowerCount);
		((ImU8String)(ref val)).AppendLiteral(" follower");
		((ImU8String)(ref val)).AppendFormatted<string>((profile.FollowerCount == 1) ? "" : "s");
		ImGui.TextDisabled(val);
		ImGui.Spacing();
		if (profile.IsLiveNow)
		{
			DrawLivePill();
			ImGui.SameLine(0f, 8f * Scale);
			if (PanelButton.Draw("##joinFromDjProfile", plugin.Fonts.Icon, (FontAwesomeIcon)62198, "Join", new Vector2(90f, 22f) * Scale, Theme.NeutralAccent))
			{
				ConnectToRoom(profile.LiveRoomCode ?? string.Empty, string.Empty);
			}
			ImGui.Spacing();
		}
		DrawSleekDivider(rightColumnWidth, detailFrameColor);
		if (!string.IsNullOrWhiteSpace(profile.Bio))
		{
			ImGui.Spacing();
			DrawDjProfileBioPanel(profile.Bio, rightColumnWidth, detailFrameColor);
		}
		ImGui.Spacing();
		ImGui.Spacing();
		DrawDjProfileStatsRow(profile, rightColumnWidth);
		ImGui.Unindent(num);
		float rightColumnEndY = ImGui.GetCursorPosY();
		float availabilityWidth = MathF.Min(avatarSize + 30f * Scale, rightColumnX - beforeBannerPos.X - 8f * Scale);
		float num2 = leftColumnX + (avatarSize - availabilityWidth) / 2f;
		float availabilityIndent = num2 - baseX;
		ImGui.SetCursorPos(new Vector2(num2, avatarBottomY + 12f * Scale));
		ImGui.Indent(availabilityIndent);
		DrawAvailabilityMiniList(profile.Availability, availabilityWidth, detailFrameColor);
		ImGui.Unindent(availabilityIndent);
		float leftColumnEndY = ImGui.GetCursorPosY();
		ImGui.SetCursorPos(new Vector2(beforeBannerPos.X, MathF.Max(rightColumnEndY, leftColumnEndY) + 8f * Scale));
		if (djProfileDeleteResult != null && !djProfileDeleteResult.Success)
		{
			ImU8String val2 = default(ImU8String);
			((ImU8String)(ref val2))._002Ector(17, 1);
			((ImU8String)(ref val2)).AppendLiteral("Couldn't delete: ");
			((ImU8String)(ref val2)).AppendFormatted<string>(djProfileDeleteResult.Error ?? "unknown error");
			ImGui.TextColored(ref Theme.OrangeAccent, val2);
		}
		DrawDjProfileReportPopup(profile.Id);
	}

	private void DrawAvatarGlow(Vector2 avatarScreenPos, float avatarSize, Vector4 color, bool isLive)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		Vector2 center = avatarScreenPos + new Vector2(avatarSize / 2f);
		float baseRadius = avatarSize / 2f;
		float pulse = (isLive ? (0.75f + 0.25f * MathF.Sin((float)ImGui.GetTime() * 2.4f)) : 1f);
		int layers = (isLive ? 5 : 3);
		float maxOutset = (isLive ? 26f : 14f) * Scale;
		float baseAlpha = (isLive ? 0.1f : 0.06f);
		for (int i = layers; i >= 1; i--)
		{
			float t = (float)i / (float)layers;
			float radius = baseRadius + maxOutset * t;
			float alpha = baseAlpha * (1f - t + 0.15f) * pulse;
			((ImDrawListPtr)(ref drawList)).AddCircleFilled(center, radius, ImGui.GetColorU32(new Vector4(color.X, color.Y, color.Z, alpha)));
		}
	}

	private void DrawDjProfileColumnLabel(string text, Vector4 accent, float? centerWidth = null)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		Vector2 textSize = ImGui.CalcTextSize(ImU8String.op_Implicit(text), false, -1f);
		if (centerWidth.HasValue)
		{
			float width = centerWidth.GetValueOrDefault();
			CenterNextItem(textSize.X, width);
		}
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		Vector2 pos = ImGui.GetCursorScreenPos();
		((ImDrawListPtr)(ref drawList)).AddText(pos, ImGui.GetColorU32(accent), ImU8String.op_Implicit(text));
		float underlineGap = 3f * Scale;
		float underlineWidth = MathF.Min(textSize.X, 26f * Scale);
		float underlineY = pos.Y + textSize.Y + underlineGap;
		((ImDrawListPtr)(ref drawList)).AddLine(new Vector2(pos.X, underlineY), new Vector2(pos.X + underlineWidth, underlineY), ImGui.GetColorU32(new Vector4(accent.X, accent.Y, accent.Z, 0.8f)), 2f * Scale);
		ImGui.Dummy(new Vector2(textSize.X, textSize.Y + underlineGap + 2f * Scale));
	}

	private void DrawDjProfileBioPanel(string bio, float width, Vector4 accent)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		float padX = 12f * Scale;
		float padY = 10f * Scale;
		Vector2 pos = ImGui.GetCursorScreenPos();
		((ImDrawListPtr)(ref drawList)).ChannelsSplit(2);
		((ImDrawListPtr)(ref drawList)).ChannelsSetCurrent(1);
		ImGui.SetCursorScreenPos(pos + new Vector2(padX, padY));
		ImGui.PushTextWrapPos(pos.X + width - padX);
		ImGui.TextWrapped(ImU8String.op_Implicit(bio));
		ImGui.PopTextWrapPos();
		float y = ImGui.GetCursorScreenPos().Y;
		((ImDrawListPtr)(ref drawList)).ChannelsSetCurrent(0);
		float panelHeight = y - pos.Y + padY;
		((ImDrawListPtr)(ref drawList)).AddRectFilled(pos, pos + new Vector2(width, panelHeight), ImGui.GetColorU32(new Vector4(accent.X, accent.Y, accent.Z, 0.07f)), 8f * Scale);
		((ImDrawListPtr)(ref drawList)).AddRect(pos, pos + new Vector2(width, panelHeight), ImGui.GetColorU32(new Vector4(accent.X, accent.Y, accent.Z, 0.3f)), 8f * Scale, (ImDrawFlags)0, 1f);
		((ImDrawListPtr)(ref drawList)).ChannelsMerge();
		ImGui.SetCursorScreenPos(new Vector2(pos.X, pos.Y + panelHeight));
	}

	private void DrawDjProfileStatsRow(DjProfileDetailDto profile, float rowWidth)
	{
		bool hasGenres = profile.Genres.Count > 0;
		bool hasVenues = profile.SavedVenues.Count > 0;
		bool hasAetherphone = !string.IsNullOrWhiteSpace(profile.AetherphoneNumber);
		float gap;
		float slotWidth;
		Vector2 rowStartLocalPos;
		float maxSlotHeight;
		if (hasGenres || hasVenues || hasAetherphone)
		{
			gap = 20f * Scale;
			slotWidth = (rowWidth - gap * 2f) / 3f;
			rowStartLocalPos = ImGui.GetCursorPos();
			Vector2 rowStartScreenPos = ImGui.GetCursorScreenPos();
			maxSlotHeight = 0f;
			DrawSlot(0, hasGenres, "GENRES", Theme.FixedCyan, profile.Genres.Select(CapitalizeFirstLetter).ToList(), null, null);
			DrawSlot(1, hasVenues, "VENUES", Theme.FixedOrange, null, null, profile.SavedVenues);
			DrawSlot(2, hasAetherphone, "AETHERPHONE #", Theme.FixedCyan, null, profile.AetherphoneNumber, null);
			for (int i = 0; i < 2; i++)
			{
				float dividerX = rowStartScreenPos.X + (float)(i + 1) * slotWidth + (float)i * gap + gap / 2f;
				DrawSleekVerticalDivider(new Vector2(dividerX, rowStartScreenPos.Y), maxSlotHeight, Theme.Border);
			}
			ImGui.SetCursorPos(new Vector2(rowStartLocalPos.X, rowStartLocalPos.Y + maxSlotHeight));
		}
		void DrawSlot(int index, bool has, string label, Vector4 accent, List<string>? chips, string? copyValue, List<SavedVenueDto>? venueChips)
		{
			ImGui.SetCursorPos(new Vector2(rowStartLocalPos.X + (float)index * (slotWidth + gap), rowStartLocalPos.Y));
			ImGui.BeginGroup();
			if (has)
			{
				DrawDjProfileColumnLabel(label, accent);
				ImGui.Spacing();
				if (chips != null)
				{
					DrawChipRow(chips, slotWidth, accent);
				}
				else if (venueChips != null)
				{
					DrawVenueChipRow(venueChips, slotWidth, accent);
				}
				else if (copyValue != null)
				{
					DrawClickToCopyChip(copyValue, accent);
				}
			}
			else
			{
				ImGui.Dummy(new Vector2(slotWidth, 1f));
			}
			ImGui.EndGroup();
			maxSlotHeight = MathF.Max(maxSlotHeight, ImGui.GetItemRectSize().Y);
		}
	}

	private void DrawSleekVerticalDivider(Vector2 topScreenPos, float height, Vector4 color)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		for (int i = 0; i < 24; i++)
		{
			float t0 = (float)i / 24f;
			float t1 = (float)(i + 1) / 24f;
			float num = 1f - MathF.Abs(t0 * 2f - 1f);
			float alpha1 = 1f - MathF.Abs(t1 * 2f - 1f);
			float ya = topScreenPos.Y + t0 * height;
			float yb = topScreenPos.Y + t1 * height;
			float segAlpha = (num + alpha1) / 2f * 0.85f;
			((ImDrawListPtr)(ref drawList)).AddLine(new Vector2(topScreenPos.X, ya), new Vector2(topScreenPos.X, yb), ImGui.GetColorU32(new Vector4(color.X, color.Y, color.Z, segAlpha)), 1.5f * Scale);
		}
	}

	private void DrawDjProfileActionButtons(DjProfileDetailDto profile)
	{
		//IL_01a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		if (profile.IsOwnProfile)
		{
			if (PanelButton.Draw("##editDjProfile", plugin.Fonts.Icon, (FontAwesomeIcon)61508, "Edit", new Vector2(110f, 28f) * Scale, Theme.NeutralAccent))
			{
				SeedDjEditBuffersFrom(profile);
				editingDjProfileId = profile.Id;
				viewBeforeDjProfileEdit = ViewMode.DjProfile;
				pendingView = ViewMode.DjProfileEdit;
			}
			ImGui.SameLine();
			if (djProfileDeleteSending)
			{
				ImGui.TextDisabled(ImU8String.op_Implicit("Deleting..."));
			}
			else if (PanelButton.Draw("##deleteDjProfile", plugin.Fonts.Icon, (FontAwesomeIcon)61944, "Delete", new Vector2(110f, 28f) * Scale, Theme.OrangeAccent))
			{
				djProfileDeleteSending = true;
				djProfileDeleteResult = null;
				AudioHostClient audioHostClient = plugin.AudioHostClient;
				DeleteDjProfileMessage obj = new DeleteDjProfileMessage
				{
					Id = profile.Id
				};
				IPlayerCharacter localPlayer = Plugin.ObjectTable.LocalPlayer;
				obj.CharacterName = ((localPlayer != null) ? ((IGameObject)localPlayer).Name.TextValue : null) ?? string.Empty;
				audioHostClient.Send("DeleteDjProfile", obj);
			}
		}
		else if (PanelButton.Draw("##reportDjProfile", plugin.Fonts.Icon, (FontAwesomeIcon)61476, "Report", new Vector2(110f, 28f) * Scale, Theme.OrangeAccent))
		{
			djProfileReportReasonBuffer = string.Empty;
			djProfileReportSendResult = null;
			ImGui.OpenPopup(ImU8String.op_Implicit("##reportDjProfilePopup"), (ImGuiPopupFlags)0);
		}
	}

	private void DrawDjProfileReportPopup(string profileId)
	{
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_010d: Unknown result type (might be due to invalid IL or missing references)
		//IL_015c: Unknown result type (might be due to invalid IL or missing references)
		//IL_025d: Unknown result type (might be due to invalid IL or missing references)
		//IL_029f: Unknown result type (might be due to invalid IL or missing references)
		if (!ImGui.BeginPopup(ImU8String.op_Implicit("##reportDjProfilePopup"), (ImGuiWindowFlags)0))
		{
			return;
		}
		ImGui.SetWindowFontScale(Scale);
		ImGui.TextColored(ref Theme.OrangeAccent, ImU8String.op_Implicit("Report This Profile"));
		ImGui.TextDisabled(ImU8String.op_Implicit("Sends this profile and your character name to the developer -"));
		ImGui.TextDisabled(ImU8String.op_Implicit("only use this for actual abuse."));
		ImGui.Spacing();
		ImGui.TextDisabled(ImU8String.op_Implicit("What's wrong? (required)"));
		ImGui.PushStyleVar((ImGuiStyleVar)12, 1f);
		ImGui.PushStyleColor((ImGuiCol)7, Theme.Background);
		ImGui.PushStyleColor((ImGuiCol)8, new Vector4(0.16f, 0.16f, 0.2f, 1f));
		ImGui.PushStyleColor((ImGuiCol)9, new Vector4(Theme.NeutralAccent.X, Theme.NeutralAccent.Y, Theme.NeutralAccent.Z, 0.25f));
		ImGui.PushStyleColor((ImGuiCol)5, new Vector4(Theme.NeutralAccent.X, Theme.NeutralAccent.Y, Theme.NeutralAccent.Z, 0.6f));
		ImGui.SetNextItemWidth(280f * Scale);
		ImGui.InputTextMultiline(ImU8String.op_Implicit("##reportDjProfileReason"), ref djProfileReportReasonBuffer, 500, new Vector2(280f, 60f) * Scale, (ImGuiInputTextFlags)0, (ImGuiInputTextCallbackDelegate)null);
		ImGui.PopStyleColor(3);
		ImGui.PopStyleVar();
		ImGui.Spacing();
		if (djProfileReportSending)
		{
			ImGui.TextDisabled(ImU8String.op_Implicit("Sending..."));
		}
		else if (PanelButton.Draw("##reportDjProfileSend", null, null, "Send Report", new Vector2(160f, 28f) * Scale, Theme.OrangeAccent))
		{
			if (string.IsNullOrWhiteSpace(djProfileReportReasonBuffer))
			{
				djProfileReportSendResult = new DjProfileReportAckMessage
				{
					Accepted = false,
					Error = "Please describe what's wrong first."
				};
			}
			else
			{
				djProfileReportSending = true;
				djProfileReportSendResult = null;
				AudioHostClient audioHostClient = plugin.AudioHostClient;
				SubmitDjProfileReportMessage obj = new SubmitDjProfileReportMessage
				{
					ProfileId = profileId,
					Reason = djProfileReportReasonBuffer
				};
				IPlayerCharacter localPlayer = Plugin.ObjectTable.LocalPlayer;
				obj.ReporterCharacterName = ((localPlayer != null) ? ((IGameObject)localPlayer).Name.TextValue : null) ?? string.Empty;
				audioHostClient.Send("ReportDjProfile", obj);
			}
		}
		if (djProfileReportSendResult != null)
		{
			ImGui.Spacing();
			if (djProfileReportSendResult.Accepted)
			{
				ImGui.TextColored(ref Theme.CyanAccent, ImU8String.op_Implicit("Reported - thank you."));
			}
			else
			{
				ImU8String val = default(ImU8String);
				((ImU8String)(ref val))._002Ector(15, 1);
				((ImU8String)(ref val)).AppendLiteral("Couldn't send: ");
				((ImU8String)(ref val)).AppendFormatted<string>(djProfileReportSendResult.Error ?? "unknown error");
				ImGui.TextColored(ref Theme.OrangeAccent, val);
			}
		}
		ImGui.EndPopup();
	}

	private void DrawSingleChip(string text, Vector4 accent, float padX, float padY)
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		float lineHeight = ImGui.GetTextLineHeight() + padY * 2f;
		Vector2 chipSize = new Vector2(ImGui.CalcTextSize(ImU8String.op_Implicit(text), false, -1f).X + padX * 2f, lineHeight);
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		Vector2 pos = ImGui.GetCursorScreenPos();
		((ImDrawListPtr)(ref drawList)).AddRectFilled(pos, pos + chipSize, ImGui.GetColorU32(new Vector4(accent.X, accent.Y, accent.Z, 0.18f)), lineHeight / 2f);
		((ImDrawListPtr)(ref drawList)).AddText(pos + new Vector2(padX, padY), ImGui.GetColorU32(accent), ImU8String.op_Implicit(text));
		ImGui.Dummy(chipSize);
	}

	private void DrawChipRow(IReadOnlyList<string> items, float maxWidth, Vector4 accent)
	{
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		if (items.Count == 0)
		{
			return;
		}
		float padX = 8f * Scale;
		float padY = 3f * Scale;
		float gap = 6f * Scale;
		float usedWidth = 0f;
		bool isFirstOnLine = true;
		foreach (string item2 in items)
		{
			string item = TruncateToWidth(item2, maxWidth - padX * 2f);
			float chipWidth = ImGui.CalcTextSize(ImU8String.op_Implicit(item), false, -1f).X + padX * 2f;
			if (!isFirstOnLine && usedWidth + gap + chipWidth > maxWidth)
			{
				isFirstOnLine = true;
				usedWidth = 0f;
			}
			if (!isFirstOnLine)
			{
				ImGui.SameLine(0f, gap);
			}
			DrawSingleChip(item, accent, padX, padY);
			usedWidth = (isFirstOnLine ? 0f : (usedWidth + gap)) + chipWidth;
			isFirstOnLine = false;
		}
	}

	private static string FormatVenueAddress(SavedVenueDto v)
	{
		List<string> parts = new List<string>();
		if (!string.IsNullOrWhiteSpace(v.DataCenter))
		{
			parts.Add(v.DataCenter);
		}
		string worldLine = string.Join(", ", new string[2] { v.World, v.HousingArea }.Where((string s) => !string.IsNullOrWhiteSpace(s)));
		if (!string.IsNullOrWhiteSpace(worldLine))
		{
			parts.Add(worldLine);
		}
		string plotLine = string.Join(", ", new string[2]
		{
			(!string.IsNullOrWhiteSpace(v.Ward)) ? ("Ward " + v.Ward + ((v.IsApartment && v.Subdivision) ? " (Subdivision)" : "")) : null,
			string.IsNullOrWhiteSpace(v.Plot) ? null : (v.IsApartment ? ("Apartment " + v.Plot) : ("Plot " + v.Plot))
		}.Where((string s) => s != null));
		if (!string.IsNullOrWhiteSpace(plotLine))
		{
			parts.Add(plotLine);
		}
		if (parts.Count <= 0)
		{
			return "(no address on file)";
		}
		return string.Join(" - ", parts);
	}

	private void DrawVenueChip(SavedVenueDto venue, Vector4 accent, float padX, float padY)
	{
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		float lineHeight = ImGui.GetTextLineHeight() + padY * 2f;
		Vector2 chipSize = new Vector2(ImGui.CalcTextSize(ImU8String.op_Implicit(venue.Name), false, -1f).X + padX * 2f, lineHeight);
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		Vector2 pos = ImGui.GetCursorScreenPos();
		((ImDrawListPtr)(ref drawList)).AddRectFilled(pos, pos + chipSize, ImGui.GetColorU32(new Vector4(accent.X, accent.Y, accent.Z, 0.18f)), lineHeight / 2f);
		((ImDrawListPtr)(ref drawList)).AddText(pos + new Vector2(padX, padY), ImGui.GetColorU32(accent), ImU8String.op_Implicit(venue.Name));
		ImGui.InvisibleButton(ImU8String.op_Implicit("##venueChip"), chipSize, (ImGuiButtonFlags)0);
		if (ImGui.IsItemHovered())
		{
			ImGui.SetTooltip(ImU8String.op_Implicit(FormatVenueAddress(venue)));
		}
	}

	private void DrawVenueChipRow(IReadOnlyList<SavedVenueDto> venues, float maxWidth, Vector4 accent)
	{
		//IL_00ef: Unknown result type (might be due to invalid IL or missing references)
		if (venues.Count == 0)
		{
			return;
		}
		float padX = 8f * Scale;
		float padY = 3f * Scale;
		float gap = 6f * Scale;
		float usedWidth = 0f;
		bool isFirstOnLine = true;
		for (int i = 0; i < venues.Count; i++)
		{
			SavedVenueDto venue = venues[i];
			string truncatedName = TruncateToWidth(venue.Name, maxWidth - padX * 2f);
			SavedVenueDto displayVenue = ((truncatedName == venue.Name) ? venue : new SavedVenueDto
			{
				Id = venue.Id,
				Name = truncatedName,
				DataCenter = venue.DataCenter,
				World = venue.World,
				HousingArea = venue.HousingArea,
				Ward = venue.Ward,
				Plot = venue.Plot,
				IsApartment = venue.IsApartment,
				Subdivision = venue.Subdivision
			});
			float chipWidth = ImGui.CalcTextSize(ImU8String.op_Implicit(truncatedName), false, -1f).X + padX * 2f;
			if (!isFirstOnLine && usedWidth + gap + chipWidth > maxWidth)
			{
				isFirstOnLine = true;
				usedWidth = 0f;
			}
			if (!isFirstOnLine)
			{
				ImGui.SameLine(0f, gap);
			}
			ImGui.PushID((IntPtr)i);
			DrawVenueChip(displayVenue, accent, padX, padY);
			ImGui.PopID();
			usedWidth = (isFirstOnLine ? 0f : (usedWidth + gap)) + chipWidth;
			isFirstOnLine = false;
		}
	}

	private float MeasureCappedChipRowHeight()
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		float num = ImGui.GetTextLineHeight() + 6f * Scale;
		ImGuiStylePtr style = ImGui.GetStyle();
		float lineGap = ((ImGuiStylePtr)(ref style)).ItemSpacing.Y;
		return num * 2f + lineGap * 1f;
	}

	private void DrawCappedChipRow(IReadOnlyList<string> items, float maxWidth, Vector4 accent)
	{
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_011e: Unknown result type (might be due to invalid IL or missing references)
		if (items.Count == 0)
		{
			return;
		}
		float padX = 8f * Scale;
		float padY = 3f * Scale;
		float gap = 6f * Scale;
		float[] chipWidths = new float[items.Count];
		float[] usedWidthAfter = new float[items.Count];
		int line = 0;
		float usedWidth = 0f;
		int shownCount = items.Count;
		for (int i = 0; i < items.Count; i++)
		{
			chipWidths[i] = ImGui.CalcTextSize(ImU8String.op_Implicit(items[i]), false, -1f).X + padX * 2f;
			float widthWithGap = ((usedWidth == 0f) ? chipWidths[i] : (usedWidth + gap + chipWidths[i]));
			if (widthWithGap > maxWidth)
			{
				line++;
				if (line >= 2)
				{
					shownCount = i;
					break;
				}
				usedWidth = chipWidths[i];
			}
			else
			{
				usedWidth = widthWithGap;
			}
			usedWidthAfter[i] = usedWidth;
		}
		string moreLabel = null;
		if (shownCount < items.Count)
		{
			while (shownCount > 0)
			{
				moreLabel = $"+{items.Count - shownCount}";
				if (ImGui.CalcTextSize(ImU8String.op_Implicit(moreLabel), false, -1f).X + padX * 2f + gap <= maxWidth - usedWidthAfter[shownCount - 1])
				{
					break;
				}
				shownCount--;
			}
			if (shownCount == 0)
			{
				moreLabel = $"+{items.Count}";
			}
		}
		float lineUsedWidth = 0f;
		bool isFirstOnLine = true;
		for (int j = 0; j < shownCount; j++)
		{
			if (!isFirstOnLine && lineUsedWidth + gap + chipWidths[j] > maxWidth)
			{
				isFirstOnLine = true;
				lineUsedWidth = 0f;
			}
			if (!isFirstOnLine)
			{
				ImGui.SameLine(0f, gap);
			}
			DrawSingleChip(items[j], accent, padX, padY);
			lineUsedWidth = (isFirstOnLine ? 0f : (lineUsedWidth + gap)) + chipWidths[j];
			isFirstOnLine = false;
		}
		if (moreLabel != null)
		{
			if (shownCount > 0)
			{
				ImGui.SameLine(0f, gap);
			}
			DrawSingleChip(moreLabel, accent, padX, padY);
		}
	}

	private void DrawSleekDivider(float width, Vector4 color)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		Vector2 pos = ImGui.GetCursorScreenPos();
		for (int i = 0; i < 24; i++)
		{
			float t0 = (float)i / 24f;
			float t1 = (float)(i + 1) / 24f;
			float num = 1f - MathF.Abs(t0 * 2f - 1f);
			float alpha1 = 1f - MathF.Abs(t1 * 2f - 1f);
			float xa = pos.X + t0 * width;
			float xb = pos.X + t1 * width;
			float segAlpha = (num + alpha1) / 2f * 0.85f;
			((ImDrawListPtr)(ref drawList)).AddLine(new Vector2(xa, pos.Y), new Vector2(xb, pos.Y), ImGui.GetColorU32(new Vector4(color.X, color.Y, color.Z, segAlpha)), 1.5f * Scale);
		}
		ImGui.Dummy(new Vector2(width, 2f * Scale));
	}

	private void DrawAvailabilityMiniList(List<DjAvailabilityDayDto> availability, float width, Vector4 accent)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0226: Unknown result type (might be due to invalid IL or missing references)
		//IL_0258: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f4: Unknown result type (might be due to invalid IL or missing references)
		//IL_029d: Unknown result type (might be due to invalid IL or missing references)
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		float padX = 10f * Scale;
		float padY = 8f * Scale;
		Vector2 panelPos = ImGui.GetCursorScreenPos();
		float innerWidth = width - padX * 2f;
		((ImDrawListPtr)(ref drawList)).ChannelsSplit(2);
		((ImDrawListPtr)(ref drawList)).ChannelsSetCurrent(1);
		ImGui.SetCursorScreenPos(panelPos + new Vector2(0f, padY));
		ImGui.Indent(padX);
		DrawDjProfileColumnLabel("AVAILABILITY", accent);
		ImGui.Spacing();
		float dotSize = 9f * Scale;
		float dotGap = 6f * Scale;
		float rowHeight = ImGui.GetTextLineHeight() + 5f * Scale;
		float labelIndent = dotSize + dotGap;
		float maxLabelWidth = 0f;
		string[] djAvailabilityDayLabels = DjAvailabilityDayLabels;
		foreach (string label in djAvailabilityDayLabels)
		{
			maxLabelWidth = MathF.Max(maxLabelWidth, ImGui.CalcTextSize(ImU8String.op_Implicit(label), false, -1f).X);
		}
		float noteIndent = labelIndent + maxLabelWidth + dotGap;
		float sameLineNoteWidth = innerWidth - noteIndent;
		Vector4 noteColor = new Vector4(Theme.Text.X, Theme.Text.Y, Theme.Text.Z, 0.45f);
		for (int j = 0; j < 7 && j < availability.Count; j++)
		{
			DjAvailabilityDayDto day = availability[j];
			Vector2 rowStart = ImGui.GetCursorScreenPos();
			Vector4 dotColor = (day.IsAvailable ? Theme.FixedCyan : new Vector4(Theme.Text.X, Theme.Text.Y, Theme.Text.Z, 0.2f));
			((ImDrawListPtr)(ref drawList)).AddCircleFilled(rowStart + new Vector2(dotSize / 2f, rowHeight / 2f), dotSize / 2f, ImGui.GetColorU32(dotColor));
			string label2 = DjAvailabilityDayLabels[j];
			Vector2 labelPos = rowStart + new Vector2(labelIndent, (rowHeight - ImGui.GetTextLineHeight()) / 2f);
			Vector4 labelColor = (day.IsAvailable ? Theme.Text : new Vector4(Theme.Text.X, Theme.Text.Y, Theme.Text.Z, 0.4f));
			((ImDrawListPtr)(ref drawList)).AddText(labelPos, ImGui.GetColorU32(labelColor), ImU8String.op_Implicit(label2));
			bool hasNote = day.IsAvailable && !string.IsNullOrWhiteSpace(day.TimeNote);
			if (hasNote && ImGui.CalcTextSize(ImU8String.op_Implicit(day.TimeNote), false, -1f).X <= sameLineNoteWidth)
			{
				((ImDrawListPtr)(ref drawList)).AddText(rowStart + new Vector2(noteIndent, (rowHeight - ImGui.GetTextLineHeight()) / 2f), ImGui.GetColorU32(noteColor), ImU8String.op_Implicit(day.TimeNote));
				ImGui.Dummy(new Vector2(innerWidth, rowHeight));
			}
			else if (hasNote)
			{
				ImGui.Dummy(new Vector2(innerWidth, rowHeight));
				ImGui.Indent(labelIndent);
				ImGui.PushTextWrapPos(ImGui.GetCursorPos().X + (innerWidth - labelIndent));
				ImGui.PushStyleColor((ImGuiCol)0, noteColor);
				ImGui.TextWrapped(ImU8String.op_Implicit(day.TimeNote));
				ImGui.PopStyleColor();
				ImGui.PopTextWrapPos();
				ImGui.Unindent(labelIndent);
			}
			else
			{
				ImGui.Dummy(new Vector2(innerWidth, rowHeight));
			}
		}
		ImGui.Unindent(padX);
		float y = ImGui.GetCursorScreenPos().Y;
		((ImDrawListPtr)(ref drawList)).ChannelsSetCurrent(0);
		float panelHeight = y - panelPos.Y + padY;
		((ImDrawListPtr)(ref drawList)).AddRectFilled(panelPos, panelPos + new Vector2(width, panelHeight), ImGui.GetColorU32(new Vector4(accent.X, accent.Y, accent.Z, 0.07f)), 8f * Scale);
		((ImDrawListPtr)(ref drawList)).AddRect(panelPos, panelPos + new Vector2(width, panelHeight), ImGui.GetColorU32(new Vector4(accent.X, accent.Y, accent.Z, 0.3f)), 8f * Scale, (ImDrawFlags)0, 1f);
		((ImDrawListPtr)(ref drawList)).ChannelsMerge();
		ImGui.SetCursorScreenPos(new Vector2(panelPos.X, panelPos.Y + panelHeight));
	}

	private void ResetDjEditBuffersForNewProfile()
	{
		editingDjProfileId = null;
		djEditDjNameBuffer = string.Empty;
		djEditBioBuffer = string.Empty;
		djEditSavedVenues.Clear();
		ClearVenueEntryForm();
		djEditGenres.Clear();
		foreach (DjAvailabilityDayDto item in djEditAvailability)
		{
			item.IsAvailable = false;
			item.TimeNote = null;
		}
		djEditFrameColor = new Vector3(0.25f, 0.85f, 0.95f);
		djEditFrameStyle = "Solid";
		djEditNameEffect = "None";
		djEditNameColor = new Vector3(0.25f, 0.85f, 0.95f);
		djEditAetherphoneNumber = string.Empty;
		((IDisposable)djEditAvatarPreview)?.Dispose();
		djEditAvatarPreview = null;
		djEditAvatarUploadPath = null;
		((IDisposable)djEditBannerPreview)?.Dispose();
		djEditBannerPreview = null;
		djEditBannerUploadPath = null;
		djEditImageError = null;
		djProfileSaveResult = null;
	}

	private void SeedDjEditBuffersFrom(DjProfileDetailDto detail)
	{
		djEditDjNameBuffer = detail.DjName;
		djEditBioBuffer = detail.Bio ?? string.Empty;
		djEditSavedVenues.Clear();
		djEditSavedVenues.AddRange(detail.SavedVenues.Select((SavedVenueDto v) => new SavedVenueDto
		{
			Id = v.Id,
			Name = v.Name,
			DataCenter = v.DataCenter,
			World = v.World,
			HousingArea = v.HousingArea,
			Ward = v.Ward,
			Plot = v.Plot,
			IsApartment = v.IsApartment,
			Subdivision = v.Subdivision
		}));
		ClearVenueEntryForm();
		djEditGenres.Clear();
		djEditGenres.AddRange(detail.Genres.Select(CapitalizeFirstLetter));
		for (int i = 0; i < 7 && i < detail.Availability.Count; i++)
		{
			djEditAvailability[i].IsAvailable = detail.Availability[i].IsAvailable;
			djEditAvailability[i].TimeNote = detail.Availability[i].TimeNote;
		}
		djEditFrameColor = new Vector3(detail.FrameColorR, detail.FrameColorG, detail.FrameColorB);
		djEditFrameStyle = (string.IsNullOrEmpty(detail.FrameStyle) ? "Solid" : detail.FrameStyle);
		djEditNameEffect = (string.IsNullOrEmpty(detail.NameEffect) ? "None" : detail.NameEffect);
		djEditNameColor = new Vector3(detail.NameColorR, detail.NameColorG, detail.NameColorB);
		djEditAetherphoneNumber = detail.AetherphoneNumber ?? string.Empty;
		((IDisposable)djEditAvatarPreview)?.Dispose();
		djEditAvatarPreview = null;
		djEditAvatarUploadPath = null;
		((IDisposable)djEditBannerPreview)?.Dispose();
		djEditBannerPreview = null;
		djEditBannerUploadPath = null;
		djEditImageError = null;
		djProfileSaveResult = null;
	}

	private static string CapitalizeFirstLetter(string value)
	{
		if (value.Length <= 0 || !char.IsLower(value[0]))
		{
			return value;
		}
		return char.ToUpperInvariant(value[0]) + value.Substring(1);
	}

	private void DrawTagChipEditor(string idPrefix, List<string> items, ref string entryBuffer, string hint, float width, Vector4 accent, bool capitalizeFirstLetter = false)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0046: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_014a: Unknown result type (might be due to invalid IL or missing references)
		//IL_014f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0176: Unknown result type (might be due to invalid IL or missing references)
		//IL_024d: Unknown result type (might be due to invalid IL or missing references)
		//IL_025c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0280: Unknown result type (might be due to invalid IL or missing references)
		ImGui.PushID(ImU8String.op_Implicit(idPrefix));
		Vector2 buttonSize = new Vector2(26f, 26f) * Scale;
		ImGui.SetNextItemWidth(width - buttonSize.X - 8f * Scale);
		ImGui.InputTextWithHint(ImU8String.op_Implicit("##entry"), ImU8String.op_Implicit(hint), ref entryBuffer, 40, (ImGuiInputTextFlags)0, (ImGuiInputTextCallbackDelegate)null);
		ImGui.SameLine(width - buttonSize.X);
		if (PanelButton.Draw("##add", plugin.Fonts.Icon, (FontAwesomeIcon)61543, null, buttonSize, Theme.NeutralAccent) && !string.IsNullOrWhiteSpace(entryBuffer))
		{
			string value = entryBuffer.Trim();
			if (capitalizeFirstLetter)
			{
				value = CapitalizeFirstLetter(value);
			}
			if (!items.Any((string v) => string.Equals(v, value, StringComparison.OrdinalIgnoreCase)))
			{
				items.Add(value);
			}
			entryBuffer = string.Empty;
		}
		if (items.Count > 0)
		{
			ImGui.Spacing();
			float padX = 8f * Scale;
			float padY = 4f * Scale;
			float gap = 6f * Scale;
			float lineHeight = ImGui.GetTextLineHeight() + padY * 2f;
			float usedWidth = 0f;
			bool isFirstOnLine = true;
			int? removeIndex = null;
			ImDrawListPtr drawList = ImGui.GetWindowDrawList();
			for (int i = items.Count - 1; i >= 0; i--)
			{
				string label = items[i] + "  x";
				float chipWidth = ImGui.CalcTextSize(ImU8String.op_Implicit(label), false, -1f).X + padX * 2f;
				if (!isFirstOnLine && usedWidth + gap + chipWidth > width)
				{
					isFirstOnLine = true;
					usedWidth = 0f;
				}
				if (!isFirstOnLine)
				{
					ImGui.SameLine(0f, gap);
				}
				ImGui.PushID((IntPtr)i);
				Vector2 chipSize = new Vector2(chipWidth, lineHeight);
				Vector2 pos = ImGui.GetCursorScreenPos();
				bool hovered = ImGui.IsMouseHoveringRect(pos, pos + chipSize);
				((ImDrawListPtr)(ref drawList)).AddRectFilled(pos, pos + chipSize, ImGui.GetColorU32(new Vector4(accent.X, accent.Y, accent.Z, hovered ? 0.3f : 0.18f)), lineHeight / 2f);
				((ImDrawListPtr)(ref drawList)).AddText(pos + new Vector2(padX, padY), ImGui.GetColorU32(accent), ImU8String.op_Implicit(label));
				if (ImGui.InvisibleButton(ImU8String.op_Implicit("##chip"), chipSize, (ImGuiButtonFlags)0))
				{
					removeIndex = i;
				}
				if (ImGui.IsItemHovered())
				{
					ImGui.SetTooltip(ImU8String.op_Implicit("Click to remove"));
				}
				ImGui.PopID();
				usedWidth = (isFirstOnLine ? 0f : (usedWidth + gap)) + chipWidth;
				isFirstOnLine = false;
			}
			if (removeIndex.HasValue)
			{
				items.RemoveAt(removeIndex.Value);
			}
		}
		ImGui.PopID();
	}

	private void ClearVenueEntryForm()
	{
		djEditVenueNameBuffer = string.Empty;
		djEditVenueDataCenterBuffer = string.Empty;
		djEditVenueWorldBuffer = string.Empty;
		djEditVenueHousingAreaBuffer = string.Empty;
		djEditVenueWardBuffer = string.Empty;
		djEditVenuePlotBuffer = string.Empty;
		djEditVenueIsApartment = false;
		djEditVenueSubdivision = false;
	}

	private void DrawSavedVenueEditor(float width)
	{
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0139: Unknown result type (might be due to invalid IL or missing references)
		//IL_014e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0158: Unknown result type (might be due to invalid IL or missing references)
		//IL_0116: Unknown result type (might be due to invalid IL or missing references)
		//IL_0495: Unknown result type (might be due to invalid IL or missing references)
		int? removeIndex = null;
		for (int i = 0; i < djEditSavedVenues.Count; i++)
		{
			ImGui.PushID((IntPtr)i);
			SavedVenueDto venue = djEditSavedVenues[i];
			ImGui.TextColored(ref Theme.FixedOrange, ImU8String.op_Implicit(venue.Name));
			ImGui.SameLine(width - 26f * Scale);
			if (PanelButton.Draw("##deleteVenue", plugin.Fonts.Icon, (FontAwesomeIcon)61944, null, new Vector2(26f, 26f) * Scale, Theme.OrangeAccent))
			{
				removeIndex = i;
			}
			ImGui.PopID();
		}
		if (removeIndex.HasValue)
		{
			djEditSavedVenues.RemoveAt(removeIndex.Value);
		}
		if (djEditSavedVenues.Count >= 10)
		{
			ImGui.Spacing();
			ImU8String val = default(ImU8String);
			((ImU8String)(ref val))._002Ector(20, 1);
			((ImU8String)(ref val)).AppendLiteral("Up to ");
			((ImU8String)(ref val)).AppendFormatted<int>(10);
			((ImU8String)(ref val)).AppendLiteral(" saved venues.");
			ImGui.TextDisabled(val);
			return;
		}
		ImGui.Spacing();
		DrawSleekDivider(width, Theme.Border);
		ImGui.Spacing();
		ImGui.TextDisabled(ImU8String.op_Implicit("Add a venue"));
		ImGui.SetNextItemWidth(width);
		ImGui.InputTextWithHint(ImU8String.op_Implicit("##venueEntryName"), ImU8String.op_Implicit("Venue name"), ref djEditVenueNameBuffer, 40, (ImGuiInputTextFlags)0, (ImGuiInputTextCallbackDelegate)null);
		int venueTypeIndex = (djEditVenueIsApartment ? 1 : 0);
		if (SettingsSegmented.Draw("##venueEntryType", VenueTypeLabels, ref venueTypeIndex, width))
		{
			djEditVenueIsApartment = venueTypeIndex == 1;
			if (!djEditVenueIsApartment)
			{
				djEditVenueSubdivision = false;
			}
		}
		ImGui.Spacing();
		float halfWidth = (width - 8f * Scale) / 2f;
		string newDataCenter = DrawVenueDropdown("##venueEntryDataCenter", "Data Center", djEditVenueDataCenterBuffer, DataCenterOptions, halfWidth);
		if (newDataCenter != djEditVenueDataCenterBuffer)
		{
			djEditVenueDataCenterBuffer = newDataCenter;
			djEditVenueWorldBuffer = ResetWorldIfInvalidForDataCenter(djEditVenueDataCenterBuffer, djEditVenueWorldBuffer);
		}
		ImGui.SameLine();
		string[] worldOptions = DataCenters.FirstOrDefault(((string DataCenter, string[] Worlds) dc) => dc.DataCenter == djEditVenueDataCenterBuffer).Worlds ?? Array.Empty<string>();
		ImGui.BeginDisabled(string.IsNullOrEmpty(djEditVenueDataCenterBuffer));
		djEditVenueWorldBuffer = DrawVenueDropdown("##venueEntryWorld", "World", djEditVenueWorldBuffer, worldOptions, halfWidth);
		ImGui.EndDisabled();
		djEditVenueHousingAreaBuffer = DrawVenueDropdown("##venueEntryHousingArea", "Housing Area", djEditVenueHousingAreaBuffer, HousingAreaOptions, width);
		djEditVenueWardBuffer = DrawVenueDropdown("##venueEntryWard", "Ward", djEditVenueWardBuffer, WardOptions, halfWidth, "Ward");
		ImGui.SameLine();
		djEditVenuePlotBuffer = (djEditVenueIsApartment ? DrawVenueDropdown("##venueEntryApartment", "Apartment #", djEditVenuePlotBuffer, ApartmentOptions, halfWidth, "Apartment") : DrawVenueDropdown("##venueEntryPlot", "Plot", djEditVenuePlotBuffer, PlotOptions, halfWidth, "Plot"));
		if (djEditVenueIsApartment)
		{
			ImGui.Spacing();
			SettingsToggle.Draw("##venueEntrySubdivision", "Subdivision", ref djEditVenueSubdivision, "Some housing areas have a second, separate apartment building added as a subdivision - enable this if that's the one you mean.");
		}
		bool canAdd = !string.IsNullOrWhiteSpace(djEditVenueNameBuffer) && !string.IsNullOrEmpty(djEditVenueDataCenterBuffer) && !string.IsNullOrEmpty(djEditVenueWorldBuffer) && !string.IsNullOrEmpty(djEditVenueHousingAreaBuffer) && !string.IsNullOrEmpty(djEditVenueWardBuffer) && !string.IsNullOrEmpty(djEditVenuePlotBuffer);
		ImGui.Spacing();
		if (PanelButton.Draw("##addVenue", plugin.Fonts.Icon, (FontAwesomeIcon)61543, "Add Venue", new Vector2(160f, 28f) * Scale, Theme.NeutralAccent) && canAdd)
		{
			djEditSavedVenues.Add(new SavedVenueDto
			{
				Id = Guid.NewGuid().ToString("N"),
				Name = djEditVenueNameBuffer.Trim(),
				DataCenter = djEditVenueDataCenterBuffer,
				World = djEditVenueWorldBuffer,
				HousingArea = djEditVenueHousingAreaBuffer,
				Ward = djEditVenueWardBuffer,
				Plot = djEditVenuePlotBuffer,
				IsApartment = djEditVenueIsApartment,
				Subdivision = djEditVenueSubdivision
			});
			ClearVenueEntryForm();
		}
		if (!canAdd)
		{
			ImGui.TextDisabled(ImU8String.op_Implicit("Name and all five address fields are required."));
		}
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
		float pad = 14f * Scale;
		ImGui.SetCursorScreenPos(settingsPanelPos + new Vector2(pad, pad));
		ImGui.BeginGroup();
		DrawDjProfileColumnLabel(title, Theme.NeutralAccent);
		ImGui.Spacing();
		ImGui.PushTextWrapPos(settingsPanelPos.X - ImGui.GetWindowPos().X + width - pad);
		return width - pad * 2f;
	}

	private void EndSettingsPanel()
	{
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		ImGui.PopTextWrapPos();
		ImGui.EndGroup();
		float y = ImGui.GetCursorScreenPos().Y;
		float pad = 14f * Scale;
		Vector4 accent = Theme.NeutralAccent;
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		((ImDrawListPtr)(ref drawList)).ChannelsSetCurrent(0);
		float panelHeight = y - settingsPanelPos.Y + pad;
		((ImDrawListPtr)(ref drawList)).AddRectFilled(settingsPanelPos, settingsPanelPos + new Vector2(settingsPanelWidth, panelHeight), ImGui.GetColorU32(new Vector4(accent.X, accent.Y, accent.Z, 0.06f)), 10f * Scale);
		((ImDrawListPtr)(ref drawList)).AddRect(settingsPanelPos, settingsPanelPos + new Vector2(settingsPanelWidth, panelHeight), ImGui.GetColorU32(new Vector4(accent.X, accent.Y, accent.Z, 0.25f)), 10f * Scale, (ImDrawFlags)0, 1f);
		((ImDrawListPtr)(ref drawList)).ChannelsMerge();
		ImGui.SetCursorScreenPos(new Vector2(settingsPanelPos.X, settingsPanelPos.Y + panelHeight));
	}

	private void DrawDjProfileEditPreview(float columnWidth)
	{
		//IL_0174: Unknown result type (might be due to invalid IL or missing references)
		//IL_0193: Unknown result type (might be due to invalid IL or missing references)
		DrawDjProfileColumnLabel("PREVIEW", Theme.NeutralAccent);
		ImGui.Spacing();
		float cardWidth = MathF.Min(240f * Scale, columnWidth);
		CenterNextItem(cardWidth, columnWidth);
		Vector4 frameColor = new Vector4(djEditFrameColor.X, djEditFrameColor.Y, djEditFrameColor.Z, 1f);
		float innerWidth = cardWidth - 28f * Scale;
		Vector2 size = new Vector2(cardWidth, djEditPreviewCardHeight);
		float scale = Scale;
		Vector4? gradientTint = frameColor;
		Theme.BeginCard("##djEditPreviewCard", size, 0f, null, scale, gradientTint);
		float contentStartY = ImGui.GetCursorPosY();
		ImGui.Spacing();
		float avatarSize = 110f * Scale;
		CenterNextItem(avatarSize, innerWidth);
		DrawDjProfileAvatar("##djEditPreviewAvatar", (djEditAvatarPreview != null) ? "preview" : null, avatarSize, frameColor, djEditFrameStyle, djEditAvatarPreview);
		ImGui.Spacing();
		string n = djEditDjNameBuffer.Trim();
		string previewName = ((n != null && n.Length > 0) ? n : "Your DJ Name");
		Vector4 nameColor = new Vector4(djEditNameColor.X, djEditNameColor.Y, djEditNameColor.Z, 1f);
		using (plugin.Fonts.Header.PushSafe())
		{
			string nameText = TruncateToWidth(previewName, innerWidth);
			CenterNextItem(ImGui.CalcTextSize(ImU8String.op_Implicit(nameText), false, -1f).X, innerWidth);
			ImGui.TextColored(ref nameColor, ImU8String.op_Implicit(nameText));
		}
		if (djEditGenres.Count > 0)
		{
			ImGui.Spacing();
			float totalChipWidth = MeasureChipRowWidth(djEditGenres);
			if (totalChipWidth <= innerWidth)
			{
				CenterNextItem(totalChipWidth, innerWidth);
			}
			DrawCappedChipRow(djEditGenres, innerWidth, Theme.FixedCyan);
		}
		float contentHeight = ImGui.GetCursorPosY() - contentStartY + 20f;
		djEditPreviewCardHeight = contentHeight / Math.Max(Scale, 0.01f);
		Theme.EndCard();
	}

	private void DrawDjName(string text, Vector4 color, string effect, float fontScale)
	{
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0808: Unknown result type (might be due to invalid IL or missing references)
		//IL_0813: Unknown result type (might be due to invalid IL or missing references)
		//IL_0823: Unknown result type (might be due to invalid IL or missing references)
		//IL_07c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_07f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_020c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0235: Unknown result type (might be due to invalid IL or missing references)
		//IL_0376: Unknown result type (might be due to invalid IL or missing references)
		//IL_04ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_04e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_0505: Unknown result type (might be due to invalid IL or missing references)
		//IL_0510: Unknown result type (might be due to invalid IL or missing references)
		//IL_06e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_052e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0277: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_02d4: Unknown result type (might be due to invalid IL or missing references)
		//IL_03bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_03d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_074e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0767: Unknown result type (might be due to invalid IL or missing references)
		//IL_0587: Unknown result type (might be due to invalid IL or missing references)
		//IL_0610: Unknown result type (might be due to invalid IL or missing references)
		//IL_0629: Unknown result type (might be due to invalid IL or missing references)
		ImFontPtr font;
		using (plugin.Fonts.HeaderLarge.PushSafe())
		{
			font = ImGui.GetFont();
		}
		using (plugin.Fonts.Header.PushSafe())
		{
			float drawFontSize = ImGui.GetFontSize() * fontScale;
			ImDrawListPtr drawList = ImGui.GetWindowDrawList();
			Vector2 pos = ImGui.GetCursorScreenPos();
			switch (effect)
			{
			case "Pulse":
			{
				float pulse = 0.6f + 0.4f * MathF.Sin((float)ImGui.GetTime() * 2.2f);
				((ImDrawListPtr)(ref drawList)).AddText(font, drawFontSize, pos, ImGui.GetColorU32(new Vector4(color.X, color.Y, color.Z, pulse)), ImU8String.op_Implicit(text), 0f);
				break;
			}
			case "Rainbow":
			{
				Vector3 rainbow = HsvToRgb((float)(ImGui.GetTime() * 0.15 % 1.0), 0.7f, 1f);
				((ImDrawListPtr)(ref drawList)).AddText(font, drawFontSize, pos, ImGui.GetColorU32(new Vector4(rainbow.X, rainbow.Y, rainbow.Z, 1f)), ImU8String.op_Implicit(text), 0f);
				break;
			}
			case "Wave":
			{
				float x4 = pos.X;
				float time = (float)ImGui.GetTime();
				for (int m = 0; m < text.Length; m++)
				{
					string ch4 = text[m].ToString();
					float charWidth4 = ImGui.CalcTextSize(ImU8String.op_Implicit(ch4), false, -1f).X * fontScale;
					float yOffset = MathF.Sin(time * 4f + (float)m * 0.6f) * 3f * Scale;
					((ImDrawListPtr)(ref drawList)).AddText(font, drawFontSize, new Vector2(x4, pos.Y + yOffset), ImGui.GetColorU32(color), ImU8String.op_Implicit(ch4), 0f);
					x4 += charWidth4;
				}
				break;
			}
			case "Gradient":
			{
				float x2 = pos.X;
				Vector4 tint2 = new Vector4(MathF.Min(1f, color.X + 0.4f), MathF.Min(1f, color.Y + 0.4f), MathF.Min(1f, color.Z + 0.4f), 1f);
				for (int j = 0; j < text.Length; j++)
				{
					string ch2 = text[j].ToString();
					float charWidth2 = ImGui.CalcTextSize(ImU8String.op_Implicit(ch2), false, -1f).X * fontScale;
					float t2 = ((text.Length > 1) ? ((float)j / (float)(text.Length - 1)) : 0f);
					Vector4 segColor2 = Vector4.Lerp(color, tint2, t2);
					((ImDrawListPtr)(ref drawList)).AddText(font, drawFontSize, new Vector2(x2, pos.Y), ImGui.GetColorU32(segColor2), ImU8String.op_Implicit(ch2), 0f);
					x2 += charWidth2;
				}
				break;
			}
			case "Glow":
			{
				uint haloColor = ImGui.GetColorU32(new Vector4(color.X, color.Y, color.Z, 0.22f));
				float haloOffset = 2.2f * Scale;
				InlineArray4<Vector2> buffer = default(InlineArray4<Vector2>);
				buffer[0] = new Vector2(-1f, 0f);
				buffer[1] = new Vector2(1f, 0f);
				buffer[2] = new Vector2(0f, -1f);
				buffer[3] = new Vector2(0f, 1f);
				Span<Vector2> span = buffer;
				for (int l = 0; l < span.Length; l++)
				{
					Vector2 d = span[l];
					((ImDrawListPtr)(ref drawList)).AddText(font, drawFontSize, pos + d * haloOffset, haloColor, ImU8String.op_Implicit(text), 0f);
				}
				((ImDrawListPtr)(ref drawList)).AddText(font, drawFontSize, pos, ImGui.GetColorU32(color), ImU8String.op_Implicit(text), 0f);
				break;
			}
			case "Shimmer":
			{
				float x3 = pos.X;
				float totalWidth = ImGui.CalcTextSize(ImU8String.op_Implicit(text), false, -1f).X * fontScale;
				float sweep = (float)(ImGui.GetTime() * 0.6 % 1.6) - 0.3f;
				for (int k = 0; k < text.Length; k++)
				{
					string ch3 = text[k].ToString();
					float charWidth3 = ImGui.CalcTextSize(ImU8String.op_Implicit(ch3), false, -1f).X * fontScale;
					float dist = MathF.Abs(((totalWidth > 0f) ? ((x3 - pos.X + charWidth3 / 2f) / totalWidth) : 0f) - sweep);
					float highlight = MathF.Max(0f, 1f - dist * 4f);
					Vector4 segColor3 = Vector4.Lerp(color, new Vector4(1f, 1f, 1f, 1f), highlight);
					((ImDrawListPtr)(ref drawList)).AddText(font, drawFontSize, new Vector2(x3, pos.Y), ImGui.GetColorU32(segColor3), ImU8String.op_Implicit(ch3), 0f);
					x3 += charWidth3;
				}
				break;
			}
			case "Chase":
			{
				float x = pos.X;
				float timeOffset = (float)(ImGui.GetTime() * 0.4 % 1.0);
				Vector4 tint = new Vector4(MathF.Min(1f, color.X + 0.4f), MathF.Min(1f, color.Y + 0.4f), MathF.Min(1f, color.Z + 0.4f), 1f);
				for (int i = 0; i < text.Length; i++)
				{
					string ch = text[i].ToString();
					float charWidth = ImGui.CalcTextSize(ImU8String.op_Implicit(ch), false, -1f).X * fontScale;
					float blend = (MathF.Sin((((text.Length > 1) ? ((float)i / (float)(text.Length - 1)) : 0f) + timeOffset) * (float)Math.PI * 2f) + 1f) / 2f;
					Vector4 segColor = Vector4.Lerp(color, tint, blend);
					((ImDrawListPtr)(ref drawList)).AddText(font, drawFontSize, new Vector2(x, pos.Y), ImGui.GetColorU32(segColor), ImU8String.op_Implicit(ch), 0f);
					x += charWidth;
				}
				break;
			}
			case "Flicker":
			{
				float t = (float)ImGui.GetTime();
				float flicker = 0.65f + 0.35f * MathF.Sin(t * 13f) * MathF.Sin(t * 7f);
				((ImDrawListPtr)(ref drawList)).AddText(font, drawFontSize, pos, ImGui.GetColorU32(new Vector4(color.X, color.Y, color.Z, MathF.Max(0.3f, flicker))), ImU8String.op_Implicit(text), 0f);
				break;
			}
			default:
				((ImDrawListPtr)(ref drawList)).AddText(font, drawFontSize, pos, ImGui.GetColorU32(color), ImU8String.op_Implicit(text), 0f);
				break;
			}
			ImGui.Dummy(ImGui.CalcTextSize(ImU8String.op_Implicit(text), false, -1f) * fontScale);
		}
	}

	private void DrawDjProfileImagePicker(string label, string slot, IDalamudTextureWrap? preview, int targetWidth, int targetHeight)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		ImGui.TextDisabled(ImU8String.op_Implicit(label));
		if (preview != null)
		{
			float previewWidth = 160f * Scale;
			float previewHeight = previewWidth * ((float)targetHeight / (float)targetWidth);
			ImGui.Image(preview.Handle, new Vector2(previewWidth, previewHeight));
		}
		if (PanelButton.Draw("##pick" + slot, plugin.Fonts.Icon, (FontAwesomeIcon)61587, (preview != null) ? "Change" : "Upload", new Vector2(110f, 26f) * Scale, Theme.NeutralAccent))
		{
			OpenDjProfileImageDialog(slot, targetWidth, targetHeight);
		}
	}

	private void OpenDjProfileImageDialog(string slot, int targetWidth, int targetHeight)
	{
		djProfileImageFileDialogManager.OpenFileDialog((slot == "avatar") ? "Select an avatar image" : "Select a banner image", "Image files{.png,.jpg,.jpeg}", (Action<bool, List<string>>)delegate(bool success, List<string> paths)
		{
			if (success && paths.Count > 0)
			{
				imageCropDialog.OpenAsync(paths[0], targetWidth, targetHeight, delegate(byte[] processed)
				{
					FinishDjProfileImageStaging(slot, processed);
				});
			}
		}, 1, (string)null, false);
	}

	private async void FinishDjProfileImageStaging(string slot, byte[] processed)
	{
		try
		{
			IDalamudTextureWrap wrap = await Plugin.TextureProvider.CreateFromImageAsync((ReadOnlyMemory<byte>)processed, (string)null, default(CancellationToken));
			if (slot == "avatar")
			{
				((IDisposable)djEditAvatarPreview)?.Dispose();
				djEditAvatarPreview = wrap;
			}
			else
			{
				((IDisposable)djEditBannerPreview)?.Dispose();
				djEditBannerPreview = wrap;
			}
			djEditImageError = null;
		}
		catch (Exception ex)
		{
			djEditImageError = "Couldn't preview that image: " + ex.Message;
			return;
		}
		try
		{
			string tempPath = Path.Combine(Path.GetTempPath(), $"echomix-djprofile-{slot}-{Guid.NewGuid():N}.jpg");
			await File.WriteAllBytesAsync(tempPath, processed);
			if (slot == "avatar")
			{
				djEditAvatarUploadPath = tempPath;
			}
			else
			{
				djEditBannerUploadPath = tempPath;
			}
		}
		catch (Exception ex2)
		{
			djEditImageError = "Couldn't upload that image: " + ex2.Message;
		}
	}

	private void TriggerDjProfileSaveThenNavigateTo(ViewMode destination)
	{
		if (editingDjProfileId == null && string.IsNullOrWhiteSpace(djEditDjNameBuffer))
		{
			pendingView = destination;
			return;
		}
		pendingDjProfileEditExit = destination;
		if (!djProfileSaveSending)
		{
			djProfileSaveSending = true;
			djProfileSaveElapsed = 0f;
			djProfileSaveResult = null;
			AudioHostClient audioHostClient = plugin.AudioHostClient;
			SaveDjProfileMessage saveDjProfileMessage = new SaveDjProfileMessage();
			IPlayerCharacter localPlayer = Plugin.ObjectTable.LocalPlayer;
			saveDjProfileMessage.CharacterName = ((localPlayer != null) ? ((IGameObject)localPlayer).Name.TextValue : null) ?? string.Empty;
			saveDjProfileMessage.DjName = djEditDjNameBuffer.Trim();
			saveDjProfileMessage.Bio = djEditBioBuffer.Trim();
			saveDjProfileMessage.SavedVenues = new List<SavedVenueDto>(djEditSavedVenues);
			saveDjProfileMessage.Genres = new List<string>(djEditGenres);
			saveDjProfileMessage.Availability = djEditAvailability;
			saveDjProfileMessage.FrameColorR = djEditFrameColor.X;
			saveDjProfileMessage.FrameColorG = djEditFrameColor.Y;
			saveDjProfileMessage.FrameColorB = djEditFrameColor.Z;
			saveDjProfileMessage.FrameStyle = djEditFrameStyle;
			saveDjProfileMessage.NameEffect = djEditNameEffect;
			saveDjProfileMessage.NameColorR = djEditNameColor.X;
			saveDjProfileMessage.NameColorG = djEditNameColor.Y;
			saveDjProfileMessage.NameColorB = djEditNameColor.Z;
			saveDjProfileMessage.AetherphoneNumber = djEditAetherphoneNumber.Trim();
			audioHostClient.Send("SaveDjProfile", saveDjProfileMessage);
		}
	}

	private void DrawDjProfileEditBody()
	{
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_0109: Unknown result type (might be due to invalid IL or missing references)
		//IL_013e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0154: Unknown result type (might be due to invalid IL or missing references)
		//IL_015e: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_034d: Unknown result type (might be due to invalid IL or missing references)
		//IL_036d: Unknown result type (might be due to invalid IL or missing references)
		//IL_039a: Unknown result type (might be due to invalid IL or missing references)
		//IL_03a5: Unknown result type (might be due to invalid IL or missing references)
		//IL_048e: Unknown result type (might be due to invalid IL or missing references)
		//IL_04ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_04db: Unknown result type (might be due to invalid IL or missing references)
		//IL_04e6: Unknown result type (might be due to invalid IL or missing references)
		//IL_03c7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0508: Unknown result type (might be due to invalid IL or missing references)
		//IL_0606: Unknown result type (might be due to invalid IL or missing references)
		//IL_0634: Unknown result type (might be due to invalid IL or missing references)
		//IL_0654: Unknown result type (might be due to invalid IL or missing references)
		//IL_06eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_070b: Unknown result type (might be due to invalid IL or missing references)
		//IL_06ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_06d9: Unknown result type (might be due to invalid IL or missing references)
		using (plugin.Fonts.Header.PushSafe())
		{
			ImGui.TextColored(ref Theme.NeutralAccent, ImU8String.op_Implicit((editingDjProfileId == null) ? "Add Listing" : "Edit Listing"));
		}
		ImGui.Spacing();
		ImGui.Separator();
		ImGui.Spacing();
		ImGui.Spacing();
		float avail = ImGui.GetContentRegionAvail().X;
		float columnGap = 24f * Scale;
		float leftWidth = MathF.Min(440f * Scale, (avail - columnGap) * 0.5f);
		float rightWidth = avail - leftWidth - columnGap;
		Vector2 columnsStartPos = ImGui.GetCursorPos();
		ImGui.SetCursorPos(columnsStartPos);
		ImGui.BeginGroup();
		float basicInfoWidth = BeginSettingsPanel("BASIC INFO", leftWidth);
		ImGui.TextDisabled(ImU8String.op_Implicit("DJ Name"));
		ImGui.SetNextItemWidth(basicInfoWidth);
		ImGui.InputTextWithHint(ImU8String.op_Implicit("##djEditName"), ImU8String.op_Implicit("Your DJ name"), ref djEditDjNameBuffer, 32, (ImGuiInputTextFlags)0, (ImGuiInputTextCallbackDelegate)null);
		ImGui.Spacing();
		ImGui.TextDisabled(ImU8String.op_Implicit("Bio"));
		ImGui.InputTextMultiline(ImU8String.op_Implicit("##djEditBio"), ref djEditBioBuffer, 300, new Vector2(basicInfoWidth, 60f * Scale), (ImGuiInputTextFlags)0, (ImGuiInputTextCallbackDelegate)null);
		ImGui.Spacing();
		ImGui.TextDisabled(ImU8String.op_Implicit("Aetherphone # (optional)"));
		ImGui.SetNextItemWidth(basicInfoWidth);
		ImGui.InputTextWithHint(ImU8String.op_Implicit("##djEditAetherphoneNumber"), ImU8String.op_Implicit("Shown on your profile for listeners to copy"), ref djEditAetherphoneNumber, 32, (ImGuiInputTextFlags)0, (ImGuiInputTextCallbackDelegate)null);
		EndSettingsPanel();
		ImGui.Spacing();
		float genresWidth = BeginSettingsPanel("GENRES", leftWidth);
		DrawTagChipEditor("djEditGenre", djEditGenres, ref djEditGenreEntryBuffer, "Genre (e.g. House)", genresWidth, Theme.FixedCyan, capitalizeFirstLetter: true);
		EndSettingsPanel();
		ImGui.Spacing();
		float venuesWidth = BeginSettingsPanel("SAVED VENUES", leftWidth);
		ImGui.TextDisabled(ImU8String.op_Implicit("These become selectable when you go live with a Proximity or Global venue address set."));
		ImGui.Spacing();
		DrawSavedVenueEditor(venuesWidth);
		EndSettingsPanel();
		ImGui.Spacing();
		BeginSettingsPanel("WEEKLY AVAILABILITY", leftWidth);
		DrawAvailabilityStrip(djEditAvailability, readOnly: false);
		EndSettingsPanel();
		ImGui.EndGroup();
		float leftColumnHeight = ImGui.GetItemRectSize().Y;
		ImGui.SetCursorPos(new Vector2(columnsStartPos.X + leftWidth + columnGap, columnsStartPos.Y));
		ImGui.BeginGroup();
		DrawDjProfileEditPreview(rightWidth);
		ImGui.Spacing();
		BeginSettingsPanel("IMAGES", rightWidth);
		DrawDjProfileImagePicker($"Avatar ({256}x{256})", "avatar", djEditAvatarPreview, 256, 256);
		ImGui.Spacing();
		DrawDjProfileImagePicker($"Banner ({1024}x{199})", "banner", djEditBannerPreview, 1024, 199);
		EndSettingsPanel();
		ImGui.Spacing();
		BeginSettingsPanel("APPEARANCE", rightWidth);
		ImGui.TextDisabled(ImU8String.op_Implicit("Avatar Frame"));
		ImGui.SetNextItemWidth(160f * Scale);
		ImGui.ColorEdit3(ImU8String.op_Implicit("##djEditFrameColor"), ref djEditFrameColor, (ImGuiColorEditFlags)0);
		ImGui.SameLine();
		ImGui.SetNextItemWidth(160f * Scale);
		if (ImGui.BeginCombo(ImU8String.op_Implicit("##djEditFrameStyle"), ImU8String.op_Implicit(djEditFrameStyle), (ImGuiComboFlags)0))
		{
			string[] djFrameStyleOptions = DjFrameStyleOptions;
			foreach (string style in djFrameStyleOptions)
			{
				if (ImGui.Selectable(ImU8String.op_Implicit(style), style == djEditFrameStyle, (ImGuiSelectableFlags)0, default(Vector2)))
				{
					djEditFrameStyle = style;
				}
			}
			ImGui.EndCombo();
		}
		ImGui.Spacing();
		ImGui.SetCursorPosX(ImGui.GetCursorPosX() + 12f * Scale);
		DrawDjProfileAvatar(frameColor: new Vector4(djEditFrameColor.X, djEditFrameColor.Y, djEditFrameColor.Z, 1f), cacheKey: "##framePreview", avatarBase64: (djEditAvatarPreview != null) ? "preview" : null, size: 90f * Scale, frameStyle: djEditFrameStyle, overrideTexture: djEditAvatarPreview);
		ImGui.Spacing();
		ImGui.TextDisabled(ImU8String.op_Implicit("Name"));
		ImGui.SetNextItemWidth(160f * Scale);
		ImGui.ColorEdit3(ImU8String.op_Implicit("##djEditNameColor"), ref djEditNameColor, (ImGuiColorEditFlags)0);
		ImGui.SameLine();
		ImGui.SetNextItemWidth(160f * Scale);
		if (ImGui.BeginCombo(ImU8String.op_Implicit("##djEditNameEffect"), ImU8String.op_Implicit(djEditNameEffect), (ImGuiComboFlags)0))
		{
			string[] djFrameStyleOptions = DjNameEffectOptions;
			foreach (string effect in djFrameStyleOptions)
			{
				if (ImGui.Selectable(ImU8String.op_Implicit(effect), effect == djEditNameEffect, (ImGuiSelectableFlags)0, default(Vector2)))
				{
					djEditNameEffect = effect;
				}
			}
			ImGui.EndCombo();
		}
		ImGui.Spacing();
		Vector4 nameColorPreview = new Vector4(djEditNameColor.X, djEditNameColor.Y, djEditNameColor.Z, 1f);
		string previewName = djEditDjNameBuffer.Trim();
		DrawDjName((previewName != null && previewName.Length > 0) ? previewName : "Your DJ Name", nameColorPreview, djEditNameEffect, 1.3f);
		EndSettingsPanel();
		ImGui.EndGroup();
		float rightColumnHeight = ImGui.GetItemRectSize().Y;
		ImGui.SetCursorPos(new Vector2(columnsStartPos.X, columnsStartPos.Y + MathF.Max(leftColumnHeight, rightColumnHeight)));
		if (!string.IsNullOrEmpty(djEditImageError))
		{
			ImGui.Spacing();
			ImGui.TextColored(ref Theme.OrangeAccent, ImU8String.op_Implicit(djEditImageError));
		}
		float rightEdge = columnsStartPos.X + avail;
		ImGui.Spacing();
		ImGui.Spacing();
		if (djProfileSaveSending)
		{
			ImGui.SetCursorPosX(rightEdge - ImGui.CalcTextSize(ImU8String.op_Implicit("Saving..."), false, -1f).X);
			ImGui.TextDisabled(ImU8String.op_Implicit("Saving..."));
		}
		else if (djProfileSaveResult != null)
		{
			string resultText = (djProfileSaveResult.Success ? "Saved!" : ("Couldn't save: " + (djProfileSaveResult.Error ?? "unknown error")));
			Vector4 resultColor = (djProfileSaveResult.Success ? Theme.CyanAccent : Theme.OrangeAccent);
			ImGui.SetCursorPosX(rightEdge - ImGui.CalcTextSize(ImU8String.op_Implicit(resultText), false, -1f).X);
			ImGui.TextColored(ref resultColor, ImU8String.op_Implicit(resultText));
		}
		else
		{
			ImGui.SetCursorPosX(rightEdge - ImGui.CalcTextSize(ImU8String.op_Implicit("Changes save automatically when you click Back."), false, -1f).X);
			ImGui.TextDisabled(ImU8String.op_Implicit("Changes save automatically when you click Back."));
		}
	}

	private void DrawDeckBody(MixerStatusMessage status)
	{
		//IL_0085: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ba: Unknown result type (might be due to invalid IL or missing references)
		ImGui.PushStyleColor((ImGuiCol)14, new Vector4(0f, 0f, 0f, 0f));
		ImGui.PushStyleColor((ImGuiCol)15, new Vector4(0f, 0f, 0f, 0f));
		ImGui.PushStyleColor((ImGuiCol)16, new Vector4(0f, 0f, 0f, 0f));
		ImGui.PushStyleColor((ImGuiCol)17, new Vector4(0f, 0f, 0f, 0f));
		ImGui.BeginChild(ImU8String.op_Implicit("##deckBodyScroll"), new Vector2(0f, ImGui.GetContentRegionAvail().Y), false, (ImGuiWindowFlags)16512);
		ImGui.SetWindowFontScale(Scale);
		ImGuiStylePtr style = ImGui.GetStyle();
		float scrollbarSize = ((ImGuiStylePtr)(ref style)).ScrollbarSize;
		ImGui.Indent(scrollbarSize);
		DrawDecksRow(status);
		ImGui.Separator();
		ImGui.Spacing();
		DrawBottomSection(status);
		ImGui.Unindent(scrollbarSize);
		ImGui.EndChild();
		ImGui.PopStyleColor(4);
	}

	private void DrawSettingsBody()
	{
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_0141: Unknown result type (might be due to invalid IL or missing references)
		//IL_0146: Unknown result type (might be due to invalid IL or missing references)
		using (plugin.Fonts.Header.PushSafe())
		{
			ImGui.TextColored(ref Theme.NeutralAccent, ImU8String.op_Implicit("SETTINGS"));
		}
		ImGui.Spacing();
		ImGui.Separator();
		ImGui.Spacing();
		ImGui.PushStyleColor((ImGuiCol)14, new Vector4(0f, 0f, 0f, 0f));
		ImGui.PushStyleColor((ImGuiCol)15, new Vector4(0f, 0f, 0f, 0f));
		ImGui.PushStyleColor((ImGuiCol)16, new Vector4(0f, 0f, 0f, 0f));
		ImGui.PushStyleColor((ImGuiCol)17, new Vector4(0f, 0f, 0f, 0f));
		ImGui.BeginChild(ImU8String.op_Implicit("##settingsScroll"), new Vector2(0f, ImGui.GetContentRegionAvail().Y), false, (ImGuiWindowFlags)16512);
		ImGui.SetWindowFontScale(Scale);
		ImGuiStylePtr style = ImGui.GetStyle();
		float scrollbarInset = ((ImGuiStylePtr)(ref style)).ScrollbarSize;
		ImGui.Indent(scrollbarInset);
		int settingsTab = settingsTabStrip.Draw("##settingsTabs", SettingsTabLabels, null, 5f, HasUnseenChangelog ? string.Empty : null);
		ImGui.Spacing();
		style = ImGui.GetStyle();
		ImGui.PushStyleVar((ImGuiStyleVar)0, ((ImGuiStylePtr)(ref style)).Alpha * settingsTabStrip.ContentAlpha);
		switch (settingsTab)
		{
		case 0:
			DrawGeneralSettingsTab();
			break;
		case 1:
			playlistPanel.Draw();
			break;
		case 2:
			DrawBroadcastTab();
			break;
		case 3:
			DrawListenTab();
			break;
		case 4:
			DrawSpotifyTab();
			break;
		default:
			DrawChangelogTab();
			break;
		}
		ImGui.PopStyleVar();
		ImGui.Unindent(scrollbarInset);
		ImGui.EndChild();
		ImGui.PopStyleColor(4);
	}

	private void DrawUnseenChangelogBadge()
	{
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		Vector2 min = ImGui.GetItemRectMin();
		Vector2 max = ImGui.GetItemRectMax();
		float radius = 4f * Scale;
		Vector2 dotPos = new Vector2(max.X - radius, min.Y + radius);
		ImDrawListPtr windowDrawList = ImGui.GetWindowDrawList();
		((ImDrawListPtr)(ref windowDrawList)).AddCircleFilled(dotPos, radius, ImGui.GetColorU32(Theme.OrangeAccent));
	}

	private void DrawChangelogTab()
	{
		//IL_006d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bf: Unknown result type (might be due to invalid IL or missing references)
		if (plugin.Configuration.LastSeenChangelogVersion != ChangelogData.LatestVersion)
		{
			plugin.Configuration.LastSeenChangelogVersion = ChangelogData.LatestVersion;
			plugin.Configuration.Save();
		}
		for (int i = 0; i < ChangelogData.Entries.Length; i++)
		{
			ChangelogEntry entry = ChangelogData.Entries[i];
			using (plugin.Fonts.Header.PushSafe())
			{
				ImU8String val = new ImU8String(1, 1);
				((ImU8String)(ref val)).AppendLiteral("v");
				((ImU8String)(ref val)).AppendFormatted<string>(entry.Version);
				ImGui.TextColored(ref Theme.CyanAccent, val);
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
	}

	private void DrawGeneralSettingsTab()
	{
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_014c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0203: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_044e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0475: Unknown result type (might be due to invalid IL or missing references)
		//IL_0489: Unknown result type (might be due to invalid IL or missing references)
		//IL_04df: Unknown result type (might be due to invalid IL or missing references)
		//IL_052b: Unknown result type (might be due to invalid IL or missing references)
		//IL_05bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_05d1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0627: Unknown result type (might be due to invalid IL or missing references)
		//IL_0673: Unknown result type (might be due to invalid IL or missing references)
		//IL_06fb: Unknown result type (might be due to invalid IL or missing references)
		//IL_07e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_080b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0872: Unknown result type (might be due to invalid IL or missing references)
		//IL_08ce: Unknown result type (might be due to invalid IL or missing references)
		//IL_0940: Unknown result type (might be due to invalid IL or missing references)
		//IL_0945: Unknown result type (might be due to invalid IL or missing references)
		//IL_0994: Unknown result type (might be due to invalid IL or missing references)
		//IL_09a3: Unknown result type (might be due to invalid IL or missing references)
		//IL_09b7: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a39: Unknown result type (might be due to invalid IL or missing references)
		float avail = ImGui.GetContentRegionAvail().X;
		float columnGap = 24f * Scale;
		float leftWidth = MathF.Min(480f * Scale, (avail - columnGap) * 0.5f);
		float rightWidth = avail - leftWidth - columnGap;
		Vector2 columnsStartPos = ImGui.GetCursorPos();
		ImGui.SetCursorPos(columnsStartPos);
		ImGui.BeginGroup();
		float appearanceWidth = BeginSettingsPanel("APPEARANCE", leftWidth);
		ImGui.TextDisabled(ImU8String.op_Implicit("UI Scale"));
		float uiScale = plugin.Configuration.UiScale;
		if (SettingsSlider.Draw("##uiScale", ref uiScale, 0.75f, 1.5f, appearanceWidth, "{0:F2}x", 1f))
		{
			plugin.Configuration.UiScale = uiScale;
			plugin.Configuration.Save();
		}
		SettingsSlider.ResetOnRightClick(delegate
		{
			plugin.Configuration.UiScale = 1f;
			plugin.Configuration.Save();
		});
		ImGui.TextDisabled(ImU8String.op_Implicit("Scales the whole window - handy on a bigger or smaller monitor."));
		EndSettingsPanel();
		ImGui.Spacing();
		BeginSettingsPanel("DECK COLORS", leftWidth);
		Vector3 deckAColor = new Vector3(plugin.Configuration.DeckAAccentR, plugin.Configuration.DeckAAccentG, plugin.Configuration.DeckAAccentB);
		ImGui.SetNextItemWidth(220f * Scale);
		if (ImGui.ColorEdit3(ImU8String.op_Implicit("Deck A Color"), ref deckAColor, (ImGuiColorEditFlags)0))
		{
			plugin.Configuration.DeckAAccentR = deckAColor.X;
			plugin.Configuration.DeckAAccentG = deckAColor.Y;
			plugin.Configuration.DeckAAccentB = deckAColor.Z;
			plugin.Configuration.Save();
			ApplyDeckColors();
		}
		Vector3 deckBColor = new Vector3(plugin.Configuration.DeckBAccentR, plugin.Configuration.DeckBAccentG, plugin.Configuration.DeckBAccentB);
		ImGui.SetNextItemWidth(220f * Scale);
		if (ImGui.ColorEdit3(ImU8String.op_Implicit("Deck B Color"), ref deckBColor, (ImGuiColorEditFlags)0))
		{
			plugin.Configuration.DeckBAccentR = deckBColor.X;
			plugin.Configuration.DeckBAccentG = deckBColor.Y;
			plugin.Configuration.DeckBAccentB = deckBColor.Z;
			plugin.Configuration.Save();
			ApplyDeckColors();
		}
		Vector3 blendColor = new Vector3(plugin.Configuration.BlendAccentR, plugin.Configuration.BlendAccentG, plugin.Configuration.BlendAccentB);
		ImGui.SetNextItemWidth(220f * Scale);
		if (ImGui.ColorEdit3(ImU8String.op_Implicit("Blend Color"), ref blendColor, (ImGuiColorEditFlags)0))
		{
			plugin.Configuration.BlendAccentR = blendColor.X;
			plugin.Configuration.BlendAccentG = blendColor.Y;
			plugin.Configuration.BlendAccentB = blendColor.Z;
			plugin.Configuration.Save();
			ApplyDeckColors();
		}
		ImGui.Spacing();
		if (PanelButton.Draw("##resetDeckColors", plugin.Fonts.Icon, (FontAwesomeIcon)61666, "Reset to Default", new Vector2(170f, 28f) * Scale, Theme.NeutralAccent))
		{
			plugin.Configuration.DeckAAccentR = 0.25f;
			plugin.Configuration.DeckAAccentG = 0.85f;
			plugin.Configuration.DeckAAccentB = 0.95f;
			plugin.Configuration.DeckBAccentR = 1f;
			plugin.Configuration.DeckBAccentG = 0.6f;
			plugin.Configuration.DeckBAccentB = 0.15f;
			plugin.Configuration.BlendAccentR = 0.625f;
			plugin.Configuration.BlendAccentG = 0.725f;
			plugin.Configuration.BlendAccentB = 0.55f;
			plugin.Configuration.Save();
			ApplyDeckColors();
		}
		ImGui.TextDisabled(ImU8String.op_Implicit("Changes your window border and every themed element on both decks live."));
		EndSettingsPanel();
		ImGui.Spacing();
		BeginSettingsPanel("VISUALIZER", leftWidth);
		ImGui.TextDisabled(ImU8String.op_Implicit("DJ - your own deck displays and minimized box, doesn't affect what listeners see."));
		ImGui.Spacing();
		ImGui.TextDisabled(ImU8String.op_Implicit("Style"));
		int deckVisualizerStyle = plugin.Configuration.DeckVisualizerStyle;
		ImGui.SetNextItemWidth(220f * Scale);
		ImGui.PushStyleColor((ImGuiCol)21, Theme.Panel);
		ImGui.PushStyleColor((ImGuiCol)22, Theme.NeutralAccentHover);
		ImGui.PushStyleColor((ImGuiCol)23, Theme.NeutralAccentActive);
		bool num = ImGui.Combo(ImU8String.op_Implicit("##dj"), ref deckVisualizerStyle, (ReadOnlySpan<string>)ListenerVisualizerStyleNames, ListenerVisualizerStyleNames.Length);
		ImGui.PopStyleColor(3);
		if (num)
		{
			plugin.Configuration.DeckVisualizerStyle = deckVisualizerStyle;
			plugin.Configuration.Save();
		}
		ImGui.TextDisabled(ImU8String.op_Implicit("Sensitivity"));
		float deckVisualizerSensitivity = plugin.Configuration.DeckVisualizerSensitivity;
		if (SettingsSlider.Draw("##djVisualizerSensitivity", ref deckVisualizerSensitivity, 0.5f, 3f, 220f * Scale, "{0:F1}x", 1f))
		{
			plugin.Configuration.DeckVisualizerSensitivity = deckVisualizerSensitivity;
			plugin.Configuration.Save();
		}
		SettingsSlider.ResetOnRightClick(delegate
		{
			plugin.Configuration.DeckVisualizerSensitivity = 1f;
			plugin.Configuration.Save();
		});
		ImGui.Spacing();
		ImGui.Spacing();
		ImGui.TextDisabled(ImU8String.op_Implicit("Listener - what you see while listening to someone else's show."));
		ImGui.Spacing();
		ImGui.TextDisabled(ImU8String.op_Implicit("Style"));
		int visualizerStyle = plugin.Configuration.ListenerVisualizerStyle;
		ImGui.SetNextItemWidth(220f * Scale);
		ImGui.PushStyleColor((ImGuiCol)21, Theme.Panel);
		ImGui.PushStyleColor((ImGuiCol)22, Theme.NeutralAccentHover);
		ImGui.PushStyleColor((ImGuiCol)23, Theme.NeutralAccentActive);
		bool num2 = ImGui.Combo(ImU8String.op_Implicit("##listener"), ref visualizerStyle, (ReadOnlySpan<string>)ListenerVisualizerStyleNames, ListenerVisualizerStyleNames.Length);
		ImGui.PopStyleColor(3);
		if (num2)
		{
			plugin.Configuration.ListenerVisualizerStyle = visualizerStyle;
			plugin.Configuration.Save();
		}
		ImGui.TextDisabled(ImU8String.op_Implicit("Sensitivity"));
		float sensitivity = plugin.Configuration.ListenerVisualizerSensitivity;
		if (SettingsSlider.Draw("##listenerVisualizerSensitivity", ref sensitivity, 0.5f, 3f, 220f * Scale, "{0:F1}x", 1.6f))
		{
			plugin.Configuration.ListenerVisualizerSensitivity = sensitivity;
			plugin.Configuration.Save();
		}
		SettingsSlider.ResetOnRightClick(delegate
		{
			plugin.Configuration.ListenerVisualizerSensitivity = 1.6f;
			plugin.Configuration.Save();
		});
		ImGui.TextDisabled(ImU8String.op_Implicit("How much the bars react to the music - higher animates more."));
		EndSettingsPanel();
		ImGui.EndGroup();
		float leftColumnHeight = ImGui.GetItemRectSize().Y;
		ImGui.SetCursorPos(new Vector2(columnsStartPos.X + leftWidth + columnGap, columnsStartPos.Y));
		ImGui.BeginGroup();
		BeginSettingsPanel("BEHAVIOR", rightWidth);
		bool muteWhenUnfocused = plugin.Configuration.MuteWhenUnfocused;
		if (SettingsToggle.Draw("##muteWhenUnfocused", "Mute EchoMix in background", ref muteWhenUnfocused))
		{
			plugin.Configuration.MuteWhenUnfocused = muteWhenUnfocused;
			plugin.Configuration.Save();
		}
		ImGui.Spacing();
		bool showWelcomeOnEnable = plugin.Configuration.ShowWelcomeOnEnable;
		if (SettingsToggle.Draw("##showWelcomeOnEnable", "Show Welcome screen on plugin start", ref showWelcomeOnEnable))
		{
			plugin.Configuration.ShowWelcomeOnEnable = showWelcomeOnEnable;
			plugin.Configuration.Save();
		}
		ImGui.TextDisabled(ImU8String.op_Implicit("The DJ/Listener choice you saw the first time you opened EchoMix."));
		EndSettingsPanel();
		ImGui.Spacing();
		BeginSettingsPanel("NOTIFICATIONS", rightWidth);
		ImGui.TextDisabled(ImU8String.op_Implicit("Where the \"DJ went live\" toast (see Follow, in the DJ List) appears."));
		ImGui.Spacing();
		DrawToastAnchorPicker();
		ImGui.Spacing();
		bool notifyOnListenerJoin = plugin.Configuration.NotifyOnListenerJoin;
		if (SettingsToggle.Draw("##notifyOnListenerJoin", "Show a toast when someone joins your show", ref notifyOnListenerJoin))
		{
			plugin.Configuration.NotifyOnListenerJoin = notifyOnListenerJoin;
			plugin.Configuration.Save();
		}
		ImGui.TextDisabled(ImU8String.op_Implicit("Applies whether your show is public or private."));
		ImGui.Spacing();
		bool autoJoinNotifications = plugin.Configuration.ListenerAutoJoinNotifications;
		if (SettingsToggle.Draw("##autoJoinNotifications", "Show a toast when auto-join joins/leaves a show", ref autoJoinNotifications))
		{
			plugin.Configuration.ListenerAutoJoinNotifications = autoJoinNotifications;
			plugin.Configuration.Save();
		}
		ImGui.TextDisabled(ImU8String.op_Implicit("Only matters with Auto-Join Nearby Shows (Beta) turned on."));
		EndSettingsPanel();
		ImGui.Spacing();
		BeginSettingsPanel("AUDIO ENGINE", rightWidth);
		bool connected = plugin.AudioHostClient.IsConnected;
		Vector4 statusColor = (connected ? Theme.CyanAccent : Theme.OrangeAccent);
		float dotRadius = 4f * Scale;
		Vector2 dotCenter = ImGui.GetCursorScreenPos() + new Vector2(dotRadius, ImGui.GetTextLineHeight() / 2f);
		ImDrawListPtr windowDrawList = ImGui.GetWindowDrawList();
		((ImDrawListPtr)(ref windowDrawList)).AddCircleFilled(dotCenter, dotRadius, ImGui.GetColorU32(statusColor));
		ImGui.Dummy(new Vector2(dotRadius * 2f + 6f * Scale, 0f));
		ImGui.SameLine();
		ImGui.TextColored(ref statusColor, ImU8String.op_Implicit(connected ? "Connected" : "Connecting..."));
		ImGui.TextDisabled(ImU8String.op_Implicit("Runs as a separate background process, independent of the game's frame rate."));
		ImGui.Spacing();
		ImGui.TextDisabled(ImU8String.op_Implicit("Master Volume"));
		float masterVolume = plugin.AudioHostClient.LatestStatus.MasterVolume;
		if (SettingsSlider.Draw("##masterVolume", ref masterVolume, 0f, 2f, rightWidth, "{0:F2}x", 0.8f))
		{
			plugin.AudioHostClient.Send("SetMasterVolume", new SetMasterVolumeCommand
			{
				Volume = masterVolume
			});
		}
		SettingsSlider.ResetOnRightClick(delegate
		{
			plugin.AudioHostClient.Send("SetMasterVolume", new SetMasterVolumeCommand
			{
				Volume = 0.8f
			});
		});
		ImGui.TextDisabled(ImU8String.op_Implicit("This is in case it changes for any reason."));
		EndSettingsPanel();
		ImGui.Spacing();
		BeginSettingsPanel("COMMUNITY", rightWidth);
		DrawClickableLink("Join our Discord", DiscordBlurple, "https://discord.gg/nJauXrNWx3", "Failed to open Discord invite link");
		EndSettingsPanel();
		ImGui.EndGroup();
		float rightColumnHeight = ImGui.GetItemRectSize().Y;
		ImGui.SetCursorPos(new Vector2(columnsStartPos.X, columnsStartPos.Y + MathF.Max(leftColumnHeight, rightColumnHeight)));
		void ApplyDeckColors()
		{
			Theme.ApplyCustomColors(new Vector4(plugin.Configuration.DeckAAccentR, plugin.Configuration.DeckAAccentG, plugin.Configuration.DeckAAccentB, 1f), new Vector4(plugin.Configuration.DeckBAccentR, plugin.Configuration.DeckBAccentG, plugin.Configuration.DeckBAccentB, 1f), new Vector4(plugin.Configuration.BlendAccentR, plugin.Configuration.BlendAccentG, plugin.Configuration.BlendAccentB, 1f));
		}
	}

	private static void DrawClickableLink(string label, Vector4 color, string url, string failureLogMessage)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0028: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Unknown result type (might be due to invalid IL or missing references)
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		bool num = ImGui.IsMouseHoveringRect(ImGui.GetCursorScreenPos(), ImGui.GetCursorScreenPos() + ImGui.CalcTextSize(ImU8String.op_Implicit(label), false, -1f));
		ImGui.TextColored(ref color, ImU8String.op_Implicit(label));
		if (!num)
		{
			return;
		}
		ImGui.SetMouseCursor((ImGuiMouseCursor)7);
		Vector2 min = ImGui.GetItemRectMin();
		Vector2 max = ImGui.GetItemRectMax();
		ImDrawListPtr windowDrawList = ImGui.GetWindowDrawList();
		((ImDrawListPtr)(ref windowDrawList)).AddLine(new Vector2(min.X, max.Y), new Vector2(max.X, max.Y), ImGui.GetColorU32(color));
		if (ImGui.IsMouseClicked((ImGuiMouseButton)0))
		{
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
				Plugin.Log.Error(ex, "[EchoMix] " + failureLogMessage, Array.Empty<object>());
			}
		}
	}

	private void DrawClickToCopyChip(string label, Vector4 accent)
	{
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00eb: Unknown result type (might be due to invalid IL or missing references)
		//IL_0141: Unknown result type (might be due to invalid IL or missing references)
		float padX = 8f * Scale;
		float padY = 3f * Scale;
		float lineHeight = ImGui.GetTextLineHeight() + padY * 2f;
		Vector2 chipSize = new Vector2(ImGui.CalcTextSize(ImU8String.op_Implicit(label), false, -1f).X + padX * 2f, lineHeight);
		Vector2 pos = ImGui.GetCursorScreenPos();
		bool hovered = ImGui.IsMouseHoveringRect(pos, pos + chipSize);
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		((ImDrawListPtr)(ref drawList)).AddRectFilled(pos, pos + chipSize, ImGui.GetColorU32(new Vector4(accent.X, accent.Y, accent.Z, hovered ? 0.3f : 0.18f)), lineHeight / 2f);
		((ImDrawListPtr)(ref drawList)).AddText(pos + new Vector2(padX, padY), ImGui.GetColorU32(accent), ImU8String.op_Implicit(label));
		ImGui.Dummy(chipSize);
		if (hovered)
		{
			ImGui.SetMouseCursor((ImGuiMouseCursor)7);
			if (ImGui.IsMouseClicked((ImGuiMouseButton)0))
			{
				ImGui.SetClipboardText(ImU8String.op_Implicit(label));
				djProfileNumberCopiedAt = ImGui.GetTime();
			}
		}
		double? num = djProfileNumberCopiedAt;
		if (num.HasValue)
		{
			double copiedAt = num.GetValueOrDefault();
			if (ImGui.GetTime() - copiedAt < 1.5)
			{
				ImGui.SameLine();
				ImGui.TextColored(ref Theme.CyanAccent, ImU8String.op_Implicit("Copied!"));
			}
		}
	}

	private static string ResetWorldIfInvalidForDataCenter(string newDataCenter, string currentWorld)
	{
		string[] worldsInNewDc = DataCenters.FirstOrDefault(((string DataCenter, string[] Worlds) dc) => dc.DataCenter == newDataCenter).Worlds;
		if (worldsInNewDc == null || !worldsInNewDc.Contains(currentWorld))
		{
			return string.Empty;
		}
		return currentWorld;
	}

	private string DrawVenueDropdown(string id, string hint, string currentValue, IReadOnlyList<string> options, float width, string? selectedLabelPrefix = null, string clearLabel = "(none)")
	{
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0069: Unknown result type (might be due to invalid IL or missing references)
		//IL_009f: Unknown result type (might be due to invalid IL or missing references)
		ImGui.SetNextItemWidth(width);
		ImGui.PushStyleColor((ImGuiCol)21, Theme.Panel);
		ImGui.PushStyleColor((ImGuiCol)22, Theme.NeutralAccentHover);
		ImGui.PushStyleColor((ImGuiCol)23, Theme.NeutralAccentActive);
		string previewLabel = (string.IsNullOrEmpty(currentValue) ? hint : ((selectedLabelPrefix == null) ? currentValue : (selectedLabelPrefix + " " + currentValue)));
		bool num = ImGui.BeginCombo(ImU8String.op_Implicit(id), ImU8String.op_Implicit(previewLabel), (ImGuiComboFlags)0);
		ImGui.PopStyleColor(3);
		string result = currentValue;
		if (num)
		{
			if (ImGui.Selectable(ImU8String.op_Implicit(clearLabel), string.IsNullOrEmpty(currentValue), (ImGuiSelectableFlags)0, default(Vector2)))
			{
				result = string.Empty;
			}
			foreach (string option in options)
			{
				if (ImGui.Selectable(ImU8String.op_Implicit(option), option == currentValue, (ImGuiSelectableFlags)0, default(Vector2)))
				{
					result = option;
				}
			}
			ImGui.EndCombo();
		}
		return result;
	}

	private string? DrawSavedVenuePicker(string id, IReadOnlyList<SavedVenueDto> venues, string? selectedId, float width)
	{
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_0071: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ce: Unknown result type (might be due to invalid IL or missing references)
		ImGui.SetNextItemWidth(width);
		ImGui.PushStyleColor((ImGuiCol)21, Theme.Panel);
		ImGui.PushStyleColor((ImGuiCol)22, Theme.NeutralAccentHover);
		ImGui.PushStyleColor((ImGuiCol)23, Theme.NeutralAccentActive);
		SavedVenueDto? obj = ((selectedId != null) ? venues.FirstOrDefault((SavedVenueDto v) => v.Id == selectedId) : null);
		bool num = ImGui.BeginCombo(ImU8String.op_Implicit(id), ImU8String.op_Implicit(obj?.Name ?? "Manual Entry"), (ImGuiComboFlags)0);
		ImGui.PopStyleColor(3);
		string result = selectedId;
		if (num)
		{
			if (ImGui.Selectable(ImU8String.op_Implicit("Manual Entry"), selectedId == null, (ImGuiSelectableFlags)0, default(Vector2)))
			{
				result = null;
			}
			foreach (SavedVenueDto venue in venues)
			{
				if (ImGui.Selectable(ImU8String.op_Implicit(venue.Name), venue.Id == selectedId, (ImGuiSelectableFlags)0, default(Vector2)))
				{
					result = venue.Id;
				}
			}
			ImGui.EndCombo();
		}
		return result;
	}

	private void DrawVenueAddressSection(string characterName)
	{
		//IL_0101: Unknown result type (might be due to invalid IL or missing references)
		//IL_034e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0358: Unknown result type (might be due to invalid IL or missing references)
		//IL_0319: Unknown result type (might be due to invalid IL or missing references)
		if (ownSavedVenuesCache == null && !ownSavedVenuesRequestSent && !string.IsNullOrEmpty(characterName))
		{
			ownSavedVenuesRequestSent = true;
			plugin.AudioHostClient.Send("RequestDjProfiles", new RequestDjProfilesMessage
			{
				RequesterCharacterName = characterName
			});
		}
		if (ownSavedVenuesCache == null && ownSavedVenuesRequestSent && !ownSavedVenuesDetailRequestSent)
		{
			DjProfileSummaryDto ownSummary = plugin.AudioHostClient.LatestDjProfiles?.Profiles.FirstOrDefault((DjProfileSummaryDto p) => p.IsOwnProfile);
			if (ownSummary != null)
			{
				ownSavedVenuesDetailRequestSent = true;
				plugin.AudioHostClient.Send("GetDjProfileDetail", new GetDjProfileDetailMessage
				{
					Id = ownSummary.Id,
					RequesterCharacterName = characterName
				});
			}
		}
		ImGui.TextDisabled(ImU8String.op_Implicit(plugin.Configuration.IsProximityAudio ? "Proximity Audio requires an address so nearby listeners can find you:" : "Global Audio - venue address is optional (shown to listeners if set):"));
		string selectedId = plugin.Configuration.LastSelectedSavedVenueId;
		List<SavedVenueDto> savedVenues = ownSavedVenuesCache;
		if (savedVenues != null && selectedId != null && !savedVenues.Any((SavedVenueDto v) => v.Id == selectedId))
		{
			selectedId = null;
			plugin.Configuration.LastSelectedSavedVenueId = null;
			plugin.Configuration.Save();
		}
		if (savedVenues != null && savedVenues.Count > 0)
		{
			string newSelectedId = DrawSavedVenuePicker("##savedVenuePicker", savedVenues, selectedId, 280f * Scale);
			if (newSelectedId != selectedId)
			{
				selectedId = newSelectedId;
				plugin.Configuration.LastSelectedSavedVenueId = selectedId;
				SavedVenueDto picked = savedVenues.FirstOrDefault((SavedVenueDto v) => v.Id == selectedId);
				if (picked != null)
				{
					venueNameBuffer = picked.Name;
					venueDataCenterBuffer = picked.DataCenter;
					venueWorldBuffer = picked.World;
					venueHousingAreaBuffer = picked.HousingArea;
					venueWardBuffer = picked.Ward;
					venuePlotBuffer = picked.Plot;
					venueIsApartmentBuffer = picked.IsApartment;
					venueSubdivisionBuffer = picked.Subdivision;
					plugin.Configuration.LastVenueName = venueNameBuffer;
					plugin.Configuration.LastVenueDataCenter = venueDataCenterBuffer;
					plugin.Configuration.LastVenueWorld = venueWorldBuffer;
					plugin.Configuration.LastVenueHousingArea = venueHousingAreaBuffer;
					plugin.Configuration.LastVenueWard = venueWardBuffer;
					plugin.Configuration.LastVenuePlot = venuePlotBuffer;
					plugin.Configuration.LastVenueIsApartment = venueIsApartmentBuffer;
					plugin.Configuration.LastVenueSubdivision = venueSubdivisionBuffer;
				}
				plugin.Configuration.Save();
			}
			ImGui.TextDisabled(ImU8String.op_Implicit("Manage your saved venues from your DJ Profile > Edit Listing > Saved Venues."));
			ImGui.Spacing();
		}
		bool locked = selectedId != null;
		ImGui.BeginDisabled(locked);
		ImGui.SetNextItemWidth(280f * Scale);
		if (ImGui.InputTextWithHint(ImU8String.op_Implicit("##venueName"), ImU8String.op_Implicit("Venue name"), ref venueNameBuffer, 64, (ImGuiInputTextFlags)0, (ImGuiInputTextCallbackDelegate)null) && !locked)
		{
			plugin.Configuration.LastVenueName = venueNameBuffer.Trim();
			plugin.Configuration.Save();
		}
		int venueTypeIndex = (venueIsApartmentBuffer ? 1 : 0);
		if (SettingsSegmented.Draw("##venueType", VenueTypeLabels, ref venueTypeIndex, 280f * Scale) && !locked)
		{
			venueIsApartmentBuffer = venueTypeIndex == 1;
			if (!venueIsApartmentBuffer)
			{
				venueSubdivisionBuffer = false;
			}
			plugin.Configuration.LastVenueIsApartment = venueIsApartmentBuffer;
			plugin.Configuration.LastVenueSubdivision = venueSubdivisionBuffer;
			plugin.Configuration.Save();
		}
		ImGui.Spacing();
		float halfWidth = 137f * Scale;
		string newDataCenter = DrawVenueDropdown("##venueDataCenter", "Data Center", venueDataCenterBuffer, DataCenterOptions, halfWidth);
		if (!locked && newDataCenter != venueDataCenterBuffer)
		{
			venueDataCenterBuffer = newDataCenter;
			venueWorldBuffer = ResetWorldIfInvalidForDataCenter(venueDataCenterBuffer, venueWorldBuffer);
			plugin.Configuration.LastVenueDataCenter = venueDataCenterBuffer;
			plugin.Configuration.LastVenueWorld = venueWorldBuffer;
			plugin.Configuration.Save();
		}
		ImGui.SameLine();
		string[] worldOptions = DataCenters.FirstOrDefault(((string DataCenter, string[] Worlds) dc) => dc.DataCenter == venueDataCenterBuffer).Worlds ?? Array.Empty<string>();
		ImGui.BeginDisabled(locked || string.IsNullOrEmpty(venueDataCenterBuffer));
		string newWorld = DrawVenueDropdown("##venueWorld", "World", venueWorldBuffer, worldOptions, halfWidth);
		ImGui.EndDisabled();
		if (!locked && newWorld != venueWorldBuffer)
		{
			venueWorldBuffer = newWorld;
			plugin.Configuration.LastVenueWorld = venueWorldBuffer;
			plugin.Configuration.Save();
		}
		string newHousingArea = DrawVenueDropdown("##venueHousingArea", "Housing Area", venueHousingAreaBuffer, HousingAreaOptions, 280f * Scale);
		if (!locked && newHousingArea != venueHousingAreaBuffer)
		{
			venueHousingAreaBuffer = newHousingArea;
			plugin.Configuration.LastVenueHousingArea = venueHousingAreaBuffer;
			plugin.Configuration.Save();
		}
		string newWard = DrawVenueDropdown("##venueWard", "Ward", venueWardBuffer, WardOptions, halfWidth, "Ward");
		if (!locked && newWard != venueWardBuffer)
		{
			venueWardBuffer = newWard;
			plugin.Configuration.LastVenueWard = venueWardBuffer;
			plugin.Configuration.Save();
		}
		ImGui.SameLine();
		string newPlot = (venueIsApartmentBuffer ? DrawVenueDropdown("##venueApartment", "Apartment #", venuePlotBuffer, ApartmentOptions, halfWidth, "Apartment") : DrawVenueDropdown("##venuePlot", "Plot", venuePlotBuffer, PlotOptions, halfWidth, "Plot"));
		if (!locked && newPlot != venuePlotBuffer)
		{
			venuePlotBuffer = newPlot;
			plugin.Configuration.LastVenuePlot = venuePlotBuffer;
			plugin.Configuration.Save();
		}
		if (venueIsApartmentBuffer)
		{
			ImGui.Spacing();
			if (SettingsToggle.Draw("##venueSubdivision", "Subdivision", ref venueSubdivisionBuffer, "Some housing areas have a second, separate apartment building added as a subdivision - enable this if that's the one you mean.") && !locked)
			{
				plugin.Configuration.LastVenueSubdivision = venueSubdivisionBuffer;
				plugin.Configuration.Save();
			}
		}
		ImGui.EndDisabled();
	}

	private string DrawGenreFilter(string id, IReadOnlyList<string> options, string currentFilter, float width)
	{
		return DrawVenueDropdown(id, "All Genres", currentFilter, options, width, null, "All Genres");
	}

	private static List<string> ComputeGenreFilterOptions(IEnumerable<IEnumerable<string>> allGenreLists)
	{
		return (from g in (from g in allGenreLists.SelectMany((IEnumerable<string> g) => g)
				where !string.IsNullOrWhiteSpace(g) && MusicGenres.IsKnown(g)
				select g).GroupBy<string, string>((string g) => g, StringComparer.OrdinalIgnoreCase)
			select g.First()).OrderBy<string, string>((string g) => g, StringComparer.OrdinalIgnoreCase).ToList();
	}

	private void DrawToastAnchorPicker()
	{
		//IL_0118: Unknown result type (might be due to invalid IL or missing references)
		ToastAnchor current = plugin.Configuration.FollowToastAnchor;
		Vector2 cellSize = new Vector2(50f, 32f) * Scale;
		float gap = 4f * Scale;
		for (int i = 0; i < ToastAnchorGrid.Length; i++)
		{
			var (anchor, label, fullName) = ToastAnchorGrid[i];
			if (i % 3 != 0)
			{
				ImGui.SameLine(0f, gap);
			}
			else if (i > 0)
			{
				ImGui.Spacing();
			}
			Vector4 accent = ((anchor == current) ? Theme.CyanAccent : Theme.NeutralAccent);
			if (PanelButton.Draw($"##toastAnchor{anchor}", null, null, label, cellSize, accent))
			{
				plugin.Configuration.FollowToastAnchor = anchor;
				plugin.Configuration.Save();
				plugin.FollowNotificationToast.Show("Example DJ", "DEMO1");
			}
			if (ImGui.IsItemHovered())
			{
				ImGui.SetTooltip(ImU8String.op_Implicit(fullName));
			}
		}
		ImGui.Spacing();
		Vector2 previewSize = new Vector2(160f, 26f) * Scale;
		if (PanelButton.Draw("##previewToastAnchor", plugin.Fonts.Icon, (FontAwesomeIcon)61550, "Preview", previewSize, Theme.NeutralAccent))
		{
			plugin.FollowNotificationToast.Show("Example DJ", "DEMO1");
		}
	}

	private void DrawBroadcastTab()
	{
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_0105: Unknown result type (might be due to invalid IL or missing references)
		//IL_0249: Unknown result type (might be due to invalid IL or missing references)
		//IL_02f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_02ff: Unknown result type (might be due to invalid IL or missing references)
		//IL_033c: Unknown result type (might be due to invalid IL or missing references)
		//IL_07c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_07aa: Unknown result type (might be due to invalid IL or missing references)
		//IL_018f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0833: Unknown result type (might be due to invalid IL or missing references)
		//IL_085e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0351: Unknown result type (might be due to invalid IL or missing references)
		//IL_0380: Unknown result type (might be due to invalid IL or missing references)
		//IL_038a: Unknown result type (might be due to invalid IL or missing references)
		//IL_03b9: Unknown result type (might be due to invalid IL or missing references)
		//IL_03c3: Unknown result type (might be due to invalid IL or missing references)
		//IL_03dd: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a9b: Unknown result type (might be due to invalid IL or missing references)
		//IL_088f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0899: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b5f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b73: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c37: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c5f: Unknown result type (might be due to invalid IL or missing references)
		//IL_091a: Unknown result type (might be due to invalid IL or missing references)
		//IL_09d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f08: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f17: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f26: Unknown result type (might be due to invalid IL or missing references)
		//IL_09e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a19: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a44: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d09: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d13: Unknown result type (might be due to invalid IL or missing references)
		//IL_0783: Unknown result type (might be due to invalid IL or missing references)
		//IL_1284: Unknown result type (might be due to invalid IL or missing references)
		//IL_103f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0dee: Unknown result type (might be due to invalid IL or missing references)
		//IL_12a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_1064: Unknown result type (might be due to invalid IL or missing references)
		//IL_12c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_107f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e23: Unknown result type (might be due to invalid IL or missing references)
		//IL_143d: Unknown result type (might be due to invalid IL or missing references)
		//IL_144c: Unknown result type (might be due to invalid IL or missing references)
		//IL_145b: Unknown result type (might be due to invalid IL or missing references)
		//IL_1327: Unknown result type (might be due to invalid IL or missing references)
		//IL_10e2: Unknown result type (might be due to invalid IL or missing references)
		//IL_14ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_134c: Unknown result type (might be due to invalid IL or missing references)
		//IL_1107: Unknown result type (might be due to invalid IL or missing references)
		//IL_1513: Unknown result type (might be due to invalid IL or missing references)
		//IL_163e: Unknown result type (might be due to invalid IL or missing references)
		//IL_164d: Unknown result type (might be due to invalid IL or missing references)
		//IL_165c: Unknown result type (might be due to invalid IL or missing references)
		//IL_152e: Unknown result type (might be due to invalid IL or missing references)
		//IL_1685: Unknown result type (might be due to invalid IL or missing references)
		//IL_159d: Unknown result type (might be due to invalid IL or missing references)
		BroadcastStatusMessage broadcast = plugin.AudioHostClient.LatestStatus.Broadcast;
		IPlayerCharacter localPlayer = Plugin.ObjectTable.LocalPlayer;
		string characterName = ((localPlayer != null) ? ((IGameObject)localPlayer).Name.TextValue : null) ?? string.Empty;
		float avail = ImGui.GetContentRegionAvail().X;
		float columnGap = 24f * Scale;
		float leftWidth = MathF.Min(480f * Scale, (avail - columnGap) * 0.5f);
		float rightWidth = avail - leftWidth - columnGap;
		Vector2 columnsStartPos = ImGui.GetCursorPos();
		ImGui.SetCursorPos(columnsStartPos);
		ImGui.BeginGroup();
		BeginSettingsPanel("GO LIVE", leftWidth);
		if (broadcast.IsLive)
		{
			ImU8String val = default(ImU8String);
			((ImU8String)(ref val))._002Ector(25, 1);
			((ImU8String)(ref val)).AppendLiteral("You're live - room code: ");
			((ImU8String)(ref val)).AppendFormatted<string>(broadcast.RoomCode);
			ImGui.TextColored(ref Theme.CyanAccent, val);
			ImU8String val2 = default(ImU8String);
			((ImU8String)(ref val2))._002Ector(23, 1);
			((ImU8String)(ref val2)).AppendFormatted<int>(broadcast.ListenerCount);
			((ImU8String)(ref val2)).AppendLiteral(" listener(s) connected.");
			ImGui.TextDisabled(val2);
			ImGui.Spacing();
			if (PanelButton.Draw("##copyRoomCode", plugin.Fonts.Icon, (FontAwesomeIcon)61637, "Copy Room Code", new Vector2(180f, 28f) * Scale, Theme.NeutralAccent))
			{
				ImGui.SetClipboardText(ImU8String.op_Implicit(plugin.Configuration.IsPubliclyListed ? (broadcast.RoomCode + " (publicly listed - no password needed)") : (broadcast.RoomCode + " (password protected - send them the password separately)")));
			}
			ImGui.SameLine();
			if (PanelButton.Draw("##endBroadcast", plugin.Fonts.Icon, (FontAwesomeIcon)61517, "End Broadcast", new Vector2(150f, 28f) * Scale, Theme.OrangeAccent))
			{
				plugin.AudioHostClient.Send("StopBroadcast", new object());
			}
		}
		else if (broadcast.IsHostReconnecting)
		{
			ImU8String val3 = default(ImU8String);
			((ImU8String)(ref val3))._002Ector(24, 1);
			((ImU8String)(ref val3)).AppendLiteral("Reconnecting to room ");
			((ImU8String)(ref val3)).AppendFormatted<string>(broadcast.RoomCode);
			((ImU8String)(ref val3)).AppendLiteral("...");
			ImGui.TextColored(ref Theme.OrangeAccent, val3);
			ImGui.Spacing();
			if (PanelButton.Draw("##endBroadcastWhileReconnecting", plugin.Fonts.Icon, (FontAwesomeIcon)61517, "Give Up & Stop", new Vector2(180f, 28f) * Scale, Theme.OrangeAccent))
			{
				plugin.AudioHostClient.Send("StopBroadcast", new object());
			}
		}
		else
		{
			string placeholder = (string.IsNullOrEmpty(characterName) ? "DJ name" : ("DJ name (defaults to " + characterName + ")"));
			ImGui.SetNextItemWidth(240f * Scale);
			ImGui.InputTextWithHint(ImU8String.op_Implicit("##djName"), ImU8String.op_Implicit(placeholder), ref broadcastDjNameBuffer, 32, (ImGuiInputTextFlags)0, (ImGuiInputTextCallbackDelegate)null);
			ImGui.SetNextItemWidth(240f * Scale);
			bool isPubliclyListed = plugin.Configuration.IsPubliclyListed;
			ImGui.InputTextWithHint(ImU8String.op_Implicit("##broadcastPassword"), ImU8String.op_Implicit(isPubliclyListed ? "Password (not needed - publicly listed)" : "Password (required)"), ref broadcastPasswordBuffer, 32, (ImGuiInputTextFlags)32768, (ImGuiInputTextCallbackDelegate)null);
			ImGui.SetNextItemWidth(240f * Scale);
			ImGui.InputTextWithHint(ImU8String.op_Implicit("##broadcastHostPassword"), ImU8String.op_Implicit("Host password, for co-DJs (required)"), ref broadcastHostPasswordBuffer, 32, (ImGuiInputTextFlags)32768, (ImGuiInputTextCallbackDelegate)null);
			ImGui.SetNextItemWidth(240f * Scale);
			ImGui.InputTextWithHint(ImU8String.op_Implicit("##vanityRoomCode"), ImU8String.op_Implicit("Custom room code (optional)"), ref broadcastRoomCodeBuffer, 16, (ImGuiInputTextFlags)0, (ImGuiInputTextCallbackDelegate)null);
			ImGui.TextDisabled(ImU8String.op_Implicit("Leave the room code blank for a random one."));
			ImGui.Spacing();
			bool proximityAddressComplete = !(plugin.Configuration.IsProximityAudio && isPubliclyListed) || (!string.IsNullOrWhiteSpace(venueDataCenterBuffer) && !string.IsNullOrWhiteSpace(venueWorldBuffer) && !string.IsNullOrWhiteSpace(venueHousingAreaBuffer) && !string.IsNullOrWhiteSpace(venueWardBuffer) && !string.IsNullOrWhiteSpace(venuePlotBuffer));
			bool canGoLive = !string.IsNullOrWhiteSpace(broadcastHostPasswordBuffer) && (isPubliclyListed || !string.IsNullOrWhiteSpace(broadcastPasswordBuffer)) && proximityAddressComplete;
			if (PanelButton.Draw("##goLive", plugin.Fonts.Icon, (FontAwesomeIcon)62745, "Go Live", new Vector2(160f, 32f) * Scale, Theme.NeutralAccent) && canGoLive)
			{
				string djName = (string.IsNullOrWhiteSpace(broadcastDjNameBuffer) ? characterName : broadcastDjNameBuffer.Trim());
				plugin.Configuration.HostDisplayName = broadcastDjNameBuffer.Trim();
				plugin.Configuration.LastVanityRoomCode = broadcastRoomCodeBuffer.Trim();
				plugin.Configuration.LastShowName = publicShowNameBuffer.Trim();
				plugin.Configuration.LastVenueName = venueNameBuffer.Trim();
				plugin.Configuration.LastVenueDataCenter = venueDataCenterBuffer.Trim();
				plugin.Configuration.LastVenueWorld = venueWorldBuffer.Trim();
				plugin.Configuration.LastVenueHousingArea = venueHousingAreaBuffer.Trim();
				plugin.Configuration.LastVenueWard = venueWardBuffer.Trim();
				plugin.Configuration.LastVenuePlot = venuePlotBuffer.Trim();
				plugin.Configuration.LastVenueIsApartment = venueIsApartmentBuffer;
				plugin.Configuration.LastVenueSubdivision = venueSubdivisionBuffer;
				plugin.Configuration.Save();
				plugin.AudioHostClient.Send("StartBroadcast", new StartBroadcastCommand
				{
					RoomCode = (string.IsNullOrWhiteSpace(broadcastRoomCodeBuffer) ? null : broadcastRoomCodeBuffer.Trim()),
					Password = broadcastPasswordBuffer,
					HostPassword = broadcastHostPasswordBuffer,
					DjName = djName,
					CharacterName = characterName,
					IsProximityAudio = plugin.Configuration.IsProximityAudio,
					ProximityRange = plugin.Configuration.ProximityRange,
					IsPubliclyListed = isPubliclyListed,
					ShowName = publicShowNameBuffer.Trim(),
					VenueName = venueNameBuffer.Trim(),
					VenueDataCenter = venueDataCenterBuffer.Trim(),
					VenueWorld = venueWorldBuffer.Trim(),
					VenueHousingArea = venueHousingAreaBuffer.Trim(),
					VenueWard = venueWardBuffer.Trim(),
					VenuePlot = venuePlotBuffer.Trim(),
					VenueIsApartment = venueIsApartmentBuffer,
					VenueSubdivision = venueSubdivisionBuffer
				});
			}
			if (!canGoLive)
			{
				string reason = (string.IsNullOrWhiteSpace(broadcastHostPasswordBuffer) ? (isPubliclyListed ? "A host password is required before you can go live." : "Both passwords are required before you can go live.") : ((isPubliclyListed || !string.IsNullOrWhiteSpace(broadcastPasswordBuffer)) ? "Proximity Audio requires a full address (Data Center, World, Housing Area, Ward, Plot) before you can go live." : "Both passwords are required before you can go live."));
				ImGui.TextColored(ref Theme.OrangeAccent, ImU8String.op_Implicit(reason));
			}
		}
		if (!string.IsNullOrEmpty(broadcast.BroadcastError))
		{
			ImGui.Spacing();
			ImGui.TextColored(ref Theme.OrangeAccent, ImU8String.op_Implicit(broadcast.BroadcastError));
		}
		ImGui.Spacing();
		ImGui.Spacing();
		ImGui.TextDisabled(ImU8String.op_Implicit("Toggle Proximity vs Global Audio from the icon next to the lock button in the header."));
		EndSettingsPanel();
		ImGui.Spacing();
		BeginSettingsPanel("PUBLIC LISTING", leftWidth);
		bool isPubliclyListed2 = plugin.Configuration.IsPubliclyListed;
		if (SettingsToggle.Draw("##isPubliclyListed", "List this show in \"View Live Shows\"", ref isPubliclyListed2))
		{
			plugin.Configuration.IsPubliclyListed = isPubliclyListed2;
			plugin.Configuration.Save();
		}
		ImGui.TextDisabled(ImU8String.op_Implicit("Lets any listener browse straight in - no room code or password needed."));
		ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + 320f * Scale);
		ImGui.TextColored(ref Theme.OrangeAccent, ImU8String.op_Implicit("This is for legitimate shows and venues only - misuse (harassment, offensive content, impersonation, etc.) will get your access to public listing revoked."));
		ImGui.PopTextWrapPos();
		if (isPubliclyListed2)
		{
			ImGui.Spacing();
			ImGui.SetNextItemWidth(280f * Scale);
			if (ImGui.InputTextWithHint(ImU8String.op_Implicit("##publicShowName"), ImU8String.op_Implicit("Show name (optional - defaults to your DJ name)"), ref publicShowNameBuffer, 48, (ImGuiInputTextFlags)0, (ImGuiInputTextCallbackDelegate)null))
			{
				plugin.Configuration.LastShowName = publicShowNameBuffer.Trim();
				plugin.Configuration.Save();
				if (broadcast.IsLive)
				{
					plugin.AudioHostClient.Send("SetShowName", new SetShowNameCommand
					{
						ShowName = publicShowNameBuffer.Trim()
					});
				}
			}
			if (broadcast.IsLive)
			{
				ImGui.TextDisabled(ImU8String.op_Implicit("Updates your live show's name right away."));
			}
			ImGui.Spacing();
			DrawVenueAddressSection(characterName);
			ImGui.Spacing();
			ImGui.Spacing();
			if (PanelButton.Draw("##uploadShowImage", plugin.Fonts.Icon, (FontAwesomeIcon)61587, "Upload Image", new Vector2(160f, 28f) * Scale, Theme.NeutralAccent))
			{
				OpenShowImageDialog();
			}
			ImU8String val4 = default(ImU8String);
			((ImU8String)(ref val4))._002Ector(64, 2);
			((ImU8String)(ref val4)).AppendLiteral("Recommended: ");
			((ImU8String)(ref val4)).AppendFormatted<int>(480);
			((ImU8String)(ref val4)).AppendLiteral("x");
			((ImU8String)(ref val4)).AppendFormatted<int>(270);
			((ImU8String)(ref val4)).AppendLiteral(" (16:9) - anything else gets auto-cropped/resized.");
			ImGui.TextDisabled(val4);
			if (!broadcast.IsLive)
			{
				ImGui.TextDisabled(ImU8String.op_Implicit("Uploads automatically the moment you go live."));
			}
			if (showImagePreview != null)
			{
				ImGui.Spacing();
				float previewWidth = 280f * Scale;
				float previewHeight = previewWidth * 0.5625f;
				ImGui.Image(showImagePreview.Handle, new Vector2(previewWidth, previewHeight));
			}
			if (!string.IsNullOrEmpty(showImageError))
			{
				ImGui.TextColored(ref Theme.OrangeAccent, ImU8String.op_Implicit(showImageError));
			}
		}
		EndSettingsPanel();
		ImGui.EndGroup();
		float leftColumnHeight = ImGui.GetItemRectSize().Y;
		ImGui.SetCursorPos(new Vector2(columnsStartPos.X + leftWidth + columnGap, columnsStartPos.Y));
		ImGui.BeginGroup();
		BeginSettingsPanel("SONG PREVIEW", rightWidth);
		ImGui.TextDisabled(ImU8String.op_Implicit("Current Track Dampen %"));
		float dampenPercent = plugin.Configuration.PreviewDampenVolume * 100f;
		if (SettingsSlider.Draw("##previewDampen", ref dampenPercent, 0f, 100f, 220f * Scale, "{0:F0}%", 50f))
		{
			plugin.Configuration.PreviewDampenVolume = dampenPercent / 100f;
			plugin.Configuration.Save();
			plugin.AudioHostClient.Send("SetPreviewDampenVolume", new SetPreviewDampenVolumeCommand
			{
				Volume = plugin.Configuration.PreviewDampenVolume
			});
		}
		SettingsSlider.ResetOnRightClick(delegate
		{
			plugin.Configuration.PreviewDampenVolume = 0.5f;
			plugin.Configuration.Save();
			plugin.AudioHostClient.Send("SetPreviewDampenVolume", new SetPreviewDampenVolumeCommand
			{
				Volume = plugin.Configuration.PreviewDampenVolume
			});
		});
		ImGui.TextDisabled(ImU8String.op_Implicit("How much your current track quiets down for you (never for listeners) while you preview an upcoming song."));
		ImGui.Spacing();
		ImGui.TextDisabled(ImU8String.op_Implicit("Preview Song Volume %"));
		float previewPercent = plugin.Configuration.PreviewVolume * 100f;
		if (SettingsSlider.Draw("##previewVolume", ref previewPercent, 0f, 150f, 220f * Scale, "{0:F0}%", 60f))
		{
			plugin.Configuration.PreviewVolume = previewPercent / 100f;
			plugin.Configuration.Save();
			plugin.AudioHostClient.Send("SetPreviewVolume", new SetPreviewVolumeCommand
			{
				Volume = plugin.Configuration.PreviewVolume
			});
		}
		SettingsSlider.ResetOnRightClick(delegate
		{
			plugin.Configuration.PreviewVolume = 0.6f;
			plugin.Configuration.Save();
			plugin.AudioHostClient.Send("SetPreviewVolume", new SetPreviewVolumeCommand
			{
				Volume = plugin.Configuration.PreviewVolume
			});
		});
		ImGui.TextDisabled(ImU8String.op_Implicit("How loud the previewed song plays for you. Middle-click an upcoming song in the Deck view to try it."));
		EndSettingsPanel();
		ImGui.Spacing();
		BeginSettingsPanel("SONG REQUESTS", rightWidth);
		ImGui.TextDisabled(ImU8String.op_Implicit("Controls who can send you a song request while you're live - see the Requests tab next to your Playlist."));
		ImGui.Spacing();
		SongRequestAccessMode accessMode = plugin.Configuration.SongRequestAccessMode;
		int accessModeIndex = (int)accessMode;
		if (SettingsSegmented.Draw("##songRequestAccessMode", SongRequestAccessModeLabels, ref accessModeIndex, 260f * Scale))
		{
			SetSongRequestAccessMode((SongRequestAccessMode)accessModeIndex);
		}
		if (accessMode != SongRequestAccessMode.Open)
		{
			ImGui.Spacing();
			List<string> list = ((accessMode == SongRequestAccessMode.Whitelist) ? plugin.Configuration.SongRequestWhitelist : plugin.Configuration.SongRequestBlacklist);
			string emptyHint = ((accessMode == SongRequestAccessMode.Whitelist) ? "Nobody's allowed yet - add a character name below." : "Nobody's blocked.");
			ImGui.SetNextItemWidth(200f * Scale);
			ImGui.InputTextWithHint(ImU8String.op_Implicit("##songRequestNameEntry"), ImU8String.op_Implicit("Character name"), ref songRequestNameBuffer, 32, (ImGuiInputTextFlags)0, (ImGuiInputTextCallbackDelegate)null);
			ImGui.SameLine();
			if (PanelButton.Draw("##songRequestNameAdd", plugin.Fonts.Icon, (FontAwesomeIcon)61543, null, new Vector2(30f, 24f) * Scale, Theme.NeutralAccent) && !string.IsNullOrWhiteSpace(songRequestNameBuffer))
			{
				string name = songRequestNameBuffer.Trim();
				if (!list.Any((string n) => string.Equals(n, name, StringComparison.OrdinalIgnoreCase)))
				{
					list.Add(name);
					plugin.Configuration.Save();
					SendSongRequestAccessControl();
				}
				songRequestNameBuffer = string.Empty;
			}
			ImGui.Spacing();
			if (list.Count == 0)
			{
				ImGui.TextDisabled(ImU8String.op_Implicit(emptyHint));
			}
			else
			{
				for (int i = list.Count - 1; i >= 0; i--)
				{
					ImGui.PushID((IntPtr)i);
					ImGui.AlignTextToFramePadding();
					ImGui.Text(ImU8String.op_Implicit(list[i]));
					Vector2 removeSize = new Vector2(24f, 22f) * Scale;
					ImGui.SameLine(ImGui.GetContentRegionAvail().X - removeSize.X + ImGui.GetCursorPosX());
					if (PanelButton.Draw("##songRequestNameRemove", plugin.Fonts.Icon, (FontAwesomeIcon)61453, null, removeSize, Theme.OrangeAccent))
					{
						list.RemoveAt(i);
						plugin.Configuration.Save();
						SendSongRequestAccessControl();
					}
					ImGui.PopID();
				}
			}
		}
		EndSettingsPanel();
		AudioHostClient externalInputClient = plugin.AudioHostClient;
		ExternalInputModeStatusMessage externalInputMode = externalInputClient.LatestStatus.ExternalInputMode;
		IReadOnlyList<AudioInputDeviceDto> externalInputDevices = externalInputClient.LatestAudioInputDevices;
		ImGui.Spacing();
		BeginSettingsPanel("LINE IN DEVICE", rightWidth);
		ImGui.TextDisabled(ImU8String.op_Implicit("Pick the Windows recording device your own mixer or mixing software"));
		ImGui.TextDisabled(ImU8String.op_Implicit("sends audio to - or capture a whole application's own audio instead,"));
		ImGui.TextDisabled(ImU8String.op_Implicit("the same way OBS's Window Capture audio source does."));
		ImGui.Spacing();
		int sourceModeIndex = (plugin.Configuration.ExternalInputUseProcessCapture ? 1 : 0);
		if (SettingsSegmented.Draw("##externalInputSourceMode", LineInSourceModeLabels, ref sourceModeIndex, 220f * Scale))
		{
			plugin.Configuration.ExternalInputUseProcessCapture = sourceModeIndex == 1;
			plugin.Configuration.Save();
		}
		ImGui.Spacing();
		if (plugin.Configuration.ExternalInputUseProcessCapture)
		{
			IReadOnlyList<CapturableProcessDto> externalInputProcesses = externalInputClient.LatestCapturableProcesses;
			string selectedProcessName = plugin.Configuration.ExternalInputProcessName;
			string selectedProcessDisplay = externalInputProcesses.FirstOrDefault((CapturableProcessDto p) => p.ProcessName == selectedProcessName)?.DisplayName ?? plugin.Configuration.ExternalInputProcessDisplayName;
			ImGui.SetNextItemWidth(320f * Scale);
			ImGui.PushStyleColor((ImGuiCol)21, Theme.Panel);
			ImGui.PushStyleColor((ImGuiCol)22, Theme.NeutralAccentHover);
			ImGui.PushStyleColor((ImGuiCol)23, Theme.NeutralAccentActive);
			bool num = ImGui.BeginCombo(ImU8String.op_Implicit("##externalInputProcess"), ImU8String.op_Implicit(string.IsNullOrEmpty(selectedProcessName) ? "(none)" : (selectedProcessDisplay ?? "Select an application...")), (ImGuiComboFlags)0);
			ImGui.PopStyleColor(3);
			if (num)
			{
				if (ImGui.Selectable(ImU8String.op_Implicit("(none)"), string.IsNullOrEmpty(selectedProcessName), (ImGuiSelectableFlags)0, default(Vector2)))
				{
					plugin.Configuration.ExternalInputProcessName = null;
					plugin.Configuration.ExternalInputProcessDisplayName = null;
					plugin.Configuration.Save();
				}
				if (externalInputProcesses.Count == 0)
				{
					ImGui.TextDisabled(ImU8String.op_Implicit("No capturable applications found - it needs a visible window."));
				}
				foreach (CapturableProcessDto process in externalInputProcesses)
				{
					if (ImGui.Selectable(ImU8String.op_Implicit(process.DisplayName), process.ProcessName == selectedProcessName, (ImGuiSelectableFlags)0, default(Vector2)))
					{
						plugin.Configuration.ExternalInputProcessName = process.ProcessName;
						plugin.Configuration.ExternalInputProcessDisplayName = process.DisplayName;
						plugin.Configuration.Save();
					}
				}
				ImGui.EndCombo();
			}
			ImGui.SameLine();
			if (PanelButton.Draw("##refreshCapturableProcesses", plugin.Fonts.Icon, (FontAwesomeIcon)61473, "Refresh", new Vector2(90f, 28f) * Scale, Theme.NeutralAccent))
			{
				externalInputClient.Send("RequestCapturableProcesses", new object());
			}
		}
		else
		{
			string selectedId = plugin.Configuration.ExternalInputDeviceId;
			string selectedName = externalInputDevices.FirstOrDefault((AudioInputDeviceDto d) => d.Id == selectedId)?.Name ?? plugin.Configuration.ExternalInputDeviceName;
			ImGui.SetNextItemWidth(320f * Scale);
			ImGui.PushStyleColor((ImGuiCol)21, Theme.Panel);
			ImGui.PushStyleColor((ImGuiCol)22, Theme.NeutralAccentHover);
			ImGui.PushStyleColor((ImGuiCol)23, Theme.NeutralAccentActive);
			bool num2 = ImGui.BeginCombo(ImU8String.op_Implicit("##externalInputDevice"), ImU8String.op_Implicit(string.IsNullOrEmpty(selectedId) ? "(none)" : (selectedName ?? "Select a device...")), (ImGuiComboFlags)0);
			ImGui.PopStyleColor(3);
			if (num2)
			{
				if (ImGui.Selectable(ImU8String.op_Implicit("(none)"), string.IsNullOrEmpty(selectedId), (ImGuiSelectableFlags)0, default(Vector2)))
				{
					plugin.Configuration.ExternalInputDeviceId = null;
					plugin.Configuration.ExternalInputDeviceName = null;
					plugin.Configuration.Save();
				}
				if (externalInputDevices.Count == 0)
				{
					ImGui.TextDisabled(ImU8String.op_Implicit("No recording devices found."));
				}
				foreach (AudioInputDeviceDto device in externalInputDevices)
				{
					if (ImGui.Selectable(ImU8String.op_Implicit(device.Name), device.Id == selectedId, (ImGuiSelectableFlags)0, default(Vector2)))
					{
						plugin.Configuration.ExternalInputDeviceId = device.Id;
						plugin.Configuration.ExternalInputDeviceName = device.Name;
						plugin.Configuration.Save();
					}
				}
				ImGui.EndCombo();
			}
			ImGui.SameLine();
			if (PanelButton.Draw("##refreshInputDevices", plugin.Fonts.Icon, (FontAwesomeIcon)61473, "Refresh", new Vector2(90f, 28f) * Scale, Theme.NeutralAccent))
			{
				externalInputClient.Send("RequestAudioInputDevices", new object());
			}
		}
		ImGui.Spacing();
		ImGui.TextDisabled(ImU8String.op_Implicit("Second device (optional) - some controllers/software route separate"));
		ImGui.TextDisabled(ImU8String.op_Implicit("decks to separate devices; picking one here captures both and sums"));
		ImGui.TextDisabled(ImU8String.op_Implicit("them together, with Deck B's own dials leveling this one independently."));
		ImGui.Spacing();
		string selectedId2 = plugin.Configuration.ExternalInputDeviceId2;
		string selectedName2 = externalInputDevices.FirstOrDefault((AudioInputDeviceDto d) => d.Id == selectedId2)?.Name ?? plugin.Configuration.ExternalInputDeviceName2;
		ImGui.SetNextItemWidth(320f * Scale);
		ImGui.PushStyleColor((ImGuiCol)21, Theme.Panel);
		ImGui.PushStyleColor((ImGuiCol)22, Theme.NeutralAccentHover);
		ImGui.PushStyleColor((ImGuiCol)23, Theme.NeutralAccentActive);
		bool num3 = ImGui.BeginCombo(ImU8String.op_Implicit("##externalInputDevice2"), ImU8String.op_Implicit(string.IsNullOrEmpty(selectedId2) ? "(none)" : (selectedName2 ?? "Select a device...")), (ImGuiComboFlags)0);
		ImGui.PopStyleColor(3);
		if (num3)
		{
			if (ImGui.Selectable(ImU8String.op_Implicit("(none)"), string.IsNullOrEmpty(selectedId2), (ImGuiSelectableFlags)0, default(Vector2)))
			{
				plugin.Configuration.ExternalInputDeviceId2 = null;
				plugin.Configuration.ExternalInputDeviceName2 = null;
				plugin.Configuration.Save();
			}
			foreach (AudioInputDeviceDto device2 in externalInputDevices)
			{
				if (ImGui.Selectable(ImU8String.op_Implicit(device2.Name), device2.Id == selectedId2, (ImGuiSelectableFlags)0, default(Vector2)))
				{
					plugin.Configuration.ExternalInputDeviceId2 = device2.Id;
					plugin.Configuration.ExternalInputDeviceName2 = device2.Name;
					plugin.Configuration.Save();
				}
			}
			ImGui.EndCombo();
		}
		EndSettingsPanel();
		ImGui.Spacing();
		BeginSettingsPanel("LINE IN MONITORING", rightWidth);
		ImGui.TextDisabled(ImU8String.op_Implicit("EchoMix broadcasts this device without playing it back through your own"));
		ImGui.TextDisabled(ImU8String.op_Implicit("speakers - you're already hearing your real mix through your own gear."));
		ImGui.TextDisabled(ImU8String.op_Implicit("Sound pads still play (and are heard) locally as normal."));
		if (!string.IsNullOrEmpty(externalInputMode.Error))
		{
			ImGui.Spacing();
			ImGui.TextColored(ref Theme.OrangeAccent, ImU8String.op_Implicit(externalInputMode.Error));
		}
		EndSettingsPanel();
		ImGui.EndGroup();
		float rightColumnHeight = ImGui.GetItemRectSize().Y;
		ImGui.SetCursorPos(new Vector2(columnsStartPos.X, columnsStartPos.Y + MathF.Max(leftColumnHeight, rightColumnHeight)));
	}

	private void SetSongRequestAccessMode(SongRequestAccessMode mode)
	{
		plugin.Configuration.SongRequestAccessMode = mode;
		plugin.Configuration.Save();
		SendSongRequestAccessControl();
	}

	private void SendSongRequestAccessControl()
	{
		plugin.AudioHostClient.Send("SetSongRequestAccessControl", new SetSongRequestAccessControlCommand
		{
			Mode = plugin.Configuration.SongRequestAccessMode,
			Whitelist = plugin.Configuration.SongRequestWhitelist,
			Blacklist = plugin.Configuration.SongRequestBlacklist
		});
	}

	private void DrawListenTab()
	{
		//IL_0151: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a0: Unknown result type (might be due to invalid IL or missing references)
		//IL_01db: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_02a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_02b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00be: Unknown result type (might be due to invalid IL or missing references)
		//IL_023c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0243: Unknown result type (might be due to invalid IL or missing references)
		//IL_026e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0278: Unknown result type (might be due to invalid IL or missing references)
		//IL_0431: Unknown result type (might be due to invalid IL or missing references)
		//IL_0487: Unknown result type (might be due to invalid IL or missing references)
		//IL_046b: Unknown result type (might be due to invalid IL or missing references)
		BroadcastStatusMessage broadcast = plugin.AudioHostClient.LatestStatus.Broadcast;
		BeginSettingsPanel("JOIN A SHOW", 480f * Scale);
		bool autoJoin = plugin.Configuration.ListenerAutoJoinNearbyShows;
		if (broadcast.IsListening)
		{
			bool isAutoJoined = broadcast.RoomCode != null && broadcast.RoomCode == plugin.AutoJoinTracker.AutoJoinedRoomCode;
			ImGui.TextColored(ref Theme.CyanAccent, ImU8String.op_Implicit(isAutoJoined ? ("Connected to " + broadcast.HostDjName + " (Auto-joined)") : ("Connected to " + broadcast.HostDjName)));
			ImGui.TextDisabled(ImU8String.op_Implicit(broadcast.IsProximityAudio ? "Proximity Audio - volume follows your distance from the DJ." : "Global Audio."));
			ImGui.Spacing();
			if (PanelButton.Draw("##disconnect", plugin.Fonts.Icon, (FontAwesomeIcon)62197, "Disconnect", new Vector2(140f, 28f) * Scale, Theme.OrangeAccent))
			{
				plugin.NotifyManualDisconnectRequested();
				plugin.AudioHostClient.Send("DisconnectFromRemote", new object());
			}
		}
		else if (broadcast.IsLive)
		{
			ImGui.TextDisabled(ImU8String.op_Implicit("You're already live - see the Broadcast tab."));
		}
		else
		{
			ImGui.BeginDisabled(autoJoin);
			IPlayerCharacter localPlayer = Plugin.ObjectTable.LocalPlayer;
			string characterName = ((localPlayer != null) ? ((IGameObject)localPlayer).Name.TextValue : null) ?? string.Empty;
			int joinModeIndex = (joinAsDjMode ? 1 : 0);
			if (SettingsSegmented.Draw("##joinMode", ListenJoinModeLabels, ref joinModeIndex, 220f * Scale))
			{
				joinAsDjMode = joinModeIndex == 1;
			}
			ImGui.Spacing();
			ImGui.SetNextItemWidth(160f * Scale);
			ImGui.InputTextWithHint(ImU8String.op_Implicit("##connectRoomCode"), ImU8String.op_Implicit("Room code"), ref connectRoomCodeBuffer, 16, (ImGuiInputTextFlags)0, (ImGuiInputTextCallbackDelegate)null);
			if (joinAsDjMode)
			{
				string djPlaceholder = (string.IsNullOrEmpty(characterName) ? "DJ name" : ("DJ name (defaults to " + characterName + ")"));
				ImGui.SetNextItemWidth(160f * Scale);
				ImGui.InputTextWithHint(ImU8String.op_Implicit("##connectDjName"), ImU8String.op_Implicit(djPlaceholder), ref connectDjNameBuffer, 32, (ImGuiInputTextFlags)0, (ImGuiInputTextCallbackDelegate)null);
				ImGui.SetNextItemWidth(160f * Scale);
				ImGui.InputTextWithHint(ImU8String.op_Implicit("##connectHostPassword"), ImU8String.op_Implicit("Host password"), ref connectHostPasswordBuffer, 32, (ImGuiInputTextFlags)32768, (ImGuiInputTextCallbackDelegate)null);
			}
			else
			{
				ImGui.SetNextItemWidth(160f * Scale);
				ImGui.InputTextWithHint(ImU8String.op_Implicit("##connectPassword"), ImU8String.op_Implicit("Password (if set)"), ref connectPasswordBuffer, 32, (ImGuiInputTextFlags)32768, (ImGuiInputTextCallbackDelegate)null);
			}
			ImGui.Spacing();
			string connectLabel = (joinAsDjMode ? "Join as DJ" : "Connect");
			bool canConnect = !string.IsNullOrWhiteSpace(connectRoomCodeBuffer);
			if (PanelButton.Draw("##connect", plugin.Fonts.Icon, (FontAwesomeIcon)62198, connectLabel, new Vector2(140f, 28f) * Scale, Theme.NeutralAccent) && canConnect && !autoJoin)
			{
				plugin.Configuration.LastRoomCode = connectRoomCodeBuffer.Trim();
				plugin.Configuration.Save();
				if (joinAsDjMode)
				{
					string djName = (string.IsNullOrWhiteSpace(connectDjNameBuffer) ? characterName : connectDjNameBuffer.Trim());
					plugin.AudioHostClient.Send("JoinAsHost", new JoinAsHostCommand
					{
						RoomCode = connectRoomCodeBuffer.Trim(),
						HostPassword = connectHostPasswordBuffer,
						DjName = djName,
						CharacterName = characterName
					});
				}
				else
				{
					plugin.AudioHostClient.Send("ConnectToRemote", new ConnectToRemoteCommand
					{
						RoomCode = connectRoomCodeBuffer.Trim(),
						Password = connectPasswordBuffer,
						CharacterName = characterName
					});
				}
			}
			if (!canConnect && !autoJoin)
			{
				ImGui.TextColored(ref Theme.OrangeAccent, ImU8String.op_Implicit("Enter a room code first."));
			}
			string joinError = (joinAsDjMode ? broadcast.BroadcastError : broadcast.ListenError);
			if (!string.IsNullOrEmpty(joinError) && !autoJoin)
			{
				ImGui.Spacing();
				ImGui.TextColored(ref Theme.OrangeAccent, ImU8String.op_Implicit(joinError));
			}
			ImGui.EndDisabled();
			if (autoJoin)
			{
				ImGui.Spacing();
				ImGui.TextDisabled(ImU8String.op_Implicit("Manual joining is off while auto-join is on (see the Join a Show screen)."));
				ImGui.Spacing();
				DrawAutoJoinStatusLine(480f * Scale);
			}
		}
		EndSettingsPanel();
	}

	private void DrawAutoJoinStatusLine(float wrapWidth)
	{
		//IL_0177: Unknown result type (might be due to invalid IL or missing references)
		AutoJoinTracker tracker = plugin.AutoJoinTracker;
		string suppressedSuffix = ((tracker.SuppressedCandidateCount > 0) ? $", {tracker.SuppressedCandidateCount} suppressed after a manual leave" : string.Empty);
		string obj = ((tracker.PendingSwitchRoomCode != null) ? $"Auto-join (Beta): considering switching to {DisplayNameFor(tracker.PendingSwitchRoomCode)} in {tracker.SwitchDwellRemainingSeconds:F1}s..." : ((tracker.PendingJoinRoomCode != null) ? $"Auto-join (Beta): found {DisplayNameFor(tracker.PendingJoinRoomCode)}, joining in {tracker.JoinDwellRemainingSeconds:F1}s..." : $"Auto-join (Beta): scanning - no public proximity shows in range ({tracker.TrackedCandidateCount} tracked{suppressedSuffix})."));
		ImGui.PushTextWrapPos(ImGui.GetCursorPosX() + wrapWidth);
		ImGui.TextDisabled(ImU8String.op_Implicit(obj));
		ImGui.PopTextWrapPos();
		string DisplayNameFor(string? roomCode)
		{
			if (roomCode != null)
			{
				PublicShowEntryDto show = plugin.AudioHostClient.LatestPublicShows?.Shows.FirstOrDefault((PublicShowEntryDto s) => s.RoomCode == roomCode);
				return show?.ShowName ?? show?.DjName ?? "a nearby show";
			}
			return "a nearby show";
		}
	}

	private void DrawSpotifyTab()
	{
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_0188: Unknown result type (might be due to invalid IL or missing references)
		//IL_0197: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ab: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ba: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0133: Unknown result type (might be due to invalid IL or missing references)
		SpotifyModeStatusMessage spotifyMode = plugin.AudioHostClient.LatestStatus.SpotifyMode;
		float avail = ImGui.GetContentRegionAvail().X;
		float columnGap = 24f * Scale;
		float leftWidth = MathF.Min(480f * Scale, (avail - columnGap) * 0.5f);
		float rightWidth = avail - leftWidth - columnGap;
		Vector2 columnsStartPos = ImGui.GetCursorPos();
		ImGui.SetCursorPos(columnsStartPos);
		ImGui.BeginGroup();
		BeginSettingsPanel("OUTPUT DEVICE", leftWidth);
		ImGui.TextDisabled(ImU8String.op_Implicit("Spotify plays through its own output too. Switch it to a device you're"));
		ImGui.TextDisabled(ImU8String.op_Implicit("not using before Spotify Mode, and back again when you're done:"));
		ImGui.Spacing();
		if (PanelButton.Draw("##openSoundSettings", plugin.Fonts.Icon, (FontAwesomeIcon)62301, "Open Windows Sound Settings", new Vector2(240f, 28f) * Scale, Theme.NeutralAccent))
		{
			try
			{
				Process.Start(new ProcessStartInfo
				{
					FileName = "ms-settings:apps-volume",
					UseShellExecute = true
				});
			}
			catch (Exception ex)
			{
				Plugin.Log.Error(ex, "[EchoMix] Failed to open Windows Sound Settings", Array.Empty<object>());
			}
		}
		if (!string.IsNullOrEmpty(spotifyMode.Error))
		{
			ImGui.Spacing();
			ImGui.TextColored(ref Theme.OrangeAccent, ImU8String.op_Implicit(spotifyMode.Error));
		}
		EndSettingsPanel();
		ImGui.EndGroup();
		float leftColumnHeight = ImGui.GetItemRectSize().Y;
		ImGui.SetCursorPos(new Vector2(columnsStartPos.X + leftWidth + columnGap, columnsStartPos.Y));
		ImGui.BeginGroup();
		BeginSettingsPanel("REMOTE CONTROLS", rightWidth);
		ImGui.TextDisabled(ImU8String.op_Implicit("While Spotify Mode is active, minimize the window and use Deck A's own"));
		ImGui.TextDisabled(ImU8String.op_Implicit("half of the minimized box as a quick remote:"));
		ImGui.Spacing();
		ImGui.BulletText(ImU8String.op_Implicit("Right-click - skip to the next track"));
		ImGui.BulletText(ImU8String.op_Implicit("Shift+Right-click - go back a track"));
		ImGui.BulletText(ImU8String.op_Implicit("Shift+Click - play/pause (stays minimized)"));
		EndSettingsPanel();
		ImGui.EndGroup();
		float rightColumnHeight = ImGui.GetItemRectSize().Y;
		ImGui.SetCursorPos(new Vector2(columnsStartPos.X, columnsStartPos.Y + MathF.Max(leftColumnHeight, rightColumnHeight)));
	}

	private void DrawListenerBody(BroadcastStatusMessage broadcast)
	{
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b0: Unknown result type (might be due to invalid IL or missing references)
		ImGui.Spacing();
		float headerLineHeight;
		using (plugin.Fonts.Header.PushSafe())
		{
			headerLineHeight = ImGui.GetTextLineHeight();
			ImGui.TextColored(ref Theme.NeutralAccent, ImU8String.op_Implicit(broadcast.HostDjName ?? "Live"));
		}
		if (broadcast.LiveSinceUtc.HasValue)
		{
			ImGui.SameLine();
			ImGui.SetCursorPosY(ImGui.GetCursorPosY() + (headerLineHeight - ImGui.GetTextLineHeight()));
			ImU8String val = default(ImU8String);
			((ImU8String)(ref val))._002Ector(3, 1);
			((ImU8String)(ref val)).AppendLiteral("-  ");
			((ImU8String)(ref val)).AppendFormatted<string>(FormatElapsed(DateTime.UtcNow - broadcast.LiveSinceUtc.Value));
			ImGui.TextDisabled(val);
		}
		ImGui.Spacing();
		Vector2 avail = ImGui.GetContentRegionAvail();
		VisualizerWidget.Style style = (VisualizerWidget.Style)plugin.Configuration.ListenerVisualizerStyle;
		Vector4 overlayAccent = Theme.NeutralAccent;
		if (broadcast.IsHostSpotifyModeActive)
		{
			DrawListenerDeckHalf(size: new Vector2(avail.X, ListenerVisualizerHeight), id: "##listenerA", title: broadcast.NowPlayingTitleA, positionSeconds: broadcast.NowPlayingPositionSecondsA, durationSeconds: broadcast.NowPlayingDurationSecondsA, isReconnecting: broadcast.IsListenerReconnecting, label: "", spectrumAccent: Theme.CyanAccent, overlayAccent: overlayAccent, spectrum: plugin.AudioHostClient.LatestListenSpectrumA, style: style, reactivity: plugin.Configuration.ListenerVisualizerSensitivity);
		}
		else
		{
			Vector2 halfSize = new Vector2(avail.X, ListenerVisualizerHeight / 2f);
			DrawListenerDeckHalf("##listenerA", broadcast.NowPlayingTitleA, broadcast.NowPlayingPositionSecondsA, broadcast.NowPlayingDurationSecondsA, broadcast.IsListenerReconnecting, "A", halfSize, Theme.CyanAccent, overlayAccent, plugin.AudioHostClient.LatestListenSpectrumA, style, plugin.Configuration.ListenerVisualizerSensitivity);
			DrawListenerDeckHalf("##listenerB", broadcast.NowPlayingTitleB, broadcast.NowPlayingPositionSecondsB, broadcast.NowPlayingDurationSecondsB, broadcast.IsListenerReconnecting, "B", halfSize, Theme.OrangeAccent, overlayAccent, plugin.AudioHostClient.LatestListenSpectrumB, style, plugin.Configuration.ListenerVisualizerSensitivity);
		}
		ImGui.Spacing();
		ImGui.Spacing();
		if (PanelButton.Draw("##leaveShow", plugin.Fonts.Icon, (FontAwesomeIcon)62197, "Leave Show", new Vector2(avail.X, 32f * Scale), Theme.NeutralAccent))
		{
			plugin.NotifyManualDisconnectRequested();
			plugin.AudioHostClient.Send("DisconnectFromRemote", new object());
		}
		ImGui.Spacing();
		if (PanelButton.Draw("##viewOtherShows", plugin.Fonts.Icon, (FontAwesomeIcon)61612, "View Other Shows", new Vector2(avail.X, 32f * Scale), Theme.CyanAccent))
		{
			viewBeforeBrowseShows = currentView;
			pendingView = ViewMode.BrowseShows;
			plugin.AudioHostClient.Send("RequestPublicShows", new object());
		}
	}

	private void DrawMinimizedListenerBody(BroadcastStatusMessage broadcast)
	{
		Vector2 size = ImGui.GetContentRegionAvail();
		VisualizerWidget.Style style = (VisualizerWidget.Style)plugin.Configuration.ListenerVisualizerStyle;
		Vector4 overlayAccent = Theme.NeutralAccent;
		if (broadcast.IsHostSpotifyModeActive)
		{
			Vector2 originSpotify = ImGui.GetCursorScreenPos();
			bool clickedSpotify = VisualizerWidget.Draw("##listenerMiniA", plugin.AudioHostClient.LatestListenSpectrumA, size, Theme.CyanAccent, style, plugin.Configuration.ListenerVisualizerSensitivity, MinimizedMirrorCenterOffset);
			bool num = DrawMinimizedInteraction(clickedSpotify);
			if (broadcast.IsListenerReconnecting)
			{
				DrawReconnectingBanner(originSpotify, size, Scale);
			}
			else
			{
				DrawMinimizedListenerTrackOverlay(originSpotify, size, broadcast.NowPlayingTitleA, broadcast.NowPlayingPositionSecondsA, broadcast.NowPlayingDurationSecondsA, "", overlayAccent, Scale);
			}
			if (num)
			{
				isMinimized = false;
			}
			return;
		}
		Vector2 halfSize = new Vector2(size.X, size.Y / 2f);
		Vector2 originA = ImGui.GetCursorScreenPos();
		bool clickedA = VisualizerWidget.Draw("##listenerMiniA", plugin.AudioHostClient.LatestListenSpectrumA, halfSize, Theme.CyanAccent, style, plugin.Configuration.ListenerVisualizerSensitivity, MinimizedMirrorCenterOffset);
		bool num2 = DrawMinimizedInteraction(clickedA);
		if (broadcast.IsListenerReconnecting)
		{
			DrawReconnectingBanner(originA, halfSize, Scale);
		}
		else
		{
			DrawMinimizedListenerTrackOverlay(originA, halfSize, broadcast.NowPlayingTitleA, broadcast.NowPlayingPositionSecondsA, broadcast.NowPlayingDurationSecondsA, "A", overlayAccent, Scale);
		}
		Vector2 originB = ImGui.GetCursorScreenPos();
		bool clickedB = VisualizerWidget.Draw("##listenerMiniB", plugin.AudioHostClient.LatestListenSpectrumB, halfSize, Theme.OrangeAccent, style, plugin.Configuration.ListenerVisualizerSensitivity, MinimizedMirrorCenterOffset);
		bool restoreB = DrawMinimizedInteraction(clickedB);
		if (broadcast.IsListenerReconnecting)
		{
			DrawReconnectingBanner(originB, halfSize, Scale);
		}
		else
		{
			DrawMinimizedListenerTrackOverlay(originB, halfSize, broadcast.NowPlayingTitleB, broadcast.NowPlayingPositionSecondsB, broadcast.NowPlayingDurationSecondsB, "B", overlayAccent, Scale);
		}
		if (num2 || restoreB)
		{
			isMinimized = false;
		}
	}

	private static void DrawReconnectingBanner(Vector2 origin, Vector2 size, float scale)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		float stripHeight = 34f * scale;
		((ImDrawListPtr)(ref drawList)).AddRectFilled(origin, origin + new Vector2(size.X, stripHeight), ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.55f)));
		Vector2 padding = new Vector2(6f * scale, 3f * scale);
		((ImDrawListPtr)(ref drawList)).AddText(origin + padding, ImGui.GetColorU32(Theme.OrangeAccent), ImU8String.op_Implicit("Reconnecting..."));
	}

	private void DrawListenerDeckHalf(string id, string? title, double positionSeconds, double durationSeconds, bool isReconnecting, string label, Vector2 size, Vector4 spectrumAccent, Vector4 overlayAccent, float[] spectrum, VisualizerWidget.Style style, float reactivity = 1f)
	{
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_009c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0115: Unknown result type (might be due to invalid IL or missing references)
		//IL_0128: Unknown result type (might be due to invalid IL or missing references)
		//IL_0145: Unknown result type (might be due to invalid IL or missing references)
		ImGui.PushStyleVar((ImGuiStyleVar)1, Vector2.Zero);
		ImGui.BeginChild(ImU8String.op_Implicit(id + "Half"), size, false, (ImGuiWindowFlags)128);
		ImGui.SetWindowFontScale(Scale);
		string displayTitle = ((!string.IsNullOrEmpty(label)) ? (isReconnecting ? (label + ": Reconnecting...") : (label + ": " + (title ?? "No track loaded"))) : (isReconnecting ? "Reconnecting..." : (title ?? "No track loaded")));
		Vector4 vector = (isReconnecting ? Theme.OrangeAccent : spectrumAccent);
		ImGui.TextColored(ref vector, ImU8String.op_Implicit(TruncateToWidth(displayTitle, size.X)));
		ImGui.Spacing();
		Vector2 barSize = new Vector2(size.X, 5f * Scale);
		double duration = Math.Max(durationSeconds, 0.01);
		float progress = (float)Math.Clamp(positionSeconds / duration, 0.0, 1.0);
		DrawMiniProgressBar(ImGui.GetCursorScreenPos(), barSize, progress, overlayAccent);
		ImGui.Dummy(barSize);
		string total = FormatTime(durationSeconds);
		ImGui.TextDisabled(ImU8String.op_Implicit(FormatTime(positionSeconds)));
		ImGui.SameLine(size.X - ImGui.CalcTextSize(ImU8String.op_Implicit(total), false, -1f).X);
		ImGui.TextDisabled(ImU8String.op_Implicit(total));
		ImGui.Spacing();
		Vector2 visualizerSize = new Vector2(size.X, MathF.Max(1f, ImGui.GetContentRegionAvail().Y));
		VisualizerWidget.Draw(id, spectrum, visualizerSize, spectrumAccent, style, reactivity);
		ImGui.EndChild();
		ImGui.PopStyleVar();
	}

	private static void DrawMinimizedListenerTrackOverlay(Vector2 origin, Vector2 size, string? title, double positionSeconds, double durationSeconds, string label, Vector4 accent, float scale)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		float stripHeight = 20f * scale;
		Vector2 padding = new Vector2(6f * scale, 2f * scale);
		string displayText = (string.IsNullOrEmpty(label) ? (title ?? "No track loaded") : (label + ": " + (title ?? "No track loaded")));
		((ImDrawListPtr)(ref drawList)).AddRectFilled(origin, origin + new Vector2(size.X, stripHeight), ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.55f)));
		((ImDrawListPtr)(ref drawList)).AddText(origin + padding, ImGui.GetColorU32(Theme.Text), ImU8String.op_Implicit(TruncateToWidth(displayText, size.X - padding.X * 2f)));
		if (!string.IsNullOrEmpty(title))
		{
			Vector2 barSize = new Vector2(size.X - padding.X * 2f, 5f * scale);
			Vector2 origin2 = new Vector2(origin.X + padding.X, origin.Y + stripHeight + 2f * scale);
			float progress = ((durationSeconds > 0.0) ? ((float)(positionSeconds / durationSeconds)) : 0f);
			DrawMiniProgressBar(origin2, barSize, progress, accent);
		}
	}

	private static void DrawMiniProgressBar(Vector2 origin, Vector2 size, float progress, Vector4 accent)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0005: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		float rounding = size.Y / 2f;
		((ImDrawListPtr)(ref drawList)).AddRectFilled(origin, origin + size, ImGui.GetColorU32(new Vector4(0.03f, 0.03f, 0.045f, 1f)), rounding);
		float fillWidth = size.X * Math.Clamp(progress, 0f, 1f);
		if (fillWidth > 1f)
		{
			ImDrawFlags fillFlags = (ImDrawFlags)((progress >= 0.995f) ? 240 : 80);
			((ImDrawListPtr)(ref drawList)).AddRectFilled(origin, origin + new Vector2(fillWidth, size.Y), ImGui.GetColorU32(accent), rounding, fillFlags);
		}
	}

	private void DrawMinimizedDeckBody(MixerStatusMessage status)
	{
		Vector2 origin = ImGui.GetCursorScreenPos();
		Vector2 size = ImGui.GetContentRegionAvail();
		bool restore = false;
		if (status.SpotifyMode.IsActive)
		{
			ImGui.SetCursorScreenPos(origin);
			if (DrawMinimizedDeckHalf(DeckId.A, status, size, Theme.CyanAccent))
			{
				restore = true;
			}
		}
		else
		{
			float halfHeight = size.Y / 2f;
			ImGui.SetCursorScreenPos(origin);
			if (DrawMinimizedDeckHalf(DeckId.A, status, new Vector2(size.X, halfHeight), Theme.CyanAccent))
			{
				restore = true;
			}
			ImGui.SetCursorScreenPos(origin + new Vector2(0f, halfHeight));
			if (DrawMinimizedDeckHalf(DeckId.B, status, new Vector2(size.X, halfHeight), Theme.OrangeAccent))
			{
				restore = true;
			}
		}
		if (restore)
		{
			isMinimized = false;
		}
	}

	private bool DrawMinimizedDeckHalf(DeckId deckId, MixerStatusMessage status, Vector2 size, Vector4 accent)
	{
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		//IL_009e: Unknown result type (might be due to invalid IL or missing references)
		Vector2 origin = ImGui.GetCursorScreenPos();
		float[] spectrum = ((deckId == DeckId.A) ? plugin.AudioHostClient.LatestSpectrumA : plugin.AudioHostClient.LatestSpectrumB);
		VisualizerWidget.Style deckStyle = (VisualizerWidget.Style)plugin.Configuration.DeckVisualizerStyle;
		bool clicked = VisualizerWidget.Draw($"##deckMini{deckId}", spectrum, size, accent, deckStyle, plugin.Configuration.DeckVisualizerSensitivity, MinimizedMirrorCenterOffset);
		bool num = deckId == DeckId.A && status.SpotifyMode.IsActive;
		ImGuiIOPtr iO = ImGui.GetIO();
		bool shiftHeld = ((ImGuiIOPtr)(ref iO)).KeyShift;
		if (num && ImGui.IsItemHovered() && ImGui.IsMouseClicked((ImGuiMouseButton)1))
		{
			plugin.AudioHostClient.Send(shiftHeld ? "SpotifySkipPrevious" : "SpotifySkipNext", new object());
		}
		bool shiftClicked = num && shiftHeld && clicked;
		if (shiftClicked)
		{
			plugin.AudioHostClient.Send("SpotifyTogglePlayPause", new object());
		}
		bool result = DrawMinimizedInteraction(!shiftClicked && clicked);
		DrawMiniDeckHalfOverlay(deckId, status, origin, size, accent);
		return result;
	}

	private void DrawMiniDeckHalfOverlay(DeckId deckId, MixerStatusMessage status, Vector2 origin, Vector2 size, Vector4 accent)
	{
		//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fd: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d7: Unknown result type (might be due to invalid IL or missing references)
		SpotifyModeStatusMessage spotifyMode = status.SpotifyMode;
		ExternalInputModeStatusMessage externalInputMode = status.ExternalInputMode;
		bool showSpotify = deckId == DeckId.A && spotifyMode.IsActive && !string.IsNullOrEmpty(spotifyMode.NowPlayingTitle);
		bool showExternalInput = ((deckId == DeckId.A) ? externalInputMode.IsActive : externalInputMode.IsSecondActive);
		string title;
		double positionSeconds;
		double durationSeconds;
		if (showSpotify)
		{
			string artistPart = (string.IsNullOrEmpty(spotifyMode.NowPlayingArtist) ? string.Empty : (" - " + spotifyMode.NowPlayingArtist));
			title = spotifyMode.NowPlayingTitle + artistPart;
			positionSeconds = spotifyMode.NowPlayingPositionSeconds;
			durationSeconds = spotifyMode.NowPlayingDurationSeconds;
		}
		else if (showExternalInput)
		{
			title = ((deckId == DeckId.A) ? externalInputMode.DeviceName : externalInputMode.DeviceName2) ?? "External Input";
			positionSeconds = 1.0;
			durationSeconds = 1.0;
		}
		else
		{
			DeckStatus deck = ((deckId == DeckId.A) ? status.DeckA : status.DeckB);
			title = (deck.HasTrack ? deck.TrackTitle : null);
			positionSeconds = deck.PositionSeconds;
			durationSeconds = deck.DurationSeconds;
		}
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		float stripHeight = 20f * Scale;
		((ImDrawListPtr)(ref drawList)).AddRectFilled(origin, origin + new Vector2(size.X, stripHeight), ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.55f)));
		string displayText = ((deckId == DeckId.A && spotifyMode.IsActive) ? (title ?? "No track loaded") : (((deckId == DeckId.A) ? "A" : "B") + ": " + (title ?? "No track loaded")));
		Vector2 padding = new Vector2(6f * Scale, 2f * Scale);
		((ImDrawListPtr)(ref drawList)).AddText(origin + padding, ImGui.GetColorU32(Theme.Text), ImU8String.op_Implicit(TruncateToWidth(displayText, size.X - padding.X * 2f)));
		if (title != null)
		{
			Vector2 barSize = new Vector2(size.X - padding.X * 2f, 5f * Scale);
			ImGui.SetCursorScreenPos(new Vector2(origin.X + padding.X, origin.Y + stripHeight + 2f * Scale));
			ref float? pendingSeek = ref deckId == DeckId.A ? ref pendingSeekA : ref pendingSeekB;
			if (pendingSeek.HasValue && Math.Abs(positionSeconds - (double)pendingSeek.Value) < 0.5)
			{
				pendingSeek = null;
			}
			float position = pendingSeek ?? ((float)positionSeconds);
			float duration = (float)Math.Max(durationSeconds, 0.01);
			string id = $"##miniSeek{deckId}";
			Vector4? accent2 = accent;
			bool interactive = !showSpotify && !showExternalInput;
			if (SeekBar.Draw(id, ref position, 0f, duration, barSize, accent2, null, interactive))
			{
				pendingSeek = position;
				plugin.AudioHostClient.Send("SetPosition", new SetPositionCommand
				{
					Deck = deckId,
					PositionSeconds = position
				});
			}
		}
	}

	private bool DrawMinimizedInteraction(bool clicked)
	{
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		if (ImGui.IsItemActivated())
		{
			miniBoxDraggedThisPress = false;
		}
		if (ImGui.IsItemActive() && !plugin.Configuration.IsWindowLocked && ImGui.IsMouseDragging((ImGuiMouseButton)0))
		{
			ImGuiIOPtr iO = ImGui.GetIO();
			Vector2 delta = ((ImGuiIOPtr)(ref iO)).MouseDelta;
			if (delta != Vector2.Zero)
			{
				positionAnimTarget = null;
				ImGui.SetWindowPos(ImGui.GetWindowPos() + delta, (ImGuiCond)0);
				miniBoxDraggedThisPress = true;
			}
		}
		if (clicked)
		{
			return !miniBoxDraggedThisPress;
		}
		return false;
	}

	private static string TruncateToWidth(string text, float maxWidth)
	{
		return UiHelpers.TruncateToWidth(text, maxWidth);
	}

	private static Vector4 DeckGradientColor(float t)
	{
		if (!(t <= 0.5f))
		{
			return Vector4.Lerp(Theme.NeutralAccent, Theme.OrangeAccent, (t - 0.5f) * 2f);
		}
		return Vector4.Lerp(Theme.CyanAccent, Theme.NeutralAccent, t * 2f);
	}

	private void DrawWindowChrome()
	{
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		Vector2 pos = ImGui.GetWindowPos();
		Vector2 size = ImGui.GetWindowSize();
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		ImGuiStylePtr style = ImGui.GetStyle();
		float rounding = ((ImGuiStylePtr)(ref style)).WindowRounding;
		float thickness = 3f * Scale;
		((ImDrawListPtr)(ref drawList)).PushClipRect(pos - new Vector2(thickness, thickness), pos + size + new Vector2(thickness, thickness), false);
		List<Vector2> points = BuildRoundedRectPoints(pos, size, rounding);
		for (int i = 0; i < points.Count; i++)
		{
			Vector2 p0 = points[i];
			Vector2 p1 = points[(i + 1) % points.Count];
			Vector4 color = DeckGradientColor(Math.Clamp(((p0.X + p1.X) / 2f - pos.X) / MathF.Max(1f, size.X), 0f, 1f));
			((ImDrawListPtr)(ref drawList)).AddLine(p0, p1, ImGui.GetColorU32(color), thickness);
		}
		((ImDrawListPtr)(ref drawList)).PopClipRect();
	}

	private static List<Vector2> BuildRoundedRectPoints(Vector2 pos, Vector2 size, float r)
	{
		List<Vector2> points = new List<Vector2>();
		float straightX = MathF.Max(0f, size.X - 2f * r);
		float straightY = MathF.Max(0f, size.Y - 2f * r);
		AddEdge(new Vector2(pos.X + r, pos.Y), new Vector2(pos.X + r + straightX, pos.Y));
		AddArc(new Vector2(pos.X + size.X - r, pos.Y + r), -(float)Math.PI / 2f);
		AddEdge(new Vector2(pos.X + size.X, pos.Y + r), new Vector2(pos.X + size.X, pos.Y + r + straightY));
		AddArc(new Vector2(pos.X + size.X - r, pos.Y + size.Y - r), 0f);
		AddEdge(new Vector2(pos.X + size.X - r, pos.Y + size.Y), new Vector2(pos.X + size.X - r - straightX, pos.Y + size.Y));
		AddArc(new Vector2(pos.X + r, pos.Y + size.Y - r), (float)Math.PI / 2f);
		AddEdge(new Vector2(pos.X, pos.Y + size.Y - r), new Vector2(pos.X, pos.Y + r));
		AddArc(new Vector2(pos.X + r, pos.Y + r), (float)Math.PI);
		return points;
		void AddArc(Vector2 center, float startAngle)
		{
			for (int i = 0; i <= 16; i++)
			{
				float a = startAngle + (float)i / 16f * ((float)Math.PI / 2f);
				points.Add(center + new Vector2(MathF.Cos(a), MathF.Sin(a)) * r);
			}
		}
		void AddEdge(Vector2 from, Vector2 to)
		{
			int steps = Math.Max(1, (int)(Vector2.Distance(from, to) / 20f));
			for (int i = 0; i < steps; i++)
			{
				points.Add(Vector2.Lerp(from, to, (float)i / (float)steps));
			}
		}
	}

	private void DrawHeader()
	{
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0be2: Unknown result type (might be due to invalid IL or missing references)
		//IL_0dfe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c73: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a09: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a20: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e23: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e32: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e41: Unknown result type (might be due to invalid IL or missing references)
		//IL_0e55: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f08: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f44: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f64: Unknown result type (might be due to invalid IL or missing references)
		//IL_0f6e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0dee: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c0b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a4b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0a3b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0fa0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0c9c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b4b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0b61: Unknown result type (might be due to invalid IL or missing references)
		//IL_0ce0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0cf5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d27: Unknown result type (might be due to invalid IL or missing references)
		//IL_0d3d: Unknown result type (might be due to invalid IL or missing references)
		//IL_10e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_1123: Unknown result type (might be due to invalid IL or missing references)
		if (reportBugSending)
		{
			BugReportResultMessage result = plugin.AudioHostClient.ConsumeBugReportResult();
			if (result != null)
			{
				reportBugSending = false;
				reportBugSendResult = result;
			}
		}
		if (reportShowSending)
		{
			ReportShowResultMessage result2 = plugin.AudioHostClient.ConsumeReportShowResult();
			if (result2 != null)
			{
				reportShowSending = false;
				reportShowSendResult = result2;
			}
		}
		if (djProfileSaveSending)
		{
			DjProfileSaveResultMessage result3 = plugin.AudioHostClient.ConsumeDjProfileSaveResult();
			if (result3 == null)
			{
				float num = djProfileSaveElapsed;
				ImGuiIOPtr iO = ImGui.GetIO();
				djProfileSaveElapsed = num + ((ImGuiIOPtr)(ref iO)).DeltaTime;
				if (djProfileSaveElapsed >= 20f)
				{
					djProfileSaveSending = false;
					djProfileSaveResult = new DjProfileSaveResultMessage
					{
						Success = false,
						Error = "No response from AudioHost - try again, or restart the plugin if this keeps happening."
					};
				}
			}
			if (result3 != null)
			{
				djProfileSaveSending = false;
				djProfileSaveResult = result3;
				if (result3.Success && result3.ProfileId != null)
				{
					editingDjProfileId = result3.ProfileId;
					IPlayerCharacter localPlayer = Plugin.ObjectTable.LocalPlayer;
					string characterName = ((localPlayer != null) ? ((IGameObject)localPlayer).Name.TextValue : null) ?? string.Empty;
					if (djEditAvatarUploadPath != null)
					{
						plugin.AudioHostClient.Send("SetDjProfileImage", new SetDjProfileImageCommand
						{
							ProfileId = result3.ProfileId,
							CharacterName = characterName,
							Slot = "avatar",
							SourceFilePath = djEditAvatarUploadPath
						});
						djEditAvatarUploadPath = null;
					}
					if (djEditBannerUploadPath != null)
					{
						plugin.AudioHostClient.Send("SetDjProfileImage", new SetDjProfileImageCommand
						{
							ProfileId = result3.ProfileId,
							CharacterName = characterName,
							Slot = "banner",
							SourceFilePath = djEditBannerUploadPath
						});
						djEditBannerUploadPath = null;
					}
					plugin.AudioHostClient.Send("RequestDjProfiles", new RequestDjProfilesMessage
					{
						RequesterCharacterName = characterName
					});
					plugin.AudioHostClient.Send("GetDjProfileDetail", new GetDjProfileDetailMessage
					{
						Id = result3.ProfileId,
						RequesterCharacterName = characterName
					});
				}
				if (result3.Success && pendingDjProfileEditExit.HasValue)
				{
					pendingView = pendingDjProfileEditExit.Value;
					pendingDjProfileEditExit = null;
				}
			}
		}
		if (djProfileDeleteSending)
		{
			DjProfileDeleteResultMessage result4 = plugin.AudioHostClient.ConsumeDjProfileDeleteResult();
			if (result4 != null)
			{
				djProfileDeleteSending = false;
				djProfileDeleteResult = result4;
				if (result4.Success)
				{
					AudioHostClient audioHostClient = plugin.AudioHostClient;
					RequestDjProfilesMessage requestDjProfilesMessage = new RequestDjProfilesMessage();
					IPlayerCharacter localPlayer2 = Plugin.ObjectTable.LocalPlayer;
					requestDjProfilesMessage.RequesterCharacterName = ((localPlayer2 != null) ? ((IGameObject)localPlayer2).Name.TextValue : null) ?? string.Empty;
					audioHostClient.Send("RequestDjProfiles", requestDjProfilesMessage);
					pendingView = ViewMode.DjList;
				}
			}
		}
		if (djProfileReportSending)
		{
			DjProfileReportAckMessage result5 = plugin.AudioHostClient.ConsumeDjProfileReportResult();
			if (result5 != null)
			{
				djProfileReportSending = false;
				djProfileReportSendResult = result5;
			}
		}
		DjProfileLikeResultMessage likeResult = plugin.AudioHostClient.ConsumeDjProfileLikeResult();
		if (likeResult != null)
		{
			djProfileLikePending.Remove(likeResult.ProfileId);
			if (likeResult.Success)
			{
				DjProfileSummaryDto cachedProfile = plugin.AudioHostClient.LatestDjProfiles?.Profiles.FirstOrDefault((DjProfileSummaryDto p) => p.Id == likeResult.ProfileId);
				if (cachedProfile != null)
				{
					cachedProfile.LikeCount = likeResult.LikeCount;
					cachedProfile.IsLikedByRequester = likeResult.IsLiked;
				}
				DjProfileDetailSnapshotMessage cachedDetail = plugin.AudioHostClient.LatestDjProfileDetail;
				if (cachedDetail?.Profile != null && cachedDetail.Profile.Id == likeResult.ProfileId)
				{
					cachedDetail.Profile.LikeCount = likeResult.LikeCount;
					cachedDetail.Profile.IsLikedByRequester = likeResult.IsLiked;
				}
			}
		}
		DjProfileFollowResultMessage followResult = plugin.AudioHostClient.ConsumeDjProfileFollowResult();
		if (followResult != null)
		{
			djProfileFollowPending.Remove(followResult.ProfileId);
			if (followResult.Success)
			{
				DjProfileSummaryDto cachedProfile2 = plugin.AudioHostClient.LatestDjProfiles?.Profiles.FirstOrDefault((DjProfileSummaryDto p) => p.Id == followResult.ProfileId);
				if (cachedProfile2 != null)
				{
					cachedProfile2.FollowerCount = followResult.FollowerCount;
					cachedProfile2.IsFollowedByRequester = followResult.IsFollowing;
				}
				DjProfileDetailSnapshotMessage cachedDetail2 = plugin.AudioHostClient.LatestDjProfileDetail;
				if (cachedDetail2?.Profile != null && cachedDetail2.Profile.Id == followResult.ProfileId)
				{
					cachedDetail2.Profile.FollowerCount = followResult.FollowerCount;
					cachedDetail2.Profile.IsFollowedByRequester = followResult.IsFollowing;
				}
			}
		}
		bool isBroadcastLiveNow = plugin.AudioHostClient.LatestStatus.Broadcast.IsLive;
		if (isBroadcastLiveNow && !wasBroadcastLiveLastFrame)
		{
			string imageToSend = stagedShowImagePath ?? (File.Exists(LastShowImagePath) ? LastShowImagePath : null);
			if (imageToSend != null)
			{
				plugin.AudioHostClient.Send("SetShowImage", new SetShowImageCommand
				{
					SourceFilePath = imageToSend
				});
			}
			stagedShowImagePath = null;
		}
		wasBroadcastLiveLastFrame = isBroadcastLiveNow;
		DjProfileImageAckMessage imageResult = plugin.AudioHostClient.ConsumeDjProfileImageResult();
		if (imageResult != null && imageResult.Success)
		{
			lock (djProfileImageGate)
			{
				if (string.Equals(imageResult.Slot, "banner", StringComparison.OrdinalIgnoreCase))
				{
					if (djProfileBannerTextureForId == imageResult.ProfileId)
					{
						((IDisposable)djProfileBannerTexture)?.Dispose();
						djProfileBannerTexture = null;
						djProfileBannerTextureForId = null;
					}
				}
				else
				{
					if (djProfileAvatarCache.TryGetValue(imageResult.ProfileId, out IDalamudTextureWrap staleTexture))
					{
						((IDisposable)staleTexture)?.Dispose();
					}
					djProfileAvatarCache.Remove(imageResult.ProfileId);
					djProfileAvatarLoading.Remove(imageResult.ProfileId);
				}
			}
			IPlayerCharacter localPlayer3 = Plugin.ObjectTable.LocalPlayer;
			string characterName2 = ((localPlayer3 != null) ? ((IGameObject)localPlayer3).Name.TextValue : null) ?? string.Empty;
			plugin.AudioHostClient.Send("RequestDjProfiles", new RequestDjProfilesMessage
			{
				RequesterCharacterName = characterName2
			});
			plugin.AudioHostClient.Send("GetDjProfileDetail", new GetDjProfileDetailMessage
			{
				Id = imageResult.ProfileId,
				RequesterCharacterName = characterName2
			});
		}
		if (pendingEditProfileIdOnDetailLoad != null)
		{
			DjProfileDetailSnapshotMessage loadedDetail = plugin.AudioHostClient.LatestDjProfileDetail;
			if (loadedDetail?.Profile?.Id == pendingEditProfileIdOnDetailLoad)
			{
				SeedDjEditBuffersFrom(loadedDetail.Profile);
				editingDjProfileId = loadedDetail.Profile.Id;
				viewBeforeDjProfileEdit = ViewMode.DjList;
				pendingView = ViewMode.DjProfileEdit;
				pendingEditProfileIdOnDetailLoad = null;
			}
			else if (loadedDetail != null && loadedDetail.Error != null)
			{
				pendingEditProfileIdOnDetailLoad = null;
			}
		}
		DjProfileDetailDto ownDetail = plugin.AudioHostClient.LatestDjProfileDetail?.Profile;
		if (ownDetail != null && ownDetail.IsOwnProfile)
		{
			ownSavedVenuesCache = ownDetail.SavedVenues;
		}
		if (currentView == ViewMode.Welcome || currentView == ViewMode.JoinShow || currentView == ViewMode.BrowseShows || currentView == ViewMode.DjList || currentView == ViewMode.DjProfile || currentView == ViewMode.DjProfileEdit)
		{
			DrawOnboardingHeader();
			return;
		}
		float buttonSize = 32f * Scale;
		float gap = 10f * Scale;
		bool num2 = currentView == ViewMode.Listener;
		bool showLock = !num2;
		bool showClose = !num2;
		bool showProximity;
		bool num3 = (showProximity = currentView == ViewMode.Deck || currentView == ViewMode.Settings);
		bool showMinimize = num3 || currentView == ViewMode.Listener;
		bool showReportBug = num3;
		bool showSpotify = num3;
		bool showExternalInput = num3;
		bool showHostLobby = num3 && plugin.AudioHostClient.LatestStatus.Broadcast.IsLive;
		bool showBrowseShows = num3;
		bool showSongRequest = num2;
		bool showListenerVolume = num2;
		int buttonCount = (showLock ? 1 : 0) + (showProximity ? 1 : 0) + (showReportBug ? 1 : 0) + (showSpotify ? 1 : 0) + (showExternalInput ? 1 : 0) + (showHostLobby ? 1 : 0) + (showBrowseShows ? 1 : 0) + 1 + (showMinimize ? 1 : 0) + (showClose ? 1 : 0);
		float totalWidth = buttonSize * (float)buttonCount + gap * (float)(buttonCount - 1);
		float fullWidth = ImGui.GetContentRegionAvail().X;
		Vector2 rowStart = ImGui.GetCursorScreenPos();
		float rowHeight;
		using (plugin.Fonts.Header.PushSafe())
		{
			rowHeight = ImGui.GetFontSize() + 6f;
			DrawCenteredLogo(Scale, totalWidth + gap);
		}
		if (showProximity)
		{
			DrawLiveIndicator(rowStart, rowHeight, plugin.AudioHostClient.LatestStatus.Broadcast);
		}
		else if (showSongRequest)
		{
			Vector2 cursorPos = ImGui.GetCursorPos();
			ImGui.SetCursorScreenPos(rowStart);
			if (DrawIconOnlyButton("##songRequest", plugin.Fonts.Icon, (FontAwesomeIcon)61587, "Request a Song", buttonSize, Theme.NeutralAccent, plugin.SongRequestWindow.IsExpanded))
			{
				plugin.SongRequestWindow.IsExpanded = !plugin.SongRequestWindow.IsExpanded;
			}
			if (showListenerVolume)
			{
				ImGui.SameLine(0f, gap);
				if (DrawIconOnlyButton(icon: (FontAwesomeIcon)((plugin.Configuration.ListenerVolume <= 0.01f) ? 63145 : 61480), id: "##listenerVolume", iconFont: plugin.Fonts.Icon, tooltip: "Your Volume", size: buttonSize, accent: Theme.NeutralAccent, active: false))
				{
					ImGui.OpenPopup(ImU8String.op_Implicit("##listenerVolumePopup"), (ImGuiPopupFlags)0);
				}
				if (ImGui.BeginPopup(ImU8String.op_Implicit("##listenerVolumePopup"), (ImGuiWindowFlags)4))
				{
					ImGui.SetWindowFontScale(Scale);
					float volumePercent = plugin.Configuration.ListenerVolume * 100f;
					ImGui.SetNextItemWidth(180f * Scale);
					ImGui.PushStyleVar((ImGuiStyleVar)12, 1f);
					ImGui.PushStyleVar((ImGuiStyleVar)10, new Vector2(8f * Scale, 8f * Scale));
					ImGui.PushStyleColor((ImGuiCol)7, Theme.Background);
					ImGui.PushStyleColor((ImGuiCol)8, new Vector4(0.16f, 0.16f, 0.2f, 1f));
					ImGui.PushStyleColor((ImGuiCol)9, new Vector4(Theme.NeutralAccent.X, Theme.NeutralAccent.Y, Theme.NeutralAccent.Z, 0.25f));
					ImGui.PushStyleColor((ImGuiCol)5, new Vector4(Theme.NeutralAccent.X, Theme.NeutralAccent.Y, Theme.NeutralAccent.Z, 0.6f));
					bool num4 = ImGui.SliderFloat(ImU8String.op_Implicit("##listenVolume"), ref volumePercent, 0f, 150f, ImU8String.op_Implicit("%.0f%%"), (ImGuiSliderFlags)0);
					ImGui.PopStyleColor(3);
					ImGui.PopStyleVar(2);
					if (num4)
					{
						plugin.Configuration.ListenerVolume = volumePercent / 100f;
						plugin.Configuration.Save();
					}
					ImGui.EndPopup();
				}
			}
			ImGui.SetCursorPos(cursorPos);
		}
		bool isFirstButton = true;
		if (showLock)
		{
			NextButtonSlot();
			bool locked = plugin.Configuration.IsWindowLocked;
			FontAwesomeIcon lockIcon = (FontAwesomeIcon)(locked ? 61475 : 62401);
			string lockTooltip = (locked ? "Unlock window position" : "Lock window position");
			if (DrawIconOnlyButton("##lock", plugin.Fonts.Icon, lockIcon, lockTooltip, buttonSize, Theme.NeutralAccent, locked))
			{
				plugin.Configuration.IsWindowLocked = !locked;
				plugin.Configuration.Save();
			}
		}
		if (showProximity)
		{
			NextButtonSlot();
			bool proximity = plugin.Configuration.IsProximityAudio;
			FontAwesomeIcon proximityIcon = (FontAwesomeIcon)(proximity ? 62405 : 61931);
			string proximityTooltip = (proximity ? "Proximity Audio - listeners only hear you near your character (right-click to set the range)" : "Global Audio - listeners hear you from anywhere");
			if (DrawIconOnlyButton("##proximity", plugin.Fonts.Icon, proximityIcon, proximityTooltip, buttonSize, Theme.NeutralAccent, proximity))
			{
				plugin.Configuration.IsProximityAudio = !proximity;
				plugin.Configuration.Save();
				SendProximitySettings();
			}
			if (ImGui.BeginPopupContextItem(ImU8String.op_Implicit("##proximity"), (ImGuiPopupFlags)1))
			{
				ImGui.TextDisabled(ImU8String.op_Implicit("Proximity Range"));
				float range = plugin.Configuration.ProximityRange;
				ImGui.SetNextItemWidth(160f * Scale);
				ImGui.SliderFloat(ImU8String.op_Implicit("##proximityRange"), ref range, 5f, 100f, ImU8String.op_Implicit("%.0f yalms"), (ImGuiSliderFlags)0);
				plugin.Configuration.ProximityRange = range;
				if (ImGui.IsItemDeactivatedAfterEdit())
				{
					plugin.Configuration.Save();
					SendProximitySettings();
				}
				ImGui.EndPopup();
			}
		}
		if (showReportBug)
		{
			NextButtonSlot();
			if (DrawIconOnlyButton("##reportBug", plugin.Fonts.Icon, (FontAwesomeIcon)61832, "Report a Bug", buttonSize, Theme.OrangeAccent, active: false))
			{
				reportBugDescriptionBuffer = string.Empty;
				reportBugDiscordNameBuffer = plugin.Configuration.LastReportBugDiscordName ?? string.Empty;
				reportBugSendResult = null;
				ImGui.OpenPopup(ImU8String.op_Implicit("##reportBugPopup"), (ImGuiPopupFlags)0);
			}
			if (ImGui.BeginPopup(ImU8String.op_Implicit("##reportBugPopup"), (ImGuiWindowFlags)0))
			{
				ImGui.SetWindowFontScale(Scale);
				ImGui.TextColored(ref Theme.OrangeAccent, ImU8String.op_Implicit("Report a Bug"));
				ImGui.TextDisabled(ImU8String.op_Implicit("Sends your AudioHost session log, plugin version, and current"));
				ImGui.TextDisabled(ImU8String.op_Implicit("status straight to the developer - nothing else on this PC."));
				ImGui.Spacing();
				ImGui.TextDisabled(ImU8String.op_Implicit("What happened? (optional)"));
				ImGui.PushStyleVar((ImGuiStyleVar)12, 1f);
				ImGui.PushStyleColor((ImGuiCol)7, Theme.Background);
				ImGui.PushStyleColor((ImGuiCol)8, new Vector4(0.16f, 0.16f, 0.2f, 1f));
				ImGui.PushStyleColor((ImGuiCol)9, new Vector4(Theme.NeutralAccent.X, Theme.NeutralAccent.Y, Theme.NeutralAccent.Z, 0.25f));
				ImGui.PushStyleColor((ImGuiCol)5, new Vector4(Theme.NeutralAccent.X, Theme.NeutralAccent.Y, Theme.NeutralAccent.Z, 0.6f));
				ImGui.SetNextItemWidth(280f * Scale);
				ImGui.InputTextMultiline(ImU8String.op_Implicit("##reportBugDescription"), ref reportBugDescriptionBuffer, 1000, new Vector2(280f, 80f) * Scale, (ImGuiInputTextFlags)0, (ImGuiInputTextCallbackDelegate)null);
				ImGui.Spacing();
				ImGui.TextDisabled(ImU8String.op_Implicit("Your Discord name, if you'd like a reply (optional)"));
				ImGui.SetNextItemWidth(280f * Scale);
				ImGui.InputTextWithHint(ImU8String.op_Implicit("##reportBugDiscordName"), ImU8String.op_Implicit("e.g. username#0000"), ref reportBugDiscordNameBuffer, 64, (ImGuiInputTextFlags)0, (ImGuiInputTextCallbackDelegate)null);
				ImGui.PopStyleColor(4);
				ImGui.PopStyleVar();
				ImGui.Spacing();
				if (reportBugSending)
				{
					ImGui.TextDisabled(ImU8String.op_Implicit("Sending..."));
				}
				else if (PanelButton.Draw("##reportBugSend", null, null, "Send Report", new Vector2(160f, 28f) * Scale, Theme.OrangeAccent))
				{
					reportBugSending = true;
					reportBugSendResult = null;
					plugin.Configuration.LastReportBugDiscordName = reportBugDiscordNameBuffer.Trim();
					plugin.Configuration.Save();
					AudioHostClient audioHostClient2 = plugin.AudioHostClient;
					SubmitBugReportCommand obj = new SubmitBugReportCommand
					{
						Description = reportBugDescriptionBuffer,
						DiscordName = (string.IsNullOrWhiteSpace(reportBugDiscordNameBuffer) ? null : reportBugDiscordNameBuffer.Trim()),
						PluginVersion = ChangelogData.LatestVersion
					};
					IPlayerCharacter localPlayer4 = Plugin.ObjectTable.LocalPlayer;
					obj.CharacterName = ((localPlayer4 != null) ? ((IGameObject)localPlayer4).Name.TextValue : null) ?? string.Empty;
					obj.SystemInfo = SystemDiagnostics.Capture(plugin.Configuration.UiScale);
					audioHostClient2.Send("SubmitBugReport", obj);
				}
				if (reportBugSendResult != null)
				{
					ImGui.Spacing();
					if (reportBugSendResult.Success)
					{
						ImGui.TextColored(ref Theme.CyanAccent, ImU8String.op_Implicit("Sent - thank you!"));
					}
					else
					{
						ImU8String val = default(ImU8String);
						((ImU8String)(ref val))._002Ector(15, 1);
						((ImU8String)(ref val)).AppendLiteral("Couldn't send: ");
						((ImU8String)(ref val)).AppendFormatted<string>(reportBugSendResult.Error ?? "unknown error");
						ImGui.TextColored(ref Theme.OrangeAccent, val);
					}
				}
				ImGui.EndPopup();
			}
		}
		if (showSpotify)
		{
			NextButtonSlot();
			SpotifyModeStatusMessage spotifyMode = plugin.AudioHostClient.LatestStatus.SpotifyMode;
			string spotifyTooltip = (spotifyMode.IsActive ? "Spotify Mode - broadcasting only your Spotify audio (click to return to the decks)" : "Spotify Mode - broadcast only your Spotify audio instead of the decks");
			spotifyTooltip += "\nHearing it twice? See Settings > Spotify to switch Spotify's output (and back again when done).";
			if (!string.IsNullOrEmpty(spotifyMode.Error))
			{
				spotifyTooltip = spotifyTooltip + "\n" + spotifyMode.Error;
			}
			if (DrawIconOnlyButton("##spotifyMode", plugin.Fonts.Icon, (FontAwesomeIcon)61441, spotifyTooltip, buttonSize, SpotifyGreen, spotifyMode.IsActive))
			{
				plugin.AudioHostClient.Send(spotifyMode.IsActive ? "StopSpotifyMode" : "StartSpotifyMode", new object());
			}
		}
		if (showExternalInput)
		{
			NextButtonSlot();
			ExternalInputModeStatusMessage externalInputMode = plugin.AudioHostClient.LatestStatus.ExternalInputMode;
			bool usingProcessCapture = plugin.Configuration.ExternalInputUseProcessCapture;
			string pickedSourceLabel = (usingProcessCapture ? plugin.Configuration.ExternalInputProcessDisplayName : plugin.Configuration.ExternalInputDeviceName);
			string deviceLabel = externalInputMode.DeviceName ?? pickedSourceLabel;
			string externalInputTooltip = ((!externalInputMode.IsActive) ? ((deviceLabel != null) ? ("External Input Mode - broadcast \"" + deviceLabel + "\" instead of the decks") : "External Input Mode - pick a device or application in Settings > Line In first") : (externalInputMode.IsSecondActive ? $"External Input Mode - broadcasting \"{externalInputMode.DeviceName}\" and \"{externalInputMode.DeviceName2}\" instead of the decks (click to return to the decks)" : ("External Input Mode - broadcasting \"" + externalInputMode.DeviceName + "\" instead of the decks (click to return to the decks)")));
			externalInputTooltip += "\nYou won't hear it echoed back locally - monitor your mix through your own hardware.";
			if (!string.IsNullOrEmpty(externalInputMode.Error))
			{
				externalInputTooltip = externalInputTooltip + "\n" + externalInputMode.Error;
			}
			bool canStartExternalInput = (usingProcessCapture ? (!string.IsNullOrEmpty(plugin.Configuration.ExternalInputProcessName)) : (!string.IsNullOrEmpty(plugin.Configuration.ExternalInputDeviceId)));
			if (DrawIconOnlyButton("##externalInputMode", plugin.Fonts.Icon, (FontAwesomeIcon)61926, externalInputTooltip, buttonSize, Theme.NeutralAccent, externalInputMode.IsActive))
			{
				if (externalInputMode.IsActive)
				{
					plugin.AudioHostClient.Send("StopExternalInputMode", new object());
				}
				else if (canStartExternalInput)
				{
					plugin.AudioHostClient.Send("StartExternalInputMode", new StartExternalInputModeCommand
					{
						DeviceId = (usingProcessCapture ? string.Empty : (plugin.Configuration.ExternalInputDeviceId ?? string.Empty)),
						ProcessName = (usingProcessCapture ? plugin.Configuration.ExternalInputProcessName : null),
						DeviceId2 = (string.IsNullOrEmpty(plugin.Configuration.ExternalInputDeviceId2) ? null : plugin.Configuration.ExternalInputDeviceId2)
					});
				}
			}
		}
		if (showHostLobby)
		{
			NextButtonSlot();
			if (DrawIconOnlyButton("##hostLobby", plugin.Fonts.Icon, (FontAwesomeIcon)61632, "Host Lobby - see who's connected and hand off lead", buttonSize, Theme.NeutralAccent, plugin.HostLobbyWindow.IsExpanded))
			{
				plugin.HostLobbyWindow.IsExpanded = !plugin.HostLobbyWindow.IsExpanded;
			}
		}
		if (showBrowseShows)
		{
			NextButtonSlot();
			if (DrawIconOnlyButton("##browseShows", plugin.Fonts.Icon, (FontAwesomeIcon)61612, "Social", buttonSize, Theme.NeutralAccent, active: false))
			{
				viewBeforeBrowseShows = currentView;
				pendingView = ViewMode.BrowseShows;
				plugin.AudioHostClient.Send("RequestPublicShows", new object());
			}
		}
		NextButtonSlot();
		if (DrawIconOnlyButton("##settings", plugin.Fonts.Icon, (FontAwesomeIcon)61459, "Settings", buttonSize, Theme.NeutralAccent, currentView == ViewMode.Settings))
		{
			ToggleSettingsView();
		}
		if (HasUnseenChangelog)
		{
			DrawUnseenChangelogBadge();
		}
		if (showMinimize)
		{
			NextButtonSlot();
			if (DrawIconOnlyButton("##minimize", plugin.Fonts.Icon, (FontAwesomeIcon)61542, "Minimize to a small visualizer", buttonSize, Theme.NeutralAccent, active: false) && currentView != ViewMode.Settings)
			{
				isMinimized = true;
			}
		}
		if (showClose)
		{
			NextButtonSlot();
			if (DrawIconOnlyButton("##close", plugin.Fonts.Icon, (FontAwesomeIcon)61453, "Close", buttonSize, Theme.NeutralAccent, active: false))
			{
				((Window)this).IsOpen = false;
				plugin.HostLobbyWindow.IsExpanded = false;
			}
		}
		void NextButtonSlot()
		{
			if (isFirstButton)
			{
				ImGui.SameLine(fullWidth - totalWidth + ImGui.GetCursorPosX());
			}
			else
			{
				ImGui.SameLine(0f, gap);
			}
			isFirstButton = false;
		}
	}

	private void DrawOnboardingHeader()
	{
		float buttonSize = 32f * Scale;
		float gap = 10f * Scale;
		bool showBack = currentView == ViewMode.JoinShow || currentView == ViewMode.BrowseShows || currentView == ViewMode.DjList || currentView == ViewMode.DjProfile || currentView == ViewMode.DjProfileEdit;
		bool showClose = !plugin.AudioHostClient.LatestStatus.Broadcast.IsListening;
		int buttonCount = (showBack ? 1 : 0) + (showClose ? 1 : 0);
		float totalWidth = buttonSize * (float)buttonCount + gap * (float)(buttonCount - 1);
		float fullWidth = ImGui.GetContentRegionAvail().X;
		using (plugin.Fonts.Header.PushSafe())
		{
			DrawCenteredLogo(Scale, totalWidth + gap);
		}
		bool isFirstButton = true;
		if (showBack)
		{
			NextButtonSlot();
			bool isProfileEdit = currentView == ViewMode.DjProfileEdit;
			if (DrawIconOnlyButton("##welcomeBack", plugin.Fonts.Icon, (FontAwesomeIcon)61536, isProfileEdit ? "Save & Back" : "Back", buttonSize, Theme.NeutralAccent, active: false))
			{
				if (isProfileEdit)
				{
					TriggerDjProfileSaveThenNavigateTo(viewBeforeDjProfileEdit);
				}
				else
				{
					pendingView = currentView switch
					{
						ViewMode.BrowseShows => viewBeforeBrowseShows, 
						ViewMode.DjList => viewBeforeBrowseShows, 
						ViewMode.DjProfile => ViewMode.DjList, 
						_ => ViewMode.Welcome, 
					};
				}
			}
		}
		if (showClose)
		{
			NextButtonSlot();
			if (DrawIconOnlyButton("##welcomeClose", plugin.Fonts.Icon, (FontAwesomeIcon)61453, "Close", buttonSize, Theme.NeutralAccent, active: false))
			{
				((Window)this).IsOpen = false;
				plugin.HostLobbyWindow.IsExpanded = false;
			}
		}
		void NextButtonSlot()
		{
			if (isFirstButton)
			{
				ImGui.SameLine(fullWidth - totalWidth + ImGui.GetCursorPosX());
			}
			else
			{
				ImGui.SameLine(0f, gap);
			}
			isFirstButton = false;
		}
	}

	private void SendProximitySettings()
	{
		plugin.AudioHostClient.Send("SetProximityMode", new SetProximityModeCommand
		{
			IsProximityAudio = plugin.Configuration.IsProximityAudio,
			ProximityRange = plugin.Configuration.ProximityRange
		});
	}

	private void DrawLiveIndicator(Vector2 rowStart, float rowHeight, BroadcastStatusMessage broadcast)
	{
		//IL_0009: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0123: Unknown result type (might be due to invalid IL or missing references)
		if (broadcast.IsLive)
		{
			ImDrawListPtr drawList = ImGui.GetWindowDrawList();
			float dotRadius = 5f * Scale;
			float padding = 4f * Scale;
			Vector2 dotCenter = rowStart + new Vector2(padding + dotRadius, rowHeight / 2f);
			((ImDrawListPtr)(ref drawList)).AddCircleFilled(dotCenter, dotRadius, ImGui.GetColorU32(LiveGreen));
			int count = broadcast.ListenerCount;
			string text = $"LIVE  -  {count} listener{((count == 1) ? "" : "s")}";
			if (broadcast.LiveSinceUtc.HasValue)
			{
				text = text + "  -  " + FormatElapsed(DateTime.UtcNow - broadcast.LiveSinceUtc.Value);
			}
			Vector2 textPos = new Vector2(dotCenter.X + dotRadius + 6f * Scale, rowStart.Y + (rowHeight - ImGui.GetTextLineHeight()) / 2f);
			((ImDrawListPtr)(ref drawList)).AddText(textPos, ImGui.GetColorU32(Theme.Text), ImU8String.op_Implicit(text));
		}
	}

	private static bool DrawIconOnlyButton(string id, IFontHandle iconFont, FontAwesomeIcon icon, string tooltip, float size, Vector4 accent, bool active)
	{
		//IL_0022: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f3: Unknown result type (might be due to invalid IL or missing references)
		Vector2 cursorScreenPos = ImGui.GetCursorScreenPos();
		Vector2 sizeVec = new Vector2(size, size);
		Vector2 center = cursorScreenPos + sizeVec / 2f;
		bool clicked = ImGui.InvisibleButton(ImU8String.op_Implicit(id), sizeVec, (ImGuiButtonFlags)0);
		bool num = ImGui.IsItemActive();
		bool hovered = ImGui.IsItemHovered();
		float pressOffset = (num ? 1.5f : 0f);
		Vector4 restColor = new Vector4(Theme.Text.X, Theme.Text.Y, Theme.Text.Z, active ? 1f : 0.7f);
		Vector4 color = (num ? new Vector4(accent.X, accent.Y, accent.Z, 0.7f) : ((hovered || active) ? accent : restColor));
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		using (iconFont.PushSafe())
		{
			UiHelpers.DrawScaledIcon(drawList, icon, center + new Vector2(0f, pressOffset), ImGui.GetColorU32(color));
		}
		if (hovered)
		{
			ImGui.SetTooltip(ImU8String.op_Implicit(tooltip));
		}
		return clicked;
	}

	private static void DrawCenteredLogo(float scale, float reservedRightWidth)
	{
		//IL_0065: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_0163: Unknown result type (might be due to invalid IL or missing references)
		//IL_0185: Unknown result type (might be due to invalid IL or missing references)
		float letterSpacing = 8f * scale;
		float fontSize = ImGui.GetFontSize();
		Vector2 lineStart = ImGui.GetCursorScreenPos();
		float lineWidth = ImGui.GetContentRegionAvail().X;
		Span<float> widths = stackalloc float["ECHOMIX".Length];
		float totalWidth = 0f;
		for (int i = 0; i < "ECHOMIX".Length; i++)
		{
			widths[i] = ImGui.CalcTextSize(ImU8String.op_Implicit("ECHOMIX"[i].ToString()), false, -1f).X;
			totalWidth += widths[i];
		}
		totalWidth += letterSpacing * (float)("ECHOMIX".Length - 1);
		float idealStartX = MathF.Max(0f, (lineWidth - totalWidth) / 2f);
		float maxStartX = MathF.Max(0f, lineWidth - reservedRightWidth - totalWidth);
		float startX = lineStart.X + MathF.Min(idealStartX, maxStartX);
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		float x = startX;
		for (int j = 0; j < "ECHOMIX".Length; j++)
		{
			Vector4 color = DeckGradientColor((float)j / (float)("ECHOMIX".Length - 1));
			string ch = "ECHOMIX"[j].ToString();
			((ImDrawListPtr)(ref drawList)).AddText(new Vector2(x, lineStart.Y + 2f), ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.45f)), ImU8String.op_Implicit(ch));
			((ImDrawListPtr)(ref drawList)).AddText(new Vector2(x, lineStart.Y), ImGui.GetColorU32(color), ImU8String.op_Implicit(ch));
			x += widths[j] + letterSpacing;
		}
		float underlineY = lineStart.Y + fontSize + 3f;
		for (int k = 0; k < 24; k++)
		{
			float t0 = (float)k / 24f;
			float t1 = (float)(k + 1) / 24f;
			Vector4 segColor = DeckGradientColor((t0 + t1) / 2f);
			float xa = startX + t0 * totalWidth;
			float xb = startX + t1 * totalWidth;
			((ImDrawListPtr)(ref drawList)).AddLine(new Vector2(xa, underlineY), new Vector2(xb, underlineY), ImGui.GetColorU32(new Vector4(segColor.X, segColor.Y, segColor.Z, 0.7f)), 2f);
		}
		ImGui.Dummy(new Vector2(lineWidth, fontSize + 6f));
	}

	private void DrawDecksRow(MixerStatusMessage status)
	{
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0175: Unknown result type (might be due to invalid IL or missing references)
		Vector2 decksRowTop = ImGui.GetCursorScreenPos();
		float totalWidth = ImGui.GetContentRegionAvail().X;
		float widthA = MathF.Max(0f, (totalWidth - MasterColumnWidth - DeckGap * 2f) / 2f);
		ImGui.PushStyleVar((ImGuiStyleVar)1, new Vector2(12f, 8f) * Scale);
		ImGui.BeginChild(ImU8String.op_Implicit("##deckA"), new Vector2(widthA, deckColumnHeightCache), false, (ImGuiWindowFlags)136);
		ImGui.SetWindowFontScale(Scale);
		DrawDeck(DeckId.A, "A", status.DeckA, glowA, Theme.CyanAccent);
		ImGui.EndChild();
		ImGui.PopStyleVar();
		ImGui.SameLine(0f, DeckGap);
		ImGui.PushStyleVar((ImGuiStyleVar)1, new Vector2(2f, 8f) * Scale);
		ImGui.BeginChild(ImU8String.op_Implicit("##masterColumn"), new Vector2(MasterColumnWidth, PeakColumnHeight), false, (ImGuiWindowFlags)136);
		ImGui.SetWindowFontScale(Scale);
		DrawMasterControls(status);
		ImGui.EndChild();
		ImGui.PopStyleVar();
		ImGui.SameLine(0f, DeckGap);
		float widthB = MathF.Max(0f, totalWidth - widthA - MasterColumnWidth - DeckGap * 2f);
		ImGui.PushStyleVar((ImGuiStyleVar)1, new Vector2(12f, 8f) * Scale);
		ImGui.BeginChild(ImU8String.op_Implicit("##deckB"), new Vector2(widthB, deckColumnHeightCache), false, (ImGuiWindowFlags)136);
		ImGui.SetWindowFontScale(Scale);
		DrawDeck(DeckId.B, "B", status.DeckB, glowB, Theme.OrangeAccent);
		ImGui.EndChild();
		ImGui.PopStyleVar();
		DrawWideCrossfader(status, decksRowTop, widthA);
	}

	private void DrawWideCrossfader(MixerStatusMessage status, Vector2 decksRowTop, float widthA)
	{
		AudioHostClient client = plugin.AudioHostClient;
		float left = decksRowTop.X + widthA;
		float width = DeckGap * 2f + MasterColumnWidth;
		float y = tempoBarScreenY;
		ImGui.SetCursorScreenPos(new Vector2(left, y));
		float crossfade = status.CrossfaderPosition;
		if (HorizontalFader.Draw("##crossfader", ref crossfade, 0f, 1f, 0.5f, new Vector2(width, CrossfaderHeight), Theme.CyanAccent, Theme.OrangeAccent, out var _))
		{
			client.Send("SetCrossfader", new SetCrossfaderCommand
			{
				Position = crossfade
			});
		}
		float toggleY = y + CrossfaderHeight + CrossfaderCurveToggleGap;
		DrawCrossfaderCurveToggles(status, left, width, toggleY);
		float autoDjY = toggleY + CrossfaderCurveToggleDiameter + CrossfaderCurveToggleGap;
		DrawAutoDjToggle(status, left, width, autoDjY);
		ImGui.SetCursorScreenPos(new Vector2(decksRowTop.X, decksRowTop.Y + deckColumnHeightCache));
	}

	private void DrawAutoDjToggle(MixerStatusMessage status, float left, float width, float y)
	{
		//IL_0139: Unknown result type (might be due to invalid IL or missing references)
		//IL_0129: Unknown result type (might be due to invalid IL or missing references)
		//IL_0159: Unknown result type (might be due to invalid IL or missing references)
		//IL_0181: Unknown result type (might be due to invalid IL or missing references)
		//IL_0197: Unknown result type (might be due to invalid IL or missing references)
		//IL_0112: Unknown result type (might be due to invalid IL or missing references)
		Vector2 buttonSize = new Vector2(60f, 20f) * Scale;
		ImGui.SetCursorScreenPos(new Vector2(left + (width - buttonSize.X) / 2f, y));
		Vector4 accent = (status.AutoDjEnabled ? Theme.CyanAccent : Theme.NeutralAccent);
		if (PanelButton.Draw("##autoDjToggle", null, null, "AUTO", buttonSize, accent))
		{
			bool newEnabled = !status.AutoDjEnabled;
			plugin.AudioHostClient.Send("SetAutoDj", new SetAutoDjCommand
			{
				Enabled = newEnabled,
				FadeSeconds = status.AutoDjFadeSeconds
			});
			plugin.Configuration.AutoDjEnabled = newEnabled;
			plugin.Configuration.Save();
		}
		if (ImGui.IsItemHovered())
		{
			ImGui.SetTooltip(ImU8String.op_Implicit(status.AutoDjEnabled ? $"Auto-DJ is on - crossfades automatically about {status.AutoDjFadeSeconds:0}s before each track ends. Right-click to adjust." : "Auto-DJ is off - click to enable, right-click to configure the fade first."));
		}
		if (ImGui.IsItemClicked((ImGuiMouseButton)1))
		{
			ImGui.OpenPopup(ImU8String.op_Implicit("##autoDjPopup"), (ImGuiPopupFlags)0);
		}
		if (ImGui.BeginPopup(ImU8String.op_Implicit("##autoDjPopup"), (ImGuiWindowFlags)0))
		{
			ImGui.SetWindowFontScale(Scale);
			ImGui.TextDisabled(ImU8String.op_Implicit("Auto-DJ fade duration"));
			float fadeSeconds = status.AutoDjFadeSeconds;
			ImGui.SetNextItemWidth(160f * Scale);
			if (ImGui.SliderFloat(ImU8String.op_Implicit("##autoDjFadeSeconds"), ref fadeSeconds, 2f, 15f, ImU8String.op_Implicit("%.0fs"), (ImGuiSliderFlags)0))
			{
				plugin.AudioHostClient.Send("SetAutoDj", new SetAutoDjCommand
				{
					Enabled = status.AutoDjEnabled,
					FadeSeconds = fadeSeconds
				});
				plugin.Configuration.AutoDjFadeSeconds = fadeSeconds;
				plugin.Configuration.Save();
			}
			ImGui.EndPopup();
		}
	}

	private void DrawCrossfaderCurveToggles(MixerStatusMessage status, float left, float width, float y)
	{
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		float diameter = CrossfaderCurveToggleDiameter;
		float gap = CrossfaderCurveToggleGap;
		float totalWidth = diameter * 3f + gap * 2f;
		float startX = left + (width - totalWidth) / 2f;
		CrossfaderCurve? active = status.CrossfaderCurve;
		ImGuiIOPtr iO = ImGui.GetIO();
		float dt = ((ImGuiIOPtr)(ref iO)).DeltaTime;
		bool cutOn = active == CrossfaderCurve.Cut;
		bool powerOn = active == CrossfaderCurve.Power || !active.HasValue;
		bool linearOn = active == CrossfaderCurve.Linear;
		crossfaderCurveGlowC = UiHelpers.Lerp(crossfaderCurveGlowC, cutOn ? 1f : 0f, 12f, dt);
		crossfaderCurveGlowP = UiHelpers.Lerp(crossfaderCurveGlowP, powerOn ? 1f : 0f, 12f, dt);
		crossfaderCurveGlowL = UiHelpers.Lerp(crossfaderCurveGlowL, linearOn ? 1f : 0f, 12f, dt);
		if (DrawCrossfaderCurveToggle(new Vector2(startX, y), diameter, "C", "Cut - each deck drops out fast on its way past center, minimal overlap", crossfaderCurveGlowC))
		{
			SendCrossfaderCurve(cutOn ? ((CrossfaderCurve?)null) : new CrossfaderCurve?(CrossfaderCurve.Cut));
		}
		if (DrawCrossfaderCurveToggle(new Vector2(startX + diameter + gap, y), diameter, "P", "Equal Power - constant loudness through the sweep (the crossfader's original feel)", crossfaderCurveGlowP))
		{
			SendCrossfaderCurve(null);
		}
		if (DrawCrossfaderCurveToggle(new Vector2(startX + (diameter + gap) * 2f, y), diameter, "L", "Linear - a plain, even ramp between decks", crossfaderCurveGlowL))
		{
			SendCrossfaderCurve(linearOn ? ((CrossfaderCurve?)null) : new CrossfaderCurve?(CrossfaderCurve.Linear));
		}
	}

	private void SendCrossfaderCurve(CrossfaderCurve? curve)
	{
		plugin.AudioHostClient.Send("SetCrossfaderCurve", new SetCrossfaderCurveCommand
		{
			Curve = curve
		});
		plugin.Configuration.CrossfaderCurve = curve;
		plugin.Configuration.Save();
	}

	private bool DrawCrossfaderCurveToggle(Vector2 pos, float diameter, string label, string tooltip, float glow)
	{
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_0053: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_01c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_024b: Unknown result type (might be due to invalid IL or missing references)
		//IL_025a: Unknown result type (might be due to invalid IL or missing references)
		Vector4 accent = Theme.NeutralAccent;
		ImGui.SetCursorScreenPos(pos);
		bool clicked = ImGui.InvisibleButton(ImU8String.op_Implicit("##crossfaderCurve" + label), new Vector2(diameter, diameter), (ImGuiButtonFlags)0);
		bool hovered = ImGui.IsItemHovered();
		Vector2 center = pos + new Vector2(diameter / 2f, diameter / 2f);
		float radius = diameter / 2f;
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		if (glow > 0.02f)
		{
			for (int i = 3; i >= 1; i--)
			{
				float haloRadius = radius + (float)i * 2.2f * Scale;
				float haloAlpha = glow * 0.1f * (float)(4 - i);
				((ImDrawListPtr)(ref drawList)).AddCircleFilled(center, haloRadius, ImGui.GetColorU32(new Vector4(accent.X, accent.Y, accent.Z, haloAlpha)));
			}
		}
		((ImDrawListPtr)(ref drawList)).AddCircleFilled(center + new Vector2(0f, 1.5f * Scale), radius, ImGui.GetColorU32(new Vector4(0f, 0f, 0f, 0.35f)));
		Vector4 bodyColor = Vector4.Lerp(Theme.Panel, accent, glow * 0.6f);
		((ImDrawListPtr)(ref drawList)).AddCircleFilled(center, radius, ImGui.GetColorU32(bodyColor));
		float ringAlpha = MathF.Min(1f, 0.35f + glow * 0.65f + (hovered ? 0.2f : 0f));
		float ringThickness = 1.3f + glow * 0.9f;
		((ImDrawListPtr)(ref drawList)).AddCircle(center, radius, ImGui.GetColorU32(new Vector4(accent.X, accent.Y, accent.Z, ringAlpha)), 0, ringThickness);
		Vector4 textColor = Vector4.Lerp(new Vector4(Theme.Text.X, Theme.Text.Y, Theme.Text.Z, 0.75f), Theme.Background, glow);
		Vector2 textSize = ImGui.CalcTextSize(ImU8String.op_Implicit(label), false, -1f);
		float centeringNudgeX = ((label == "C") ? ((0f - textSize.X) * 0.18f) : 0f);
		Vector2 textPos = center - textSize / 2f + new Vector2(centeringNudgeX, 0f);
		textPos = new Vector2(MathF.Round(textPos.X), MathF.Round(textPos.Y));
		((ImDrawListPtr)(ref drawList)).AddText(textPos, ImGui.GetColorU32(textColor), ImU8String.op_Implicit(label));
		if (hovered)
		{
			ImGui.SetTooltip(ImU8String.op_Implicit(tooltip));
		}
		return clicked;
	}

	private void DrawMasterControls(MixerStatusMessage status)
	{
		float columnWidth = ImGui.GetContentRegionAvail().X;
		Vector2 columnTop = ImGui.GetCursorScreenPos();
		ImGui.SetCursorScreenPos(new Vector2(columnTop.X, columnTop.Y + displayTopYOffsetCache));
		DrawPeakMeterCard(columnWidth, DisplayHeight, status);
	}

	private void DrawPeakMeterCard(float width, float height, MixerStatusMessage status)
	{
		float glow = MathF.Max(glowA, glowB);
		Vector2 outerOrigin = ImGui.GetCursorScreenPos();
		Vector2 cardSize = new Vector2(MathF.Min(PeakCardWidth, width), MathF.Max(20f * Scale, height));
		Vector2 cursorScreenPos = new Vector2(outerOrigin.X + MathF.Max(0f, (width - cardSize.X) / 2f), outerOrigin.Y);
		ImGui.SetCursorScreenPos(cursorScreenPos);
		Theme.BeginCard("##peakCard", cardSize, glow, Theme.NeutralAccent, Scale);
		float contentTopY = ImGui.GetCursorScreenPos().Y;
		float barWidth = 16f * Scale;
		float barGap = 14f * Scale;
		float barsTotalWidth = barWidth * 2f + barGap;
		float num = cursorScreenPos.X + MathF.Max(0f, (cardSize.X - barsTotalWidth) / 2f);
		Vector2 barSize = new Vector2(barWidth, MathF.Max(10f * Scale, cardSize.Y - 24f * Scale));
		ImGui.SetCursorScreenPos(new Vector2(num, contentTopY));
		PeakMeter.Draw("##peakA", barSize, status.DeckA.PeakLevel);
		ImGui.SetCursorScreenPos(new Vector2(num + barWidth + barGap, contentTopY));
		PeakMeter.Draw("##peakB", barSize, status.DeckB.PeakLevel);
		Theme.EndCard();
		ImGui.SetCursorScreenPos(new Vector2(outerOrigin.X, outerOrigin.Y + cardSize.Y));
	}

	private void DrawDeck(DeckId id, string label, DeckStatus deck, float glow, Vector4 accent)
	{
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		bool isDeckA = id == DeckId.A;
		Vector2 deckTop = ImGui.GetCursorScreenPos();
		float knobColumnWidth = MathF.Max(44f * Scale, ImGui.CalcTextSize(ImU8String.op_Implicit("FILTER"), false, -1f).X);
		float displayWidth = MathF.Max(1f, ImGui.GetContentRegionAvail().X - knobColumnWidth - FaderWidth - ElementGap * 2f);
		float displayStartX = (isDeckA ? (FaderWidth + ElementGap) : (knobColumnWidth + ElementGap));
		DrawTransportButtons(id, deck, accent, isDeckA);
		ImGui.Spacing();
		float beforeDisplayY = ImGui.GetCursorScreenPos().Y;
		displayTopYOffsetCache = beforeDisplayY - deckTop.Y;
		DrawDisplayAndKnobs(id, label, deck, glow, accent, isDeckA, displayWidth, knobColumnWidth);
		ImGui.Dummy(new Vector2(0f, 8f * Scale));
		DrawTempoSlider(id, deck, accent, displayStartX, displayWidth);
		ImGui.Dummy(new Vector2(0f, 10f * Scale));
		int deckPadBase = ((!isDeckA) ? 4 : 0);
		DrawSoundPadRow(deckPadBase, accent, displayStartX, displayWidth);
		deckColumnHeightCache = ImGui.GetCursorScreenPos().Y - deckTop.Y + 16f * Scale;
	}

	private void DrawTempoSlider(DeckId id, DeckStatus deck, Vector4 accent, float startX, float displayWidth)
	{
		//IL_017e: Unknown result type (might be due to invalid IL or missing references)
		AudioHostClient client = plugin.AudioHostClient;
		bool isDeckA = id == DeckId.A;
		SpotifyModeStatusMessage spotifyMode = client.LatestStatus.SpotifyMode;
		ExternalInputModeStatusMessage externalInputMode = client.LatestStatus.ExternalInputMode;
		bool showSpotify = isDeckA && spotifyMode.IsActive && !string.IsNullOrEmpty(spotifyMode.NowPlayingTitle);
		bool showExternalInput = (isDeckA ? externalInputMode.IsActive : externalInputMode.IsSecondActive);
		Vector2 rowPos = ImGui.GetCursorScreenPos();
		float minRatio = 0.84000003f;
		float maxRatio = 1.16f;
		float ratio = deck.TempoRatio;
		string percentText = $"{ratio * 100f - 100f:+0.0;-0.0}%";
		float? bpm = deck.Bpm;
		string label = ((bpm.HasValue && bpm.GetValueOrDefault() > 0f) ? $"{deck.Bpm * ratio:0.#} BPM  ({percentText})" : ("Tempo  " + percentText));
		ImGui.BeginDisabled(!deck.HasTrack || showSpotify || showExternalInput);
		ImGui.SetCursorScreenPos(new Vector2(rowPos.X + startX, rowPos.Y));
		ImGui.TextColored(ref accent, ImU8String.op_Implicit(label));
		ImGui.SetCursorScreenPos(new Vector2(rowPos.X + startX, ImGui.GetCursorScreenPos().Y));
		tempoBarScreenY = ImGui.GetCursorScreenPos().Y;
		if (HorizontalFader.Draw(size: new Vector2(displayWidth, TempoSliderHeight), id: "##tempo" + id, value: ref ratio, min: minRatio, max: maxRatio, defaultValue: 1f, leftAccent: accent, rightAccent: accent, activated: out var _, midValue: 1f))
		{
			client.Send("SetDeckTempo", new SetDeckTempoCommand
			{
				Deck = id,
				Ratio = ratio
			});
		}
		ImGui.EndDisabled();
	}

	private void DrawSoundPadRow(int baseIndex, Vector4 accent, float startX, float displayWidth)
	{
		IReadOnlyList<SoundPadDto> pads = plugin.AudioHostClient.LatestSoundPads;
		float padWidth = MathF.Max(1f, (displayWidth - PadGap * 3f) / 4f);
		Vector2 padSize = new Vector2(padWidth, PadHeight);
		Vector2 rowPos = ImGui.GetCursorScreenPos();
		ImGui.SetCursorScreenPos(new Vector2(rowPos.X + startX, rowPos.Y));
		for (int i = 0; i < 4; i++)
		{
			int index = baseIndex + i;
			SoundPadDto pad = ((index < pads.Count) ? pads[index] : new SoundPadDto
			{
				Label = $"PAD {index + 1}"
			});
			if (i > 0)
			{
				ImGui.SameLine(0f, PadGap);
			}
			DrawSoundPad(index, pad, padSize, accent);
		}
	}

	private void DrawSoundPad(int index, SoundPadDto pad, Vector2 size, Vector4 accent)
	{
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ed: Unknown result type (might be due to invalid IL or missing references)
		//IL_015b: Unknown result type (might be due to invalid IL or missing references)
		//IL_010a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0224: Unknown result type (might be due to invalid IL or missing references)
		//IL_0244: Unknown result type (might be due to invalid IL or missing references)
		//IL_02fa: Unknown result type (might be due to invalid IL or missing references)
		//IL_031a: Unknown result type (might be due to invalid IL or missing references)
		AudioHostClient client = plugin.AudioHostClient;
		bool hasSound = !string.IsNullOrEmpty(pad.FilePath);
		string obj = $"##pad{index}";
		if (SoundPadButton.Draw(obj, pad.Label, hasSound, pad.Looping, size, accent, out var middleClicked))
		{
			if (hasSound)
			{
				client.Send("PlaySoundPad", new SoundPadIndexCommand
				{
					PadIndex = index
				});
			}
			else
			{
				OpenSoundPadUploadDialog(index);
			}
		}
		if (middleClicked && hasSound)
		{
			client.Send("SetSoundPadLoop", new SetSoundPadLoopCommand
			{
				PadIndex = index,
				Looping = !pad.Looping
			});
		}
		if (ImGui.BeginPopupContextItem(ImU8String.op_Implicit(obj), (ImGuiPopupFlags)1))
		{
			if (ImGui.IsWindowAppearing())
			{
				padLabelEditBuffers[index] = pad.Label;
				padLoopIntervalBuffers[index] = pad.LoopIntervalSeconds;
				padVolumeBuffers[index] = pad.Volume;
			}
			if (ImGui.MenuItem(ImU8String.op_Implicit("Upload Sound Effect"), false, true))
			{
				OpenSoundPadUploadDialog(index);
			}
			if (hasSound && ImGui.MenuItem(ImU8String.op_Implicit("Remove Sound Effect"), false, true))
			{
				client.Send("RemoveSoundPad", new SoundPadIndexCommand
				{
					PadIndex = index
				});
				ImGui.CloseCurrentPopup();
			}
			ImGui.Separator();
			ImGui.SetNextItemWidth(160f * Scale);
			ImGui.InputText(ImU8String.op_Implicit("##padLabel" + index), ref padLabelEditBuffers[index], 32, (ImGuiInputTextFlags)0, (ImGuiInputTextCallbackDelegate)null);
			ImGui.SameLine();
			if (PanelButton.Draw("##setPadLabel" + index, null, null, "Set", new Vector2(40f, 24f) * Scale, accent) && !string.IsNullOrWhiteSpace(padLabelEditBuffers[index]))
			{
				client.Send("SetSoundPadLabel", new SetSoundPadLabelCommand
				{
					PadIndex = index,
					Label = padLabelEditBuffers[index].Trim()
				});
				ImGui.CloseCurrentPopup();
			}
			ImGui.Separator();
			ImGui.SetNextItemWidth(100f * Scale);
			ImGui.InputFloat(ImU8String.op_Implicit("Interval (sec)##" + index), ref padLoopIntervalBuffers[index], 0f, 0f, ImU8String.op_Implicit("%.1f"), (ImGuiInputTextFlags)0);
			padLoopIntervalBuffers[index] = MathF.Max(0.1f, padLoopIntervalBuffers[index]);
			ImGui.SameLine();
			if (PanelButton.Draw("##setPadInterval" + index, null, null, "Set", new Vector2(40f, 24f) * Scale, accent))
			{
				client.Send("SetSoundPadLoopInterval", new SetSoundPadLoopIntervalCommand
				{
					PadIndex = index,
					IntervalSeconds = padLoopIntervalBuffers[index]
				});
			}
			ImGui.SetNextItemWidth(100f * Scale);
			ImGui.InputFloat(ImU8String.op_Implicit("Volume##" + index), ref padVolumeBuffers[index], 0f, 0f, ImU8String.op_Implicit("%.2f"), (ImGuiInputTextFlags)0);
			padVolumeBuffers[index] = Math.Clamp(padVolumeBuffers[index], 0f, 2f);
			ImGui.SameLine();
			if (PanelButton.Draw("##setPadVolume" + index, null, null, "Set", new Vector2(40f, 24f) * Scale, accent))
			{
				client.Send("SetSoundPadVolume", new SetSoundPadVolumeCommand
				{
					PadIndex = index,
					Volume = padVolumeBuffers[index]
				});
			}
			ImGui.EndPopup();
		}
	}

	private void OpenSoundPadUploadDialog(int index)
	{
		soundPadFileDialogManager.OpenFileDialog("Select a sound effect", "Audio files{.mp3,.wav,.wma,.aac,.m4a,.flac,.ogg}", (Action<bool, List<string>>)delegate(bool success, List<string> paths)
		{
			if (success && paths.Count > 0)
			{
				plugin.AudioHostClient.Send("UploadSoundPad", new UploadSoundPadCommand
				{
					PadIndex = index,
					SourceFilePath = paths[0]
				});
			}
		}, 1, (string)null, false);
	}

	private void OpenShowImageDialog()
	{
		showImageFileDialogManager.OpenFileDialog("Select a show/venue image", "Image files{.png,.jpg,.jpeg}", (Action<bool, List<string>>)delegate(bool success, List<string> paths)
		{
			if (success && paths.Count > 0)
			{
				imageCropDialog.OpenAsync(paths[0], 480, 270, FinishShowImageUpload);
			}
		}, 1, (string)null, false);
	}

	private async void FinishShowImageUpload(byte[] processed)
	{
		try
		{
			IDalamudTextureWrap wrap = await Plugin.TextureProvider.CreateFromImageAsync((ReadOnlyMemory<byte>)processed, (string)null, default(CancellationToken));
			((IDisposable)showImagePreview)?.Dispose();
			showImagePreview = wrap;
			showImageError = null;
		}
		catch (Exception ex)
		{
			showImageError = "Couldn't preview that image: " + ex.Message;
		}
		try
		{
			await File.WriteAllBytesAsync(LastShowImagePath, processed);
			if (plugin.AudioHostClient.LatestStatus.Broadcast.IsLive)
			{
				plugin.AudioHostClient.Send("SetShowImage", new SetShowImageCommand
				{
					SourceFilePath = LastShowImagePath
				});
			}
			else
			{
				stagedShowImagePath = LastShowImagePath;
			}
		}
		catch (Exception ex2)
		{
			showImageError = "Couldn't upload that image: " + ex2.Message;
		}
	}

	private async void LoadLastShowImagePreview()
	{
		_ = 1;
		try
		{
			if (File.Exists(LastShowImagePath))
			{
				byte[] bytes = await File.ReadAllBytesAsync(LastShowImagePath);
				IDalamudTextureWrap wrap = await Plugin.TextureProvider.CreateFromImageAsync((ReadOnlyMemory<byte>)bytes, (string)null, default(CancellationToken));
				((IDisposable)showImagePreview)?.Dispose();
				showImagePreview = wrap;
			}
		}
		catch
		{
		}
	}

	private void DrawDisplayAndKnobs(DeckId id, string label, DeckStatus deck, float glow, Vector4 accent, bool isDeckA, float displayWidth, float knobColumnWidth)
	{
		AudioHostClient client = plugin.AudioHostClient;
		Vector2 faderSize = new Vector2(FaderWidth, DisplayHeight);
		float gain = deck.Gain;
		Vector2 rowTop = ImGui.GetCursorScreenPos();
		if (isDeckA)
		{
			DrawFader();
			ImGui.SameLine(0f, ElementGap);
			DrawDisplay();
		}
		else
		{
			ImGui.SetCursorScreenPos(new Vector2(rowTop.X + knobColumnWidth + ElementGap, rowTop.Y));
			DrawDisplay();
			ImGui.SameLine(0f, ElementGap);
			DrawFader();
		}
		ImGui.SetCursorScreenPos(new Vector2(isDeckA ? (rowTop.X + FaderWidth + ElementGap + displayWidth + ElementGap) : rowTop.X, rowTop.Y));
		DrawKnobs();
		ImGui.SetCursorScreenPos(new Vector2(rowTop.X, rowTop.Y + DisplayHeight));
		void DrawDisplay()
		{
			//IL_02f4: Unknown result type (might be due to invalid IL or missing references)
			//IL_03da: Unknown result type (might be due to invalid IL or missing references)
			//IL_03e8: Unknown result type (might be due to invalid IL or missing references)
			//IL_0405: Unknown result type (might be due to invalid IL or missing references)
			//IL_0532: Unknown result type (might be due to invalid IL or missing references)
			Theme.BeginCard("##display" + label, new Vector2(displayWidth, DisplayHeight), glow, accent, Scale);
			SpotifyModeStatusMessage spotifyMode = client.LatestStatus.SpotifyMode;
			ExternalInputModeStatusMessage externalInputMode = client.LatestStatus.ExternalInputMode;
			BroadcastStatusMessage broadcastStatus = client.LatestStatus.Broadcast;
			bool showLeadDeck = broadcastStatus.IsLive && !broadcastStatus.IsLead;
			bool showSpotify = !showLeadDeck && isDeckA && spotifyMode.IsActive && !string.IsNullOrEmpty(spotifyMode.NowPlayingTitle);
			bool showExternalInput = !showLeadDeck && (isDeckA ? externalInputMode.IsActive : externalInputMode.IsSecondActive);
			float actualPosition = (showLeadDeck ? ((float)(isDeckA ? broadcastStatus.NowPlayingPositionSecondsA : broadcastStatus.NowPlayingPositionSecondsB)) : (showSpotify ? ((float)spotifyMode.NowPlayingPositionSeconds) : (showExternalInput ? 1f : ((float)deck.PositionSeconds))));
			ref float? pendingSeek = ref id == DeckId.A ? ref pendingSeekA : ref pendingSeekB;
			if (pendingSeek.HasValue && (double)Math.Abs(actualPosition - pendingSeek.Value) < 0.5)
			{
				pendingSeek = null;
			}
			string title;
			float duration;
			float cuePoint;
			if (showLeadDeck)
			{
				if (!isDeckA && broadcastStatus.IsHostSpotifyModeActive)
				{
					title = "Deck B (unused - Spotify Mode)";
					duration = 0.01f;
				}
				else
				{
					string leadTitle = (isDeckA ? broadcastStatus.NowPlayingTitleA : broadcastStatus.NowPlayingTitleB);
					title = (string.IsNullOrEmpty(leadTitle) ? "No track loaded" : leadTitle);
					duration = (float)Math.Max(isDeckA ? broadcastStatus.NowPlayingDurationSecondsA : broadcastStatus.NowPlayingDurationSecondsB, 0.01);
				}
				cuePoint = 0f;
			}
			else if (showSpotify)
			{
				string artistPart = (string.IsNullOrEmpty(spotifyMode.NowPlayingArtist) ? string.Empty : (" - " + spotifyMode.NowPlayingArtist));
				title = spotifyMode.NowPlayingTitle + artistPart;
				duration = (float)Math.Max(spotifyMode.NowPlayingDurationSeconds, 0.01);
				cuePoint = 0f;
			}
			else if (showExternalInput)
			{
				string deviceName = (isDeckA ? externalInputMode.DeviceName : externalInputMode.DeviceName2);
				title = ((deviceName != null) ? ("External Input: " + deviceName) : "External Input");
				duration = 1f;
				cuePoint = 0f;
			}
			else
			{
				title = (deck.HasTrack ? deck.TrackTitle : "No track loaded");
				duration = (float)Math.Max(deck.DurationSeconds, 0.01);
				cuePoint = (float)deck.CuePointSeconds;
			}
			float position = pendingSeek ?? actualPosition;
			ImGui.TextColored(ref accent, ImU8String.op_Implicit(TruncateToWidth(title, displayWidth - 12f * Scale)));
			ImGui.Spacing();
			float barWidth = MathF.Max(1f, ImGui.GetContentRegionAvail().X - 12f * Scale);
			if (SeekBar.Draw("##seek" + label, ref position, 0f, duration, new Vector2(barWidth, 8f * Scale), accent, cuePoint, !showLeadDeck && !showSpotify && !showExternalInput))
			{
				pendingSeek = position;
				client.Send("SetPosition", new SetPositionCommand
				{
					Deck = id,
					PositionSeconds = position
				});
			}
			string obj = (showExternalInput ? "● LIVE" : FormatTime(position));
			string total = (showExternalInput ? string.Empty : FormatTime(duration));
			ImGui.TextDisabled(ImU8String.op_Implicit(obj));
			ImGui.SameLine(barWidth - ImGui.CalcTextSize(ImU8String.op_Implicit(total), false, -1f).X);
			ImGui.TextDisabled(ImU8String.op_Implicit(total));
			if (!showLeadDeck && !showSpotify && !showExternalInput)
			{
				float? bpm = deck.Bpm;
				ImGui.TextDisabled(ImU8String.op_Implicit((bpm.HasValue && bpm.GetValueOrDefault() > 0f) ? ((deck.SyncEnabled && deck.TempoRatio != 1f) ? $"{deck.Bpm:0.#} BPM → {deck.Bpm * deck.TempoRatio:0.#} BPM" : $"{deck.Bpm:0.#} BPM") : "BPM: --"));
			}
			ImGui.Spacing();
			Vector2 avail = ImGui.GetContentRegionAvail();
			Vector2 visualizerSize = new Vector2(MathF.Max(1f, avail.X - 12f * Scale), MathF.Max(1f, avail.Y - 12f * Scale));
			float[] spectrum = ((!showLeadDeck) ? (isDeckA ? client.LatestSpectrumA : client.LatestSpectrumB) : ((isDeckA ? broadcastStatus.LeadSpectrumBandsA : broadcastStatus.LeadSpectrumBandsB) ?? Array.Empty<float>()));
			VisualizerWidget.Style deckStyle = (VisualizerWidget.Style)plugin.Configuration.DeckVisualizerStyle;
			VisualizerWidget.Draw(label, spectrum, visualizerSize, accent, deckStyle, plugin.Configuration.DeckVisualizerSensitivity);
			Theme.EndCard();
		}
		void DrawFader()
		{
			//IL_004a: Unknown result type (might be due to invalid IL or missing references)
			//IL_004f: Unknown result type (might be due to invalid IL or missing references)
			bool activated;
			bool num = Fader.Draw("##gain" + label, ref gain, 0f, 1.5f, 1f, faderSize, out activated, accent, 1f);
			if (activated)
			{
				ImGuiIOPtr iO = ImGui.GetIO();
				if (((ImGuiIOPtr)(ref iO)).KeyShift)
				{
					mirrorGainDragDeck = id;
					mirrorGainDragSelfBaseline = gain;
					DeckStatus otherStatus = (isDeckA ? client.LatestStatus.DeckB : client.LatestStatus.DeckA);
					mirrorGainDragOtherBaseline = otherStatus.Gain;
				}
			}
			if (num)
			{
				client.Send("SetGain", new SetGainCommand
				{
					Deck = id,
					Gain = gain
				});
				if (mirrorGainDragDeck == id)
				{
					DeckId otherId = (isDeckA ? DeckId.B : DeckId.A);
					float mirroredGain = Math.Clamp(mirrorGainDragOtherBaseline - (gain - mirrorGainDragSelfBaseline), 0f, 1.5f);
					client.Send("SetGain", new SetGainCommand
					{
						Deck = otherId,
						Gain = mirroredGain
					});
				}
			}
			if (mirrorGainDragDeck == id && !ImGui.IsMouseDown((ImGuiMouseButton)0))
			{
				mirrorGainDragDeck = null;
			}
		}
		void DrawKnobs()
		{
			float knobRadius = 22f * Scale;
			Vector2 groupTop = ImGui.GetCursorScreenPos();
			float totalUnits = 5f * knobUnitHeightCache;
			float gapSize = MathF.Max(0f, (DisplayHeight - totalUnits) / 4f);
			float step = knobUnitHeightCache + gapSize;
			PositionKnob(0);
			float high = deck.HighGainDb;
			if (DrawLabeledKnob("HIGH##" + label, ref high, -15f, 15f, 0f, accent, knobRadius))
			{
				client.Send("SetEq", new SetEqCommand
				{
					Deck = id,
					Band = EqBand.High,
					GainDb = high
				});
			}
			knobUnitHeightCache = ImGui.GetItemRectSize().Y;
			PositionKnob(1);
			float mid = deck.MidGainDb;
			if (DrawLabeledKnob("MID##" + label, ref mid, -15f, 15f, 0f, accent, knobRadius))
			{
				client.Send("SetEq", new SetEqCommand
				{
					Deck = id,
					Band = EqBand.Mid,
					GainDb = mid
				});
			}
			PositionKnob(2);
			float low = deck.LowGainDb;
			if (DrawLabeledKnob("LOW##" + label, ref low, -15f, 15f, 0f, accent, knobRadius))
			{
				client.Send("SetEq", new SetEqCommand
				{
					Deck = id,
					Band = EqBand.Low,
					GainDb = low
				});
			}
			PositionKnob(3);
			float filter = deck.FilterKnob;
			if (DrawLabeledKnob("FILTER##" + label, ref filter, -1f, 1f, 0f, accent, knobRadius))
			{
				client.Send("SetFilter", new SetFilterCommand
				{
					Deck = id,
					Knob = filter
				});
			}
			PositionKnob(4);
			float trim = deck.Trim;
			if (DrawLabeledKnob("GAIN##" + label, ref trim, 0f, 2f, 1f, accent, knobRadius))
			{
				client.Send("SetTrim", new SetTrimCommand
				{
					Deck = id,
					Trim = trim
				});
			}
			void PositionKnob(int index)
			{
				ImGui.SetCursorScreenPos(new Vector2(groupTop.X, groupTop.Y + (float)index * step));
			}
		}
	}

	private void DrawTransportButtons(DeckId id, DeckStatus deck, Vector4 accent, bool isDeckA)
	{
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		AudioHostClient client = plugin.AudioHostClient;
		float buttonSize = TransportButtonSize;
		float gap = 10f * Scale;
		float totalWidth = buttonSize * 6f + gap * 5f;
		if (!isDeckA)
		{
			ImGui.SetCursorPosX(ImGui.GetContentRegionAvail().X - totalWidth + ImGui.GetCursorPosX());
		}
		FontAwesomeIcon playIcon = (FontAwesomeIcon)(deck.IsPlaying ? 61516 : 61515);
		if (TransportButton.Draw("##play" + id, plugin.Fonts.Icon, playIcon, deck.IsPlaying ? "Pause" : "Play", buttonSize, accent, primary: true))
		{
			client.Send("TogglePlay", new DeckCommand
			{
				Deck = id
			});
		}
		ImGui.SameLine(0f, gap);
		if (TransportButton.Draw("##nextSong" + id, plugin.Fonts.Icon, (FontAwesomeIcon)61521, "Next song", buttonSize, accent, primary: false))
		{
			client.Send("UnloadDeck", new DeckCommand
			{
				Deck = id
			});
		}
		ImGui.SameLine(0f, gap);
		string autoplayTooltip = (deck.AutoplayEnabled ? "Autoplay next song: On" : "Autoplay next song: Off");
		if (TransportButton.Draw("##autoplay" + id, plugin.Fonts.Icon, (FontAwesomeIcon)61518, autoplayTooltip, buttonSize, accent, primary: false, deck.AutoplayEnabled))
		{
			client.Send("SetDeckAutoplay", new SetDeckAutoplayCommand
			{
				Deck = id,
				Enabled = !deck.AutoplayEnabled
			});
		}
		ImGui.SameLine(0f, gap);
		if (TransportButton.Draw("##cueJump" + id, plugin.Fonts.Icon, (FontAwesomeIcon)61512, "Jump to cue", buttonSize, accent, primary: false))
		{
			client.Send("JumpToCue", new DeckCommand
			{
				Deck = id
			});
		}
		ImGui.SameLine(0f, gap);
		if (TransportButton.Draw("##cueSet" + id, plugin.Fonts.Icon, (FontAwesomeIcon)62405, "Set cue here", buttonSize, accent, primary: false))
		{
			client.Send("SetCue", new DeckCommand
			{
				Deck = id
			});
		}
		ImGui.SameLine(0f, gap);
		DeckStatus otherDeck = ((id == DeckId.A) ? client.LatestStatus.DeckB : client.LatestStatus.DeckA);
		int num;
		if (deck.HasTrack)
		{
			float? bpm = deck.Bpm;
			if (bpm.HasValue && bpm.GetValueOrDefault() > 0f && otherDeck.HasTrack)
			{
				bpm = otherDeck.Bpm;
				num = ((bpm.HasValue && bpm.GetValueOrDefault() > 0f) ? 1 : 0);
				goto IL_02dd;
			}
		}
		num = 0;
		goto IL_02dd;
		IL_02dd:
		bool syncAvailable = (byte)num != 0;
		string syncTooltip = (deck.SyncEnabled ? $"Sync: On ({deck.TempoRatio * 100f - 100f:+0.0;-0.0}%)" : (syncAvailable ? "Sync to other deck's BPM" : "Sync unavailable - both decks need a known BPM"));
		ImGui.BeginDisabled(!syncAvailable && !deck.SyncEnabled);
		if (TransportButton.Draw("##sync" + id, plugin.Fonts.Icon, (FontAwesomeIcon)61633, syncTooltip, buttonSize, accent, primary: false, deck.SyncEnabled))
		{
			client.Send("SetDeckSync", new SetDeckSyncCommand
			{
				Deck = id,
				Enabled = !deck.SyncEnabled
			});
		}
		ImGui.EndDisabled();
	}

	private float RightAlignedX(float outerWidth, float elementsWidth)
	{
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		float num = outerWidth - BottomSectionPadding;
		ImGuiStylePtr style = ImGui.GetStyle();
		return num - ((ImGuiStylePtr)(ref style)).ScrollbarSize - elementsWidth;
	}

	private void DrawBottomSection(MixerStatusMessage status)
	{
		DeckQueuesSnapshotMessage queues = plugin.AudioHostClient.LatestDeckQueues;
		float totalWidth = ImGui.GetContentRegionAvail().X;
		float bottomHeight = MathF.Max(200f, ImGui.GetContentRegionAvail().Y);
		float middleWidth = MathF.Max(0f, totalWidth - QueueColumnWidth * 2f - DeckGap * 2f);
		DrawDeckQueueColumn(DeckId.A, "A", status.DeckA, queues.QueueA.Tracks, Theme.CyanAccent, QueueColumnWidth, bottomHeight);
		ImGui.SameLine(0f, DeckGap);
		DrawPlaylistBrowser(middleWidth, bottomHeight);
		ImGui.SameLine(0f, DeckGap);
		DrawDeckQueueColumn(DeckId.B, "B", status.DeckB, queues.QueueB.Tracks, Theme.OrangeAccent, QueueColumnWidth, bottomHeight);
	}

	private void DrawDeckQueueColumn(DeckId id, string label, DeckStatus deckStatus, IReadOnlyList<TrackDto> queue, Vector4 accent, float width, float height)
	{
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_007c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0081: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_018e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0193: Unknown result type (might be due to invalid IL or missing references)
		//IL_01b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0233: Unknown result type (might be due to invalid IL or missing references)
		//IL_031b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0335: Unknown result type (might be due to invalid IL or missing references)
		//IL_0291: Unknown result type (might be due to invalid IL or missing references)
		AudioHostClient client = plugin.AudioHostClient;
		ImGui.PushStyleVar((ImGuiStyleVar)1, new Vector2(BottomSectionPadding, BottomSectionPadding));
		ImU8String val = default(ImU8String);
		((ImU8String)(ref val))._002Ector(7, 1);
		((ImU8String)(ref val)).AppendLiteral("##queue");
		((ImU8String)(ref val)).AppendFormatted<DeckId>(id);
		ImGui.BeginChild(val, new Vector2(width, height), false, (ImGuiWindowFlags)128);
		ImGui.SetWindowFontScale(Scale);
		using (plugin.Fonts.Header.PushSafe())
		{
			ImU8String val2 = new ImU8String(13, 1);
			((ImU8String)(ref val2)).AppendLiteral("DECK ");
			((ImU8String)(ref val2)).AppendFormatted<string>(label);
			((ImU8String)(ref val2)).AppendLiteral(" PLAYING");
			ImGui.TextColored(ref accent, val2);
		}
		ImGui.Separator();
		ImGui.Spacing();
		if (!deckStatus.HasTrack)
		{
			ImGui.TextDisabled(ImU8String.op_Implicit("Nothing loaded."));
		}
		else
		{
			ImGui.AlignTextToFramePadding();
			ImGui.TextWrapped(ImU8String.op_Implicit(deckStatus.TrackTitle ?? string.Empty));
			ImGui.SameLine(RightAlignedX(width, 26f));
			if (PanelButton.Draw("##unloadDeck", plugin.Fonts.Icon, (FontAwesomeIcon)61453, null, new Vector2(24f, 22f) * Scale, accent))
			{
				client.Send("UnloadDeck", new DeckCommand
				{
					Deck = id
				});
			}
		}
		ImGui.Spacing();
		ImGui.Separator();
		ImGui.Spacing();
		using (plugin.Fonts.Header.PushSafe())
		{
			ImU8String val3 = new ImU8String(14, 1);
			((ImU8String)(ref val3)).AppendLiteral("DECK ");
			((ImU8String)(ref val3)).AppendFormatted<string>(label);
			((ImU8String)(ref val3)).AppendLiteral(" UPCOMING");
			ImGui.TextColored(ref accent, val3);
		}
		ImGui.Separator();
		ImGui.Spacing();
		if (queue.Count == 0)
		{
			ImGui.TextDisabled(ImU8String.op_Implicit("Nothing queued."));
		}
		else
		{
			string previewingPath = client.LatestStatus.PreviewingFilePath;
			for (int i = 0; i < queue.Count; i++)
			{
				TrackDto track = queue[i];
				ImGui.PushID((IntPtr)i);
				bool isPreviewing = previewingPath == track.FilePath;
				ImGui.AlignTextToFramePadding();
				ImGui.TextWrapped(ImU8String.op_Implicit(track.Title));
				if (ImGui.IsItemClicked((ImGuiMouseButton)2))
				{
					if (isPreviewing)
					{
						client.Send("StopPreviewTrack", new object());
					}
					else
					{
						client.Send("PreviewTrack", new PreviewTrackCommand
						{
							FilePath = track.FilePath
						});
					}
				}
				else if (ImGui.IsItemHovered())
				{
					ImGui.SetTooltip(ImU8String.op_Implicit(isPreviewing ? "Middle-click to stop previewing" : "Middle-click to preview (only you can hear it)"));
				}
				ImGui.SameLine(RightAlignedX(width, 26f));
				if (PanelButton.Draw("##removeQueued", plugin.Fonts.Icon, (FontAwesomeIcon)61453, null, new Vector2(24f, 22f) * Scale, accent))
				{
					client.Send("RemoveFromDeckQueue", new RemoveFromDeckQueueCommand
					{
						Deck = id,
						Index = i
					});
				}
				ImGui.TextDisabled(ImU8String.op_Implicit(FormatTime(track.DurationSeconds)));
				if (isPreviewing)
				{
					ImGui.SameLine();
					ImGui.TextColored(ref accent, ImU8String.op_Implicit("● Cueing"));
				}
				ImGui.Spacing();
				ImGui.Separator();
				ImGui.Spacing();
				ImGui.PopID();
			}
		}
		ImGui.EndChild();
		ImGui.PopStyleVar();
	}

	private void DrawPlaylistBrowser(float width, float height)
	{
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		AudioHostClient client = plugin.AudioHostClient;
		ImGuiIOPtr iO = ImGui.GetIO();
		UpdatePlaylistSectionFade(((ImGuiIOPtr)(ref iO)).DeltaTime);
		ImGui.PushStyleVar((ImGuiStyleVar)1, new Vector2(BottomSectionPadding, BottomSectionPadding));
		ImGui.BeginChild(ImU8String.op_Implicit("##playlistBrowser"), new Vector2(width, height), false, (ImGuiWindowFlags)128);
		ImGui.SetWindowFontScale(Scale);
		DrawPlaylistRequestsToggle(client.LatestPendingSongRequests.Count);
		ImGui.PushStyleVar((ImGuiStyleVar)0, playlistSectionAlpha);
		if (showingSongRequests)
		{
			DrawSongRequestsList(client, width);
		}
		else
		{
			DrawPlaylistTracks(client, width);
		}
		ImGui.PopStyleVar();
		ImGui.EndChild();
		ImGui.PopStyleVar();
	}

	private void DrawPlaylistRequestsToggle(int pendingRequestCount)
	{
		//IL_004e: Unknown result type (might be due to invalid IL or missing references)
		using (plugin.Fonts.Header.PushSafe())
		{
			if (DrawSectionToggleWord("Playlist", !showingSongRequests))
			{
				SetShowingSongRequests(value: false);
			}
			ImGui.SameLine(0f, 10f * Scale);
			ImGui.TextDisabled(ImU8String.op_Implicit("|"));
			ImGui.SameLine(0f, 10f * Scale);
			if (DrawSectionToggleWord("Requests", showingSongRequests))
			{
				SetShowingSongRequests(value: true);
			}
		}
		if (pendingRequestCount > 0)
		{
			DrawPendingRequestCountBadge(pendingRequestCount);
		}
	}

	private bool DrawSectionToggleWord(string label, bool isActive)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0023: Unknown result type (might be due to invalid IL or missing references)
		//IL_0072: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		Vector2 size = ImGui.CalcTextSize(ImU8String.op_Implicit(label), false, -1f);
		Vector2 pos = ImGui.GetCursorScreenPos();
		bool result = ImGui.InvisibleButton(ImU8String.op_Implicit("##sectionToggle" + label), size, (ImGuiButtonFlags)0);
		bool hovered = ImGui.IsItemHovered();
		Vector4 color = (isActive ? Theme.NeutralAccent : (hovered ? Theme.Text : new Vector4(Theme.Text.X, Theme.Text.Y, Theme.Text.Z, 0.55f)));
		ImDrawListPtr windowDrawList = ImGui.GetWindowDrawList();
		((ImDrawListPtr)(ref windowDrawList)).AddText(pos, ImGui.GetColorU32(color), ImU8String.op_Implicit(label));
		return result;
	}

	private void DrawPendingRequestCountBadge(int count)
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0093: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		Vector2 min = ImGui.GetItemRectMin();
		Vector2 max = ImGui.GetItemRectMax();
		string text = ((count > 9) ? "9+" : count.ToString());
		Vector2 textSize = ImGui.CalcTextSize(ImU8String.op_Implicit(text), false, -1f);
		float radius = MathF.Max(9f * Scale, textSize.X / 2f + 3f * Scale);
		Vector2 center = new Vector2(max.X + radius + 4f * Scale, (min.Y + max.Y) / 2f);
		ImDrawListPtr drawList = ImGui.GetWindowDrawList();
		((ImDrawListPtr)(ref drawList)).AddCircleFilled(center, radius, ImGui.GetColorU32(Theme.OrangeAccent));
		((ImDrawListPtr)(ref drawList)).AddText(center - textSize / 2f, ImGui.GetColorU32(Theme.Background), ImU8String.op_Implicit(text));
	}

	private void SetShowingSongRequests(bool value)
	{
		if (showingSongRequests != value && pendingShowingSongRequests != value)
		{
			pendingShowingSongRequests = value;
		}
	}

	private void UpdatePlaylistSectionFade(float dt)
	{
		float fadeStep = dt / 0.15f;
		if (pendingShowingSongRequests.HasValue)
		{
			playlistSectionAlpha = MathF.Max(0f, playlistSectionAlpha - fadeStep);
			if (playlistSectionAlpha <= 0f)
			{
				showingSongRequests = pendingShowingSongRequests.Value;
				pendingShowingSongRequests = null;
			}
		}
		else if (playlistSectionAlpha < 1f)
		{
			playlistSectionAlpha = MathF.Min(1f, playlistSectionAlpha + fadeStep);
		}
	}

	private void DrawPlaylistTracks(AudioHostClient client, float width)
	{
		//IL_006e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0088: Unknown result type (might be due to invalid IL or missing references)
		//IL_0119: Unknown result type (might be due to invalid IL or missing references)
		//IL_0136: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0163: Unknown result type (might be due to invalid IL or missing references)
		//IL_0179: Unknown result type (might be due to invalid IL or missing references)
		//IL_018f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0213: Unknown result type (might be due to invalid IL or missing references)
		//IL_0218: Unknown result type (might be due to invalid IL or missing references)
		//IL_024e: Unknown result type (might be due to invalid IL or missing references)
		IReadOnlyList<PlaylistDto> playlists = client.LatestPlaylists;
		PlaylistDto selected = playlists.FirstOrDefault((PlaylistDto playlistDto) => playlistDto.Name == selectedPlaylistName);
		BroadcastStatusMessage broadcast = client.LatestStatus.Broadcast;
		bool isCoHost = broadcast.IsLive && !broadcast.IsLead;
		ImGui.SetNextItemWidth(-1f);
		ImGui.PushStyleColor((ImGuiCol)21, Theme.Panel);
		ImGui.PushStyleColor((ImGuiCol)22, Theme.NeutralAccentHover);
		ImGui.PushStyleColor((ImGuiCol)23, Theme.NeutralAccentActive);
		bool num = ImGui.BeginCombo(ImU8String.op_Implicit("##playlistSelect"), ImU8String.op_Implicit(selected?.Name ?? "Select a playlist..."), (ImGuiComboFlags)0);
		ImGui.PopStyleColor(3);
		if (num)
		{
			foreach (PlaylistDto p in playlists)
			{
				if (ImGui.Selectable(ImU8String.op_Implicit(p.Name), p.Name == selectedPlaylistName, (ImGuiSelectableFlags)0, default(Vector2)))
				{
					selectedPlaylistName = p.Name;
				}
			}
			ImGui.EndCombo();
		}
		ImGui.Separator();
		ImGui.Spacing();
		if (selected == null)
		{
			ImGui.TextDisabled(ImU8String.op_Implicit("Pick a playlist above to see its songs."));
			return;
		}
		if (selected.Tracks.Count == 0)
		{
			ImGui.TextDisabled(ImU8String.op_Implicit("This playlist has no songs yet - add some from Settings > Library."));
			return;
		}
		foreach (TrackDto track in selected.Tracks)
		{
			ImGui.PushID(ImU8String.op_Implicit(track.FilePath));
			ImGui.AlignTextToFramePadding();
			ImGui.Text(ImU8String.op_Implicit(track.Title));
			if (ImGui.IsItemHovered())
			{
				ImGui.SetTooltip(ImU8String.op_Implicit("Right-click to set gain/BPM"));
			}
			DrawTrackGainContextMenu(client, selected.Name, track);
			ImGui.SameLine();
			float? bpm = track.Bpm;
			string bpmSuffix = ((bpm.HasValue && bpm.GetValueOrDefault() > 0f) ? $" - {track.Bpm:0.#} BPM" : string.Empty);
			ImU8String val = new ImU8String(2, 2);
			((ImU8String)(ref val)).AppendLiteral("(");
			((ImU8String)(ref val)).AppendFormatted<string>(FormatTime(track.DurationSeconds));
			((ImU8String)(ref val)).AppendFormatted<string>(bpmSuffix);
			((ImU8String)(ref val)).AppendLiteral(")");
			ImGui.TextDisabled(val);
			ImGui.SameLine(RightAlignedX(width, isCoHost ? 166f : 68f));
			if (isCoHost)
			{
				if (PanelButton.Draw("##requestToLead", plugin.Fonts.Icon, (FontAwesomeIcon)61587, "Request", new Vector2(90f, 24f) * Scale, Theme.OrangeAccent))
				{
					IPlayerCharacter localPlayer = Plugin.ObjectTable.LocalPlayer;
					string characterName = ((localPlayer != null) ? ((IGameObject)localPlayer).Name.TextValue : null) ?? "Unknown";
					client.Send("RequestSong", new RequestSongCommand
					{
						SourceFilePath = track.FilePath,
						RequesterName = characterName
					});
				}
				ImGui.SameLine();
			}
			if (PanelButton.Draw("##assignA", null, null, "A", new Vector2(30f, 24f) * Scale, Theme.CyanAccent))
			{
				AssignTrack(client, DeckId.A, track);
			}
			ImGui.SameLine();
			if (PanelButton.Draw("##assignB", null, null, "B", new Vector2(30f, 24f) * Scale, Theme.OrangeAccent))
			{
				AssignTrack(client, DeckId.B, track);
			}
			ImGui.Spacing();
			ImGui.Separator();
			ImGui.Spacing();
			ImGui.PopID();
		}
	}

	private void DrawSongRequestsList(AudioHostClient client, float width)
	{
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		//IL_006d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		//IL_01dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_01e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_021a: Unknown result type (might be due to invalid IL or missing references)
		IReadOnlyList<PendingSongRequestDto> requests = client.LatestPendingSongRequests;
		if (requests.Count == 0)
		{
			ImGui.TextDisabled(ImU8String.op_Implicit("No song requests yet - listeners can send one from their own Listener window."));
			return;
		}
		foreach (PendingSongRequestDto request in requests)
		{
			ImGui.PushID((IntPtr)request.RequestId.GetHashCode());
			ImGui.AlignTextToFramePadding();
			ImGui.Text(ImU8String.op_Implicit(request.FileName));
			ImGui.SameLine();
			ImU8String val = new ImU8String(2, 1);
			((ImU8String)(ref val)).AppendLiteral("(");
			((ImU8String)(ref val)).AppendFormatted<string>(FormatTime(request.DurationSeconds));
			((ImU8String)(ref val)).AppendLiteral(")");
			ImGui.TextDisabled(val);
			ImGui.SameLine(RightAlignedX(width, 98f));
			if (PanelButton.Draw("##acceptRequestA", null, null, "A", new Vector2(30f, 24f) * Scale, Theme.CyanAccent))
			{
				client.Send("AcceptSongRequest", new AcceptSongRequestCommand
				{
					RequestId = request.RequestId,
					Deck = DeckId.A
				});
			}
			ImGui.SameLine();
			if (PanelButton.Draw("##acceptRequestB", null, null, "B", new Vector2(30f, 24f) * Scale, Theme.OrangeAccent))
			{
				client.Send("AcceptSongRequest", new AcceptSongRequestCommand
				{
					RequestId = request.RequestId,
					Deck = DeckId.B
				});
			}
			ImGui.SameLine();
			if (PanelButton.Draw("##declineRequest", plugin.Fonts.Icon, (FontAwesomeIcon)61453, null, new Vector2(24f, 24f) * Scale, Theme.OrangeAccent))
			{
				client.Send("DeclineSongRequest", new DeclineSongRequestCommand
				{
					RequestId = request.RequestId
				});
			}
			ImU8String val2 = new ImU8String(13, 1);
			((ImU8String)(ref val2)).AppendLiteral("Requested by ");
			((ImU8String)(ref val2)).AppendFormatted<string>(request.RequesterName);
			ImGui.TextDisabled(val2);
			if (request.IsFromCoHost)
			{
				ImGui.SameLine();
				ImGui.TextColored(ref Theme.CyanAccent, ImU8String.op_Implicit("(co-host)"));
			}
			ImGui.Spacing();
			ImGui.Separator();
			ImGui.Spacing();
			ImGui.PopID();
		}
	}

	private static void AssignTrack(AudioHostClient client, DeckId deck, TrackDto track)
	{
		client.Send("AssignTrackToDeck", new AssignTrackToDeckCommand
		{
			Deck = deck,
			Title = track.Title,
			FilePath = track.FilePath,
			Gain = track.Gain,
			DurationSeconds = track.DurationSeconds,
			Bpm = track.Bpm,
			BeatGridOffsetSeconds = track.BeatGridOffsetSeconds
		});
	}

	private void DrawTrackGainContextMenu(AudioHostClient client, string playlistName, TrackDto track)
	{
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00db: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f1: Unknown result type (might be due to invalid IL or missing references)
		//IL_01d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0230: Unknown result type (might be due to invalid IL or missing references)
		//IL_0246: Unknown result type (might be due to invalid IL or missing references)
		if (ImGui.BeginPopupContextItem(ImU8String.op_Implicit("##trackGain" + track.FilePath), (ImGuiPopupFlags)1))
		{
			if (ImGui.IsWindowAppearing())
			{
				trackGainEditBuffers[track.FilePath] = track.Gain;
				trackBpmEditBuffers[track.FilePath] = track.Bpm ?? 120f;
			}
			using (plugin.Fonts.Header.PushSafe())
			{
				ImGui.Text(ImU8String.op_Implicit(track.Title));
			}
			ImGui.Separator();
			float g;
			float gain = (trackGainEditBuffers.TryGetValue(track.FilePath, out g) ? g : track.Gain);
			ImGui.SetNextItemWidth(160f * Scale);
			ImGui.SliderFloat(ImU8String.op_Implicit("Gain##" + track.FilePath), ref gain, 0f, 2f, ImU8String.op_Implicit("%.2f"), (ImGuiSliderFlags)0);
			trackGainEditBuffers[track.FilePath] = gain;
			ImGui.SameLine();
			if (PanelButton.Draw("##setTrackGain", null, null, "Set", new Vector2(40f, 24f) * Scale, Theme.CyanAccent))
			{
				client.Send("SetTrackGain", new SetTrackGainCommand
				{
					PlaylistName = playlistName,
					TrackFilePath = track.FilePath,
					Gain = gain
				});
				ImGui.CloseCurrentPopup();
			}
			ImGui.Separator();
			float? bpm = track.Bpm;
			ImGui.TextDisabled(ImU8String.op_Implicit((bpm.HasValue && bpm.GetValueOrDefault() > 0f) ? $"Detected/set BPM: {track.Bpm:0.#}" : "BPM: not yet analyzed"));
			float b;
			float bpm2 = (trackBpmEditBuffers.TryGetValue(track.FilePath, out b) ? b : (track.Bpm ?? 120f));
			ImGui.SetNextItemWidth(160f * Scale);
			ImGui.InputFloat(ImU8String.op_Implicit("BPM##" + track.FilePath), ref bpm2, 0f, 0f, ImU8String.op_Implicit("%.1f"), (ImGuiInputTextFlags)0);
			trackBpmEditBuffers[track.FilePath] = bpm2;
			ImGui.SameLine();
			if (PanelButton.Draw("##setTrackBpm", null, null, "Set", new Vector2(40f, 24f) * Scale, Theme.CyanAccent) && bpm2 > 0f)
			{
				client.Send("SetTrackBpm", new SetTrackBpmCommand
				{
					PlaylistName = playlistName,
					TrackFilePath = track.FilePath,
					Bpm = bpm2
				});
				ImGui.CloseCurrentPopup();
			}
			ImGui.EndPopup();
		}
	}

	private static bool DrawLabeledKnob(string label, ref float value, float min, float max, float defaultValue, Vector4 accent, float radius = 22f, Vector4? accent2 = null)
	{
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		string displayLabel = label.Split("##")[0];
		ImGui.BeginGroup();
		float diameter = radius * 2f;
		float textWidth = ImGui.CalcTextSize(ImU8String.op_Implicit(displayLabel), false, -1f).X;
		float cursorPosX = ImGui.GetCursorPosX();
		ImGui.SetCursorPosX(cursorPosX + MathF.Max(0f, (diameter - textWidth) / 2f));
		ImGui.TextDisabled(ImU8String.op_Implicit(displayLabel));
		ImGui.SetCursorPosX(cursorPosX);
		bool result = Knob.Draw("##" + label, ref value, min, max, defaultValue, radius, accent, accent2);
		ImGui.EndGroup();
		return result;
	}

	private static string FormatTime(double seconds)
	{
		TimeSpan t = TimeSpan.FromSeconds(seconds);
		return $"{(int)t.TotalMinutes:00}:{t.Seconds:00}";
	}

	private static string FormatElapsed(TimeSpan elapsed)
	{
		if (elapsed < TimeSpan.Zero)
		{
			elapsed = TimeSpan.Zero;
		}
		if (elapsed.TotalHours >= 1.0)
		{
			return $"{(int)elapsed.TotalHours}:{elapsed.Minutes:00}:{elapsed.Seconds:00}";
		}
		return $"{elapsed.Minutes:00}:{elapsed.Seconds:00}";
	}
}
