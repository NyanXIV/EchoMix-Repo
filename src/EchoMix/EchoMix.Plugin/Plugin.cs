using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.Command;
using Dalamud.Interface.Windowing;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using EchoMix.Plugin.Audio;
using EchoMix.Plugin.Ipc;
using EchoMix.Plugin.UI;
using EchoMix.Shared;

namespace EchoMix.Plugin;

public sealed class Plugin : IDalamudPlugin, IDisposable
{
	private const string CommandName = "/echomix";

	private const string ListenerCommandName = "/el";

	public readonly WindowSystem WindowSystem = new WindowSystem("EchoMix");

	private readonly DjDeckWindow djDeckWindow;

	private readonly GameSoundMuteController gameSoundMuteController;

	private readonly ProximityTracker proximityTracker;

	private readonly EchoMixIpcProvider ipcProvider;

	private int connectingFlag;

	private bool settingsRestored;

	private bool? lastSentMuteState;

	private float lastSentListenVolume = -1f;

	private bool wasListening;

	private bool wasMultiHost;

	private bool wasLive;

	private bool wasHostReconnecting;

	private readonly HashSet<Guid> knownListenerIds = new HashSet<Guid>();

	private Timer? focusMuteTimer;

	private string? lastSentCharacterName;

	private float autoJoinPollAccumulator;

	private bool manualDisconnectRequested;

	private string? lastKnownAutoJoinedRoomCode;

	private string? pendingAutoJoinToastRoomCode;

	private string? pendingAutoLeaveToastDjName;

	[PluginService]
	internal static IDalamudPluginInterface PluginInterface { get; private set; }

	[PluginService]
	internal static ICommandManager CommandManager { get; private set; }

	[PluginService]
	internal static IPluginLog Log { get; private set; }

	[PluginService]
	internal static IGameConfig GameConfig { get; private set; }

	[PluginService]
	internal static IFramework Framework { get; private set; }

	[PluginService]
	internal static IObjectTable ObjectTable { get; private set; }

	[PluginService]
	internal static ITextureProvider TextureProvider { get; private set; }

	public Configuration Configuration { get; }

	public AudioHostClient AudioHostClient { get; } = new AudioHostClient();

	public Fonts Fonts { get; }

	public DjDeckWindow DjDeckWindow => djDeckWindow;

	public HostLobbyWindow HostLobbyWindow { get; }

	public SongRequestWindow SongRequestWindow { get; }

	public FollowNotificationToast FollowNotificationToast { get; }

	public ServerNoticeToast ServerNoticeToast { get; }

	public ListenerJoinedToast ListenerJoinedToast { get; }

	public BroadcastReconnectToast BroadcastReconnectToast { get; }

	public AutoJoinedShowToast AutoJoinedShowToast { get; }

	public AutoLeftShowToast AutoLeftShowToast { get; }

	public AutoJoinTracker AutoJoinTracker { get; }

