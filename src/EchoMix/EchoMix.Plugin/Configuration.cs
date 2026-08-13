using System;
using System.Collections.Generic;
using Dalamud.Configuration;
using EchoMix.Shared;

namespace EchoMix.Plugin;

[Serializable]
public class Configuration : IPluginConfiguration
{
	public int Version { get; set; } = 1;

	public float MasterVolume { get; set; } = 0.8f;

	public float DeckAGain { get; set; } = 1f;

	public float DeckBGain { get; set; } = 1f;

	public float CrossfaderPosition { get; set; } = 0.5f;

	public CrossfaderCurve? CrossfaderCurve { get; set; }

	public bool AutoDjEnabled { get; set; }

	public float AutoDjFadeSeconds { get; set; } = 6f;

	public ToastAnchor FollowToastAnchor { get; set; } = ToastAnchor.TopCenter;

	public bool NotifyOnListenerJoin { get; set; } = true;

	public string? LastPlaylistName { get; set; }

	public bool IsDjWindowOpen { get; set; } = true;

	public bool MuteWhenUnfocused { get; set; }

	public float UiScale { get; set; } = 1f;

	public bool IsWindowLocked { get; set; }

	public string? HostDisplayName { get; set; }

	public bool IsProximityAudio { get; set; } = true;

	public string? LastReportBugDiscordName { get; set; }

	public float ProximityRange { get; set; } = 30f;

	public string? LastRoomCode { get; set; }

	public string? LastVanityRoomCode { get; set; }

	public bool IsPubliclyListed { get; set; }

	public string? LastShowName { get; set; }

	public string? LastVenueName { get; set; }

	public string? LastVenueDataCenter { get; set; }

	public string? LastVenueWorld { get; set; }

	public string? LastVenueHousingArea { get; set; }

	public string? LastVenueWard { get; set; }

	public string? LastVenuePlot { get; set; }

	public bool LastVenueIsApartment { get; set; }

	public bool LastVenueSubdivision { get; set; }

	public string? LastSelectedSavedVenueId { get; set; }

	public int ListenerVisualizerStyle { get; set; }

	public float ListenerVisualizerSensitivity { get; set; } = 1.6f;

	public int DeckVisualizerStyle { get; set; }

	public float DeckVisualizerSensitivity { get; set; } = 1f;

	public float ListenerVolume { get; set; } = 0.5f;

	public bool ListenerAutoJoinNearbyShows { get; set; }

	public bool ListenerAutoJoinNotifications { get; set; } = true;

	public string? ExternalInputDeviceId { get; set; }

	public string? ExternalInputDeviceName { get; set; }

	public string? ExternalInputDeviceId2 { get; set; }

	public string? ExternalInputDeviceName2 { get; set; }

	public bool ExternalInputUseProcessCapture { get; set; }

	public string? ExternalInputProcessName { get; set; }

	public string? ExternalInputProcessDisplayName { get; set; }

	public string? LastSeenChangelogVersion { get; set; }

	public float PreviewDampenVolume { get; set; } = 0.5f;

	public float PreviewVolume { get; set; } = 0.6f;

	public bool ShowWelcomeOnEnable { get; set; } = true;

	public UserRole? LastChosenRole { get; set; }

	public SongRequestAccessMode SongRequestAccessMode { get; set; }

	public List<string> SongRequestWhitelist { get; set; } = new List<string>();

	public List<string> SongRequestBlacklist { get; set; } = new List<string>();

	public float DeckAAccentR { get; set; } = 0.25f;

	public float DeckAAccentG { get; set; } = 0.85f;

	public float DeckAAccentB { get; set; } = 0.95f;

	public float DeckBAccentR { get; set; } = 1f;

	public float DeckBAccentG { get; set; } = 0.6f;

	public float DeckBAccentB { get; set; } = 0.15f;

	public float BlendAccentR { get; set; } = 0.625f;

	public float BlendAccentG { get; set; } = 0.725f;

	public float BlendAccentB { get; set; } = 0.55f;

	public void Save()
	{
		Plugin.PluginInterface.SavePluginConfig((IPluginConfiguration)(object)this);
	}
}
