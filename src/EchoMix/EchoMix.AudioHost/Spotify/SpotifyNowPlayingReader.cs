using System;
using System.Linq;
using System.Threading.Tasks;
using Windows.Media.Control;

namespace EchoMix.AudioHost.Spotify;

public sealed class SpotifyNowPlayingReader
{
	private const string SpotifyAppUserModelId = "Spotify.exe";

	private static async Task<GlobalSystemMediaTransportControlsSession?> GetSpotifySessionAsync()
	{
		return (await GlobalSystemMediaTransportControlsSessionManager.RequestAsync()).GetSessions().FirstOrDefault((GlobalSystemMediaTransportControlsSession s) => s.SourceAppUserModelId == "Spotify.exe");
	}

	public async Task<bool> SkipNextAsync()
	{
		_ = 1;
		try
		{
			GlobalSystemMediaTransportControlsSession session = await GetSpotifySessionAsync();
			if (session == null)
			{
				return false;
			}
			return await session.TrySkipNextAsync();
		}
		catch
		{
			return false;
		}
	}

	public async Task<bool> SkipPreviousAsync()
	{
		_ = 1;
		try
		{
			GlobalSystemMediaTransportControlsSession session = await GetSpotifySessionAsync();
			if (session == null)
			{
				return false;
			}
			return await session.TrySkipPreviousAsync();
		}
		catch
		{
			return false;
		}
	}

	public async Task<bool> TogglePlayPauseAsync()
	{
		_ = 1;
		try
		{
			GlobalSystemMediaTransportControlsSession session = await GetSpotifySessionAsync();
			if (session == null)
			{
				return false;
			}
			return await session.TryTogglePlayPauseAsync();
		}
		catch
		{
			return false;
		}
	}

	public async Task<SpotifyNowPlaying?> PollAsync()
	{
		_ = 1;
		try
		{
			GlobalSystemMediaTransportControlsSession session = await GetSpotifySessionAsync();
			if (session == null)
			{
				return null;
			}
			GlobalSystemMediaTransportControlsSessionMediaProperties props = await session.TryGetMediaPropertiesAsync();
			if (string.IsNullOrEmpty(props.Title))
			{
				return null;
			}
			bool isPlaying = session.GetPlaybackInfo().PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
			GlobalSystemMediaTransportControlsSessionTimelineProperties timeline = session.GetTimelineProperties();
			TimeSpan duration = timeline.EndTime - timeline.StartTime;
			TimeSpan position = timeline.Position;
			if (isPlaying)
			{
				position += DateTimeOffset.Now - timeline.LastUpdatedTime;
			}
			if (duration > TimeSpan.Zero && position > duration)
			{
				position = duration;
			}
			return new SpotifyNowPlaying
			{
				Title = props.Title,
				Artist = props.Artist,
				DurationMs = duration.TotalMilliseconds,
				ProgressMs = position.TotalMilliseconds,
				IsPlaying = isPlaying
			};
		}
		catch
		{
			return null;
		}
	}
}