	public Plugin()
	{
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Expected O, but got Unknown
		//IL_0254: Unknown result type (might be due to invalid IL or missing references)
		//IL_025e: Expected O, but got Unknown
		//IL_0259: Unknown result type (might be due to invalid IL or missing references)
		//IL_025e: Unknown result type (might be due to invalid IL or missing references)
		//IL_026e: Expected O, but got Unknown
		//IL_0280: Unknown result type (might be due to invalid IL or missing references)
		//IL_028a: Expected O, but got Unknown
		//IL_0285: Unknown result type (might be due to invalid IL or missing references)
		//IL_028a: Unknown result type (might be due to invalid IL or missing references)
		//IL_029a: Expected O, but got Unknown
		//IL_02f8: Unknown result type (might be due to invalid IL or missing references)
		//IL_0302: Expected O, but got Unknown
		Configuration = (PluginInterface.GetPluginConfig() as Configuration) ?? new Configuration();
		Theme.ApplyCustomColors(new Vector4(Configuration.DeckAAccentR, Configuration.DeckAAccentG, Configuration.DeckAAccentB, 1f), new Vector4(Configuration.DeckBAccentR, Configuration.DeckBAccentG, Configuration.DeckBAccentB, 1f), new Vector4(Configuration.BlendAccentR, Configuration.BlendAccentG, Configuration.BlendAccentB, 1f));
		Fonts = new Fonts(PluginInterface);
		gameSoundMuteController = new GameSoundMuteController(GameConfig);
		proximityTracker = new ProximityTracker(ObjectTable);
		AutoJoinTracker = new AutoJoinTracker(proximityTracker);
		djDeckWindow = new DjDeckWindow(this);
		WindowSystem.AddWindow((IWindow)(object)djDeckWindow);
		((Window)djDeckWindow).IsOpen = Configuration.IsDjWindowOpen;
		HostLobbyWindow = new HostLobbyWindow(this);
		WindowSystem.AddWindow((IWindow)(object)HostLobbyWindow);
		SongRequestWindow = new SongRequestWindow(this);
		WindowSystem.AddWindow((IWindow)(object)SongRequestWindow);
		FollowNotificationToast = new FollowNotificationToast(this);
		WindowSystem.AddWindow((IWindow)(object)FollowNotificationToast);
		ServerNoticeToast = new ServerNoticeToast(this);
		WindowSystem.AddWindow((IWindow)(object)ServerNoticeToast);
		ListenerJoinedToast = new ListenerJoinedToast(this);
		WindowSystem.AddWindow((IWindow)(object)ListenerJoinedToast);
		BroadcastReconnectToast = new BroadcastReconnectToast(this);
		WindowSystem.AddWindow((IWindow)(object)BroadcastReconnectToast);
		AutoJoinedShowToast = new AutoJoinedShowToast(this);
		WindowSystem.AddWindow((IWindow)(object)AutoJoinedShowToast);
		AutoLeftShowToast = new AutoLeftShowToast(this);
		WindowSystem.AddWindow((IWindow)(object)AutoLeftShowToast);
		ipcProvider = new EchoMixIpcProvider(this);
		CommandManager.AddHandler("/echomix", new CommandInfo(new HandlerDelegate(OnCommand))
		{
			HelpMessage = "Opens the EchoMix window."
		});
		CommandManager.AddHandler("/el", new CommandInfo(new HandlerDelegate(OnListenerCommand))
		{
			HelpMessage = "Jumps straight to the EchoMix Listener view."
		});
		PluginInterface.UiBuilder.Draw += DrawUi;
		PluginInterface.UiBuilder.OpenMainUi += ToggleDjDeckWindow;
		PluginInterface.UiBuilder.OpenConfigUi += ToggleSettingsWindow;
		Framework.Update += new OnUpdateDelegate(OnFrameworkUpdate);
		focusMuteTimer = new Timer(CheckFocusMute, null, 0, 15);
		EnsureAudioHostConnectedAsync();
	}

	public void Dispose()
	{
		//IL_00d8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e2: Expected O, but got Unknown
		MixerStatusMessage status = AudioHostClient.LatestStatus;
		Configuration.CrossfaderPosition = status.CrossfaderPosition;
		Configuration.MasterVolume = status.MasterVolume;
		Configuration.DeckAGain = status.DeckA.Gain;
		Configuration.DeckBGain = status.DeckB.Gain;
		Configuration.IsDjWindowOpen = ((Window)djDeckWindow).IsOpen;
		Configuration.Save();
		PluginInterface.UiBuilder.Draw -= DrawUi;
		PluginInterface.UiBuilder.OpenMainUi -= ToggleDjDeckWindow;
		PluginInterface.UiBuilder.OpenConfigUi -= ToggleSettingsWindow;
		Framework.Update -= new OnUpdateDelegate(OnFrameworkUpdate);
		focusMuteTimer?.Dispose();
		gameSoundMuteController.SetShouldMute(shouldMute: false);
		ipcProvider.Dispose();
		WindowSystem.RemoveAllWindows();
		CommandManager.RemoveHandler("/echomix");
		CommandManager.RemoveHandler("/el");
		djDeckWindow.Dispose();
		AudioHostClient.Send("Shutdown", new object());
		AudioHostClient.Dispose();
	}

	private void OnCommand(string command, string args)
	{
		ToggleDjDeckWindow();
	}

	private void OnListenerCommand(string command, string args)
	{
		((Window)djDeckWindow).IsOpen = true;
		djDeckWindow.ShowListenerView();
	}

	private void DrawUi()
	{
		WindowSystem.Draw();
	}

	private void ToggleDjDeckWindow()
	{
		if (!((Window)djDeckWindow).IsOpen)
		{
			djDeckWindow.ShowInitialView();
		}
		((Window)djDeckWindow).IsOpen = !((Window)djDeckWindow).IsOpen;
	}

	private void ToggleSettingsWindow()
	{
		if (!((Window)djDeckWindow).IsOpen)
		{
			djDeckWindow.ShowSettingsImmediately();
			((Window)djDeckWindow).IsOpen = true;
		}
		else
		{
			djDeckWindow.ToggleSettingsView();
		}
	}

