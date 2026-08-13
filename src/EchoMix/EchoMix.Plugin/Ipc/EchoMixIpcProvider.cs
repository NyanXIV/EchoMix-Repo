using System;
using Dalamud.Plugin.Ipc;
using EchoMix.Shared;

namespace EchoMix.Plugin.Ipc;

public sealed class EchoMixIpcProvider : IDisposable
{
	private const int CurrentApiVersion = 1;

	private readonly Plugin plugin;

	private readonly ICallGateProvider<int> apiVersionGate;

	private readonly ICallGateProvider<(bool IsLive, bool IsLead, bool IsListening, string DjName, string RoomCode, int ListenerCount)> statusGate;

	private readonly ICallGateProvider<(bool HasTrack, string Title, double PositionSeconds, double DurationSeconds)> deckAGate;

	private readonly ICallGateProvider<(bool HasTrack, string Title, double PositionSeconds, double DurationSeconds)> deckBGate;

	private readonly ICallGateProvider<(bool IsActive, bool HasTrack, string Title, string Artist, double PositionSeconds, double DurationSeconds)> spotifyGate;

	private readonly ICallGateProvider<object> statusChangedGate;

	private object? lastPublishedSnapshot;

	public EchoMixIpcProvider(Plugin plugin)
	{
		this.plugin = plugin;
		apiVersionGate = Plugin.PluginInterface.GetIpcProvider<int>("EchoMix.ApiVersion");
		apiVersionGate.RegisterFunc((Func<int>)(() => 1));
		statusGate = Plugin.PluginInterface.GetIpcProvider<(bool, bool, bool, string, string, int)>("EchoMix.GetStatus");
		statusGate.RegisterFunc((Func<(bool, bool, bool, string, string, int)>)GetStatus);
		deckAGate = Plugin.PluginInterface.GetIpcProvider<(bool, string, double, double)>("EchoMix.GetDeckA");
		deckAGate.RegisterFunc((Func<(bool, string, double, double)>)(() => ((bool HasTrack, string Title, double PositionSeconds, double DurationSeconds))GetDeck(isDeckA: true)));
		deckBGate = Plugin.PluginInterface.GetIpcProvider<(bool, string, double, double)>("EchoMix.GetDeckB");
		deckBGate.RegisterFunc((Func<(bool, string, double, double)>)(() => ((bool HasTrack, string Title, double PositionSeconds, double DurationSeconds))GetDeck(isDeckA: false)));
		spotifyGate = Plugin.PluginInterface.GetIpcProvider<(bool, bool, string, string, double, double)>("EchoMix.GetSpotifyNowPlaying");
		spotifyGate.RegisterFunc((Func<(bool, bool, string, string, double, double)>)GetSpotifyNowPlaying);
		statusChangedGate = Plugin.PluginInterface.GetIpcProvider<object>("EchoMix.StatusChanged");
	}

	public void Dispose()
	{
		((ICallGateProvider)apiVersionGate).UnregisterFunc();
		((ICallGateProvider)statusGate).UnregisterFunc();
		((ICallGateProvider)deckAGate).UnregisterFunc();
		((ICallGateProvider)deckBGate).UnregisterFunc();
		((ICallGateProvider)spotifyGate).UnregisterFunc();
	}

	private (bool, bool, bool, string, string, int) GetStatus()
	{
		BroadcastStatusMessage broadcast = plugin.AudioHostClient.LatestStatus.Broadcast;
		string djName = ((broadcast.IsLive && broadcast.IsLead) ? (plugin.Configuration.HostDisplayName ?? string.Empty) : (broadcast.HostDjName ?? string.Empty));
		return (broadcast.IsLive, broadcast.IsLead, broadcast.IsListening, djName, broadcast.RoomCode ?? string.Empty, broadcast.ListenerCount);
	}

	private (bool, string, double, double) GetDeck(bool isDeckA)
	{
		MixerStatusMessage status = plugin.AudioHostClient.LatestStatus;
		BroadcastStatusMessage broadcast = status.Broadcast;
		if (!broadcast.IsLive)
		{
			return (false, string.Empty, 0.0, 0.0);
		}
		if (!isDeckA && broadcast.IsHostSpotifyModeActive)
		{
			return (false, string.Empty, 0.0, 0.0);
		}
		if (broadcast.IsLead)
		{
			DeckStatus deck = (isDeckA ? status.DeckA : status.DeckB);
			return (deck.HasTrack, deck.TrackTitle ?? string.Empty, deck.PositionSeconds, deck.DurationSeconds);
		}
		string title = (isDeckA ? broadcast.NowPlayingTitleA : broadcast.NowPlayingTitleB);
		double position = (isDeckA ? broadcast.NowPlayingPositionSecondsA : broadcast.NowPlayingPositionSecondsB);
		double duration = (isDeckA ? broadcast.NowPlayingDurationSecondsA : broadcast.NowPlayingDurationSecondsB);
		return (!string.IsNullOrEmpty(title), title ?? string.Empty, position, duration);
	}

	private (bool, bool, string, string, double, double) GetSpotifyNowPlaying()
	{
		MixerStatusMessage status = plugin.AudioHostClient.LatestStatus;
		BroadcastStatusMessage broadcast = status.Broadcast;
		if (broadcast.IsLive && broadcast.IsLead)
		{
			SpotifyModeStatusMessage spotify = status.SpotifyMode;
			return (spotify.IsActive, spotify.IsActive && !string.IsNullOrEmpty(spotify.NowPlayingTitle), spotify.NowPlayingTitle ?? string.Empty, spotify.NowPlayingArtist ?? string.Empty, spotify.NowPlayingPositionSeconds, spotify.NowPlayingDurationSeconds);
		}
		if (broadcast.IsLive && broadcast.IsHostSpotifyModeActive)
		{
			return (true, !string.IsNullOrEmpty(broadcast.NowPlayingTitleA), broadcast.NowPlayingTitleA ?? string.Empty, string.Empty, broadcast.NowPlayingPositionSecondsA, broadcast.NowPlayingDurationSecondsA);
		}
		return (false, false, string.Empty, string.Empty, 0.0, 0.0);
	}

	public void CheckForChanges()
	{
		((bool, bool, bool, string, string, int), (bool, string, double, double), (bool, string, double, double), (bool, bool, string, string, double, double)) snapshot = (GetStatus(), GetDeck(isDeckA: true), GetDeck(isDeckA: false), GetSpotifyNowPlaying());
		if (!snapshot.Equals(lastPublishedSnapshot))
		{
			lastPublishedSnapshot = snapshot;
			statusChangedGate.SendMessage();
		}
	}
}
