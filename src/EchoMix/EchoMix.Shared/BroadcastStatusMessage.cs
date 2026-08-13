using System;
using System.Collections.Generic;

namespace EchoMix.Shared;

public sealed class BroadcastStatusMessage
{
	public bool IsLive { get; set; }

	public string? RoomCode { get; set; }

	public int ListenerCount { get; set; }

	public string? BroadcastError { get; set; }

	public DateTime? LiveSinceUtc { get; set; }

	public List<ListenerRosterEntryDto> ListenerRoster { get; set; } = new List<ListenerRosterEntryDto>();

	public bool IsListening { get; set; }

	public bool IsListenerReconnecting { get; set; }

	public bool IsHostReconnecting { get; set; }

	public string? HostDjName { get; set; }

	public string? HostCharacterName { get; set; }

	public bool IsProximityAudio { get; set; }

	public float ProximityRange { get; set; } = 30f;

	public string? NowPlayingTitleA { get; set; }

	public double NowPlayingPositionSecondsA { get; set; }

	public double NowPlayingDurationSecondsA { get; set; }

	public string? NowPlayingTitleB { get; set; }

	public double NowPlayingPositionSecondsB { get; set; }

	public double NowPlayingDurationSecondsB { get; set; }

	public bool IsHostSpotifyModeActive { get; set; }

	public string? ListenError { get; set; }

	public float[]? LeadSpectrumBandsA { get; set; }

	public float[]? LeadSpectrumBandsB { get; set; }

	public bool IsLead { get; set; } = true;

	public Guid HostId { get; set; }

	public Guid LeadHostId { get; set; }

	public List<HostRosterEntryDto> HostRoster { get; set; } = new List<HostRosterEntryDto>();

	public float MonitorVolume { get; set; } = 1f;

	public DeckQueueDto? LeadQueueA { get; set; }

	public DeckQueueDto? LeadQueueB { get; set; }

	public float SongRequestCooldownSecondsRemaining { get; set; }

	public string? SongRequestError { get; set; }

	public string? ServerNotice { get; set; }

	public DateTime? ServerNoticeReceivedUtc { get; set; }
}