	private void OnFrameworkUpdate(IFramework framework)
	{
		if (!AudioHostClient.IsConnected)
		{
			EnsureAudioHostConnectedAsync();
		}
		IPlayerCharacter localPlayer = ObjectTable.LocalPlayer;
		string characterName = ((localPlayer != null) ? ((IGameObject)localPlayer).Name.TextValue : null);
		if (!string.IsNullOrEmpty(characterName) && characterName != lastSentCharacterName && AudioHostClient.IsConnected)
		{
			lastSentCharacterName = characterName;
			AudioHostClient.Send("SetLocalIdentity", new SetLocalIdentityCommand
			{
				CharacterName = characterName
			});
		}
		MixerStatusMessage status = AudioHostClient.LatestStatus;
		bool isPlayingAnyAudio = status.DeckA.IsPlaying || status.DeckB.IsPlaying || status.Broadcast.IsListening || status.SpotifyMode.IsActive || status.ExternalInputMode.IsActive;
		gameSoundMuteController.SetShouldMute(isPlayingAnyAudio);
		UpdateListenVolume(status.Broadcast);
		UpdateAutoJoin(status.Broadcast, framework.UpdateDelta);
		UpdateHostLobbyVisibility(status.Broadcast);
		((Window)SongRequestWindow).IsOpen = status.Broadcast.IsListening;
		if (!status.Broadcast.IsListening)
		{
			SongRequestWindow.IsExpanded = false;
		}
		FollowedDjWentLiveMessage wentLive = AudioHostClient.ConsumeFollowedDjWentLive();
		if (wentLive != null)
		{
			FollowNotificationToast.Show(wentLive.DjName, wentLive.RoomCode);
		}
		ServerNoticeToast.ShowIfNew(status.Broadcast.ServerNotice);
		if (status.Broadcast.IsHostReconnecting && !wasHostReconnecting)
		{
			BroadcastReconnectToast.ShowDropped(status.Broadcast.RoomCode);
		}
		else if (!status.Broadcast.IsHostReconnecting && wasHostReconnecting)
		{
			if (status.Broadcast.IsLive)
			{
				BroadcastReconnectToast.ShowRecovered(status.Broadcast.RoomCode);
			}
			else
			{
				BroadcastReconnectToast.ShowGaveUp(status.Broadcast.BroadcastError);
			}
		}
		wasHostReconnecting = status.Broadcast.IsHostReconnecting;
		if (status.Broadcast.IsLive)
		{
			foreach (ListenerRosterEntryDto listener in status.Broadcast.ListenerRoster)
			{
				if (knownListenerIds.Add(listener.ListenerId) && wasLive && Configuration.NotifyOnListenerJoin)
				{
					ListenerJoinedToast.Show(listener.CharacterName);
				}
			}
		}
		else
		{
			knownListenerIds.Clear();
		}
		wasLive = status.Broadcast.IsLive;
		ipcProvider.CheckForChanges();
	}

	private void UpdateHostLobbyVisibility(BroadcastStatusMessage broadcast)
	{
		((Window)HostLobbyWindow).IsOpen = broadcast.IsLive;
		bool isMultiHost = broadcast.IsLive && broadcast.HostRoster.Count > 1;
		if (isMultiHost && !wasMultiHost)
		{
			HostLobbyWindow.IsExpanded = true;
		}
		wasMultiHost = isMultiHost;
		if (!broadcast.IsLive)
		{
			HostLobbyWindow.IsExpanded = false;
		}
	}

	private void UpdateListenVolume(BroadcastStatusMessage broadcast)
	{
		if (!broadcast.IsListening)
		{
			wasListening = false;
			return;
		}
		if (!wasListening)
		{
			lastSentListenVolume = -1f;
		}
		wasListening = true;
		float volume = Math.Clamp((broadcast.IsProximityAudio ? proximityTracker.ComputeVolume(broadcast.HostCharacterName, broadcast.ProximityRange) : 1f) * Configuration.ListenerVolume, 0f, 1.5f);
		if (!(MathF.Abs(volume - lastSentListenVolume) < 0.01f))
		{
			lastSentListenVolume = volume;
			AudioHostClient.Send("SetListenVolume", new SetListenVolumeCommand
			{
				Volume = volume
			});
		}
	}

	public void NotifyManualDisconnectRequested()
	{
		manualDisconnectRequested = true;
	}

	private void UpdateAutoJoin(BroadcastStatusMessage broadcast, TimeSpan updateDelta)
	{
		if (lastKnownAutoJoinedRoomCode != null && !broadcast.IsListening && manualDisconnectRequested)
		{
			AutoJoinTracker.NotifyManualLeave(lastKnownAutoJoinedRoomCode);
		}
		manualDisconnectRequested = false;
		autoJoinPollAccumulator += (float)updateDelta.TotalSeconds;
		if (Configuration.ListenerAutoJoinNearbyShows && autoJoinPollAccumulator >= 15f)
		{
			autoJoinPollAccumulator = 0f;
			AudioHostClient.Send("RequestPublicShows", new object());
		}
		AutoJoinDecision decision = AutoJoinTracker.Tick(Configuration, broadcast, AudioHostClient.LatestPublicShows, (float)updateDelta.TotalSeconds);
		switch (decision.Kind)
		{
		case AutoJoinDecisionKind.Join:
		{
			pendingAutoJoinToastRoomCode = decision.RoomCode;
			AudioHostClient audioHostClient = AudioHostClient;
			ConnectToRemoteCommand obj = new ConnectToRemoteCommand
			{
				RoomCode = decision.RoomCode,
				Password = string.Empty
			};
			IPlayerCharacter localPlayer = ObjectTable.LocalPlayer;
			obj.CharacterName = ((localPlayer != null) ? ((IGameObject)localPlayer).Name.TextValue : null) ?? string.Empty;
			audioHostClient.Send("ConnectToRemote", obj);
			break;
		}
		case AutoJoinDecisionKind.Leave:
			pendingAutoLeaveToastDjName = broadcast.HostDjName;
			AudioHostClient.Send("DisconnectFromRemote", new object());
			break;
		case AutoJoinDecisionKind.SwitchTo:
			AudioHostClient.Send("DisconnectFromRemote", new object());
			break;
		}
		if (pendingAutoJoinToastRoomCode != null && broadcast.IsListening && broadcast.RoomCode == pendingAutoJoinToastRoomCode)
		{
			if (Configuration.ListenerAutoJoinNotifications)
			{
				AutoJoinedShowToast.Show(broadcast.HostDjName ?? "Unknown DJ");
			}
			pendingAutoJoinToastRoomCode = null;
		}
		if (pendingAutoLeaveToastDjName != null && !broadcast.IsListening)
		{
			if (Configuration.ListenerAutoJoinNotifications)
			{
				AutoLeftShowToast.Show(pendingAutoLeaveToastDjName);
			}
			pendingAutoLeaveToastDjName = null;
		}
		lastKnownAutoJoinedRoomCode = AutoJoinTracker.AutoJoinedRoomCode;
	}

	private void CheckFocusMute(object? state)
	{
		bool shouldMute = Configuration.MuteWhenUnfocused && !GameWindowFocus.IsGameFocused;
		if (lastSentMuteState != shouldMute)
		{
			lastSentMuteState = shouldMute;
			Log.Debug($"[EchoMix] Sending SetOutputMuted={shouldMute} (gameFocused={GameWindowFocus.IsGameFocused})", Array.Empty<object>());
			AudioHostClient.Send("SetOutputMuted", new SetOutputMutedCommand
			{
				Muted = shouldMute
			});
		}
	}

	private async Task EnsureAudioHostConnectedAsync()
	{
		if (AudioHostClient.IsConnected || Interlocked.CompareExchange(ref connectingFlag, 1, 0) != 0)
		{
			return;
		}
		try
		{
			string assemblyDirectory = PluginInterface.AssemblyLocation.DirectoryName ?? throw new InvalidOperationException("Could not determine plugin assembly directory.");
			await AudioHostLauncher.ConnectOrLaunchAsync(AudioHostClient, assemblyDirectory, PluginInterface.GetPluginConfigDirectory(), Log);
			if (AudioHostClient.IsConnected && !settingsRestored)
			{
				settingsRestored = true;
				AudioHostClient.Send("SetCrossfader", new SetCrossfaderCommand
				{
					Position = Configuration.CrossfaderPosition
				});
				AudioHostClient.Send("SetCrossfaderCurve", new SetCrossfaderCurveCommand
				{
					Curve = Configuration.CrossfaderCurve
				});
				AudioHostClient.Send("SetAutoDj", new SetAutoDjCommand
				{
					Enabled = Configuration.AutoDjEnabled,
					FadeSeconds = Configuration.AutoDjFadeSeconds
				});
				AudioHostClient.Send("SetMasterVolume", new SetMasterVolumeCommand
				{
					Volume = Configuration.MasterVolume
				});
				AudioHostClient.Send("SetGain", new SetGainCommand
				{
					Deck = DeckId.A,
					Gain = Configuration.DeckAGain
				});
				AudioHostClient.Send("SetGain", new SetGainCommand
				{
					Deck = DeckId.B,
					Gain = Configuration.DeckBGain
				});
				AudioHostClient.Send("SetPreviewVolume", new SetPreviewVolumeCommand
				{
					Volume = Configuration.PreviewVolume
				});
				AudioHostClient.Send("SetPreviewDampenVolume", new SetPreviewDampenVolumeCommand
				{
					Volume = Configuration.PreviewDampenVolume
				});
				AudioHostClient.Send("SetSongRequestAccessControl", new SetSongRequestAccessControlCommand
				{
					Mode = Configuration.SongRequestAccessMode,
					Whitelist = Configuration.SongRequestWhitelist,
					Blacklist = Configuration.SongRequestBlacklist
				});
				lastSentMuteState = null;
			}
		}
		catch (Exception ex)
		{
			Log.Error(ex, "[EchoMix] Error while connecting to AudioHost", Array.Empty<object>());
		}
		finally
		{
			Interlocked.Exchange(ref connectingFlag, 0);
		}
	}
}
