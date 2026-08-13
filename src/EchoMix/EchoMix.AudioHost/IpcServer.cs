using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Pipes;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using EchoMix.AudioHost.Audio;
using EchoMix.AudioHost.Audio.Effects;
using EchoMix.AudioHost.Audio.ExternalInput;
using EchoMix.AudioHost.Broadcast;
using EchoMix.AudioHost.Playlists;
using EchoMix.AudioHost.Spotify;
using EchoMix.Shared;
using NAudio.Wave;
using Newtonsoft.Json;

namespace EchoMix.AudioHost;

public sealed class IpcServer
{
	private sealed class PendingSongRequest
	{
		public Guid RequestId;

		public Guid ListenerId;

		public string RequesterName = string.Empty;

		public string FileName = string.Empty;

		public string FilePath = string.Empty;

		public double DurationSeconds;

		public DateTime ReceivedAtUtc;

		public bool IsFromCoHost;
	}

	private static readonly TimeSpan IdleTimeout = TimeSpan.FromSeconds(30L);

	private static readonly TimeSpan OwnerProcessCheckInterval = TimeSpan.FromSeconds(3L);

	private static readonly TimeSpan StatusInterval = TimeSpan.FromMilliseconds(33L);

	private readonly string pipeName;

	private readonly MixerEngine mixer;

	private readonly PlaylistManager playlists;

	private readonly SoundPadManager soundPads;

	private readonly DeckQueueManager deckQueues;

	private readonly string libraryRoot;

	private readonly int? ownerProcessId;

	private readonly DateTime?[] nextLoopTriggerUtc = new DateTime?[8];

	private volatile bool clientConnected;

	private volatile bool playlistsDirty = true;

	private volatile bool soundPadsDirty = true;

	private volatile bool queuesDirty = true;

	private volatile bool audioInputDevicesDirty = true;

	private volatile bool capturableProcessesDirty = true;

	private volatile bool pendingSongRequestsDirty = true;

	private volatile bool bugReportResultDirty;

	private DateTime lastClientSeenUtc = DateTime.UtcNow;

	private bool bugReportResultSuccess;

	private string? bugReportResultError;

	private volatile bool publicShowsResultDirty;

	private PublicShowsSnapshotMessage? publicShowsSnapshot;

	private volatile bool reportShowResultDirty;

	private bool reportShowResultSuccess;

	private string? reportShowResultError;

	private volatile bool djProfilesResultDirty;

	private DjProfilesSnapshotMessage? djProfilesSnapshot;

	private volatile bool djProfileDetailResultDirty;

	private DjProfileDetailSnapshotMessage? djProfileDetailSnapshot;

	private volatile bool djProfileSaveResultDirty;

	private DjProfileSaveResultMessage? djProfileSaveResult;

	private volatile bool djProfileDeleteResultDirty;

	private DjProfileDeleteResultMessage? djProfileDeleteResult;

	private volatile bool djProfileReportResultDirty;

	private DjProfileReportAckMessage? djProfileReportResult;

	private volatile bool djProfileImageResultDirty;

	private DjProfileImageAckMessage? djProfileImageResult;

	private volatile bool djProfileLikeResultDirty;

	private DjProfileLikeResultMessage? djProfileLikeResult;

	private volatile bool djProfileFollowResultDirty;

	private DjProfileFollowResultMessage? djProfileFollowResult;

	private PresenceClient? presenceClient;

	private string? presenceCharacterName;

	private volatile bool followedDjWentLiveDirty;

	private FollowedDjWentLiveMessage? followedDjWentLive;

	private readonly List<PendingSongRequest> pendingSongRequests = new List<PendingSongRequest>();

	private string? songRequestSessionTempDir;

	private string? lastSongRequestError;

	private SongRequestAccessMode songRequestAccessMode;

	private readonly HashSet<string> songRequestWhitelist = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private readonly HashSet<string> songRequestBlacklist = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

	private readonly ConcurrentQueue<(Track Track, BpmAnalysisResult Result)> pendingBpmResults = new ConcurrentQueue<(Track, BpmAnalysisResult)>();

	private BroadcastHostConnection? broadcastHost;

	private BroadcastListenClient? listenClient;

	private volatile bool isConnectOrHostRequestInFlight;

	private string? lastBroadcastError;

	private string? lastListenError;

	private string? lastSpotifyModeError;

	private string? lastExternalInputModeError;

	private readonly SpotifyNowPlayingReader spotifyNowPlayingReader = new SpotifyNowPlayingReader();

	private SpotifyNowPlaying? latestSpotifyNowPlaying;

	private DateTime lastSpotifyPollUtc = DateTime.MinValue;

	private readonly Stopwatch tickStopwatch = Stopwatch.StartNew();

	private DateTime lastTrackInfoPushUtc = DateTime.MinValue;

	private DateTime lastSpectrumPushUtc = DateTime.MinValue;

	public IpcServer(string pipeName, MixerEngine mixer, PlaylistManager playlists, SoundPadManager soundPads, DeckQueueManager deckQueues, string libraryRoot, int? ownerProcessId)
	{
		this.pipeName = pipeName;
		this.mixer = mixer;
		this.playlists = playlists;
		this.soundPads = soundPads;
		this.deckQueues = deckQueues;
		this.libraryRoot = libraryRoot;
		this.ownerProcessId = ownerProcessId;
		foreach (Playlist playlist in this.playlists.Playlists)
		{
			foreach (Track track in playlist.Tracks)
			{
				if (!track.Bpm.HasValue)
				{
					Task.Run(delegate
					{
						AnalyzeBpmInBackground(track);
					});
				}
			}
		}
	}

	public async Task RunAsync(CancellationToken shutdownToken)
	{
		Task.Run(() => IdleWatchdogLoop(shutdownToken), shutdownToken);
		if (ownerProcessId.HasValue)
		{
			Task.Run(() => OwnerProcessWatchdogLoop(ownerProcessId.Value, shutdownToken), shutdownToken);
		}
		while (!shutdownToken.IsCancellationRequested)
		{
			NamedPipeServerStream pipe;
			try
			{
				pipe = new NamedPipeServerStream(pipeName, PipeDirection.InOut, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
			}
			catch (IOException)
			{
				Console.WriteLine("[EchoMix.AudioHost] Pipe already claimed by another instance - exiting.");
				break;
			}
			using (pipe)
			{
				try
				{
					await pipe.WaitForConnectionAsync(shutdownToken);
				}
				catch (OperationCanceledException)
				{
					break;
				}
				clientConnected = true;
				lastClientSeenUtc = DateTime.UtcNow;
				playlistsDirty = true;
				soundPadsDirty = true;
				queuesDirty = true;
				audioInputDevicesDirty = true;
				capturableProcessesDirty = true;
				Console.WriteLine("[EchoMix.AudioHost] Client connected.");
				CancellationTokenSource connectionCts = CancellationTokenSource.CreateLinkedTokenSource(shutdownToken);
				try
				{
					Task statusTask = Task.Run(() => StatusPushLoop(pipe, connectionCts.Token), connectionCts.Token);
					try
					{
						int num = 1;
						try
						{
							await ReadLoop(pipe, connectionCts.Token);
						}
						catch (Exception ex3)
						{
							Console.WriteLine("[EchoMix.AudioHost] Client loop ended: " + ex3.Message);
						}
					}
					finally
					{
						connectionCts.Cancel();
						try
						{
							await statusTask;
						}
						catch
						{
						}
						clientConnected = false;
						lastClientSeenUtc = DateTime.UtcNow;
						Console.WriteLine("[EchoMix.AudioHost] Client disconnected.");
					}
				}
				finally
				{
					if (connectionCts != null)
					{
						((IDisposable)connectionCts).Dispose();
					}
				}
			}
		}
	}

	private async Task IdleWatchdogLoop(CancellationToken token)
	{
		while (!token.IsCancellationRequested)
		{
			try
			{
				await Task.Delay(TimeSpan.FromSeconds(5L), token);
			}
			catch (OperationCanceledException)
			{
				break;
			}
			if (!clientConnected && DateTime.UtcNow - lastClientSeenUtc > IdleTimeout)
			{
				Console.WriteLine("[EchoMix.AudioHost] No client for a while - shutting down.");
				GracefulShutdownBeforeExit();
				Environment.Exit(0);
			}
		}
	}

	private async Task OwnerProcessWatchdogLoop(int ownerProcessId, CancellationToken token)
	{
		while (!token.IsCancellationRequested)
		{
			try
			{
				await Task.Delay(OwnerProcessCheckInterval, token);
			}
			catch (OperationCanceledException)
			{
				break;
			}
			if (!IsProcessRunning(ownerProcessId))
			{
				Console.WriteLine("[EchoMix.AudioHost] Owner process (the game) is no longer running - shutting down.");
				GracefulShutdownBeforeExit();
				Environment.Exit(0);
			}
		}
	}

	private static bool IsProcessRunning(int processId)
	{
		try
		{
			using Process process = Process.GetProcessById(processId);
			return !process.HasExited;
		}
		catch (ArgumentException)
		{
			return false;
		}
	}

	private async Task ReadLoop(NamedPipeServerStream pipe, CancellationToken token)
	{
		using StreamReader reader = new StreamReader(pipe, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, 4096, leaveOpen: true);
		while (pipe.IsConnected && !token.IsCancellationRequested)
		{
			string line = await reader.ReadLineAsync(token);
			if (line != null)
			{
				HandleMessage(line);
				continue;
			}
			break;
		}
	}

	private void HandleMessage(string json)
	{
		IpcEnvelope envelope;
		try
		{
			envelope = JsonConvert.DeserializeObject<IpcEnvelope>(json);
		}
		catch (JsonException)
		{
			return;
		}
		if (envelope == null)
		{
			return;
		}
		try
		{
			HandleMessageCore(envelope);
		}
		catch (Exception value)
		{
			Console.WriteLine($"[EchoMix.AudioHost] Command {envelope.Type} failed: {value}");
		}
	}

	private void HandleMessageCore(IpcEnvelope envelope)
	{
		string type = envelope.Type;
		if (type == null)
		{
			return;
		}
		switch (type.Length)
		{
		case 9:
			switch (type[3])
			{
			case 'd':
				if (type == "LoadTrack")
				{
					LoadTrackCommand loadCmd = envelope.ReadPayload<LoadTrackCommand>();
					GetDeck(loadCmd.Deck).LoadTrack(loadCmd.FilePath);
				}
				break;
			case 'p':
				if (type == "JumpToCue")
				{
					GetDeck(envelope.ReadPayload<DeckCommand>().Deck).JumpToCue();
				}
				break;
			case 'F':
				if (type == "SetFilter")
				{
					SetFilterCommand filterCmd = envelope.ReadPayload<SetFilterCommand>();
					FilterSampleProvider filter = (IsSpotifyDeckA(filterCmd.Deck) ? mixer.SpotifyFilter : (IsExternalInputDeckA(filterCmd.Deck) ? mixer.ExternalInputFilter : (IsExternalInputDeckB(filterCmd.Deck) ? mixer.ExternalInputFilter2 : GetDeck(filterCmd.Deck).Filter)));
					if (filter != null)
					{
						filter.Knob = filterCmd.Knob;
					}
				}
				break;
			case 'A':
				if (type == "SetAutoDj")
				{
					SetAutoDjCommand autoDj = envelope.ReadPayload<SetAutoDjCommand>();
					mixer.AutoDjEnabled = autoDj.Enabled;
					mixer.AutoDjFadeSeconds = autoDj.FadeSeconds;
					if (autoDj.Enabled)
					{
						deckQueues.SetAutoplayEnabled(DeckId.A, enabled: false);
						deckQueues.SetAutoplayEnabled(DeckId.B, enabled: false);
					}
				}
				break;
			}
			break;
		case 10:
			switch (type[0])
			{
			case 'T':
				if (type == "TogglePlay")
				{
					GetDeck(envelope.ReadPayload<DeckCommand>().Deck).TogglePlay();
				}
				break;
			case 'U':
				if (type == "UnloadDeck")
				{
					GetDeck(envelope.ReadPayload<DeckCommand>().Deck).Unload();
				}
				break;
			case 'J':
				if (type == "JoinAsHost")
				{
					JoinAsHostAsync(envelope.ReadPayload<JoinAsHostCommand>());
				}
				break;
			case 'R':
				if (type == "ReportShow")
				{
					SubmitShowReportAsync(envelope.ReadPayload<ReportShowCommand>());
				}
				break;
			}
			break;
		case 15:
			switch (type[3])
			{
			case 'D':
				if (type == "SetDeckAutoplay")
				{
					SetDeckAutoplayCommand autoplayCmd = envelope.ReadPayload<SetDeckAutoplayCommand>();
					deckQueues.SetAutoplayEnabled(autoplayCmd.Deck, autoplayCmd.Enabled);
				}
				break;
			case 'M':
				if (type == "SetMasterVolume")
				{
					mixer.MasterVolume = envelope.ReadPayload<SetMasterVolumeCommand>().Volume;
				}
				break;
			case 'S':
				if (type == "SetSoundPadLoop")
				{
					SetSoundPadLoopCommand loopCmd = envelope.ReadPayload<SetSoundPadLoopCommand>();
					soundPads.SetLooping(loopCmd.PadIndex, loopCmd.Looping);
					if (loopCmd.PadIndex >= 0 && loopCmd.PadIndex < nextLoopTriggerUtc.Length)
					{
						nextLoopTriggerUtc[loopCmd.PadIndex] = null;
					}
					soundPadsDirty = true;
				}
				break;
			case 'n':
				if (type == "ConnectToRemote")
				{
					ConnectToRemoteAsync(envelope.ReadPayload<ConnectToRemoteCommand>());
				}
				break;
			case 'L':
				if (type == "SetListenVolume" && listenClient != null)
				{
					listenClient.Volume = envelope.ReadPayload<SetListenVolumeCommand>().Volume;
				}
				break;
			case 'm':
				if (type == "SubmitBugReport")
				{
					SubmitBugReportAsync(envelope.ReadPayload<SubmitBugReportCommand>());
				}
				break;
			case 'e':
				if (type == "DeleteDjProfile")
				{
					DeleteDjProfileAsync(envelope.ReadPayload<DeleteDjProfileMessage>());
				}
				break;
			case 'o':
				if (type == "ReportDjProfile")
				{
					ReportDjProfileAsync(envelope.ReadPayload<SubmitDjProfileReportMessage>());
				}
				break;
			case 'p':
				if (type == "StopSpotifyMode")
				{
					mixer.StopSpotifyMode();
					lastSpotifyModeError = null;
				}
				break;
			case 't':
				if (type == "SpotifySkipNext" && mixer.IsSpotifyModeActive)
				{
					spotifyNowPlayingReader.SkipNextAsync();
				}
				break;
			}
			break;
		case 11:
			switch (type[3])
			{
			case 'D':
				if (type == "SetDeckSync")
				{
					SetDeckSyncCommand syncCmd = envelope.ReadPayload<SetDeckSyncCommand>();
					mixer.SetDeckSync(syncCmd.Deck, syncCmd.Enabled);
				}
				break;
			case 'P':
				if (type == "SetPosition")
				{
					SetPositionCommand posCmd = envelope.ReadPayload<SetPositionCommand>();
					GetDeck(posCmd.Deck).Position = TimeSpan.FromSeconds(posCmd.PositionSeconds);
				}
				break;
			case 'o':
			{
				if (!(type == "UploadTrack"))
				{
					if (type == "RemoveTrack")
					{
						RemoveTrackCommand removeCmd = envelope.ReadPayload<RemoveTrackCommand>();
						Playlist removeTarget = playlists.Playlists.Find((Playlist p) => p.Name == removeCmd.PlaylistName);
						Track removeTrack = removeTarget?.Tracks.Find((Track t) => t.FilePath == removeCmd.TrackFilePath);
						if (removeTarget != null && removeTrack != null)
						{
							playlists.RemoveTrack(removeTarget, removeTrack);
						}
						playlistsDirty = true;
					}
					break;
				}
				UploadTrackCommand uploadCmd = envelope.ReadPayload<UploadTrackCommand>();
				Playlist uploadTarget = playlists.Playlists.Find((Playlist p) => p.Name == uploadCmd.PlaylistName);
				if (uploadTarget != null && TrackImporter.IsSupported(uploadCmd.SourceFilePath) && !TrackImporter.ExceedsMaxSize(uploadCmd.SourceFilePath))
				{
					Track track = TrackImporter.Import(uploadCmd.SourceFilePath, playlists.LibraryDir);
					playlists.AddTrack(uploadTarget, track);
					Task.Run(delegate
					{
						AnalyzeBpmInBackground(track);
					});
				}
				playlistsDirty = true;
				break;
			}
			case 'T':
			{
				if (!(type == "SetTrackBpm"))
				{
					break;
				}
				SetTrackBpmCommand trackBpmCmd = envelope.ReadPayload<SetTrackBpmCommand>();
				Track bpmTrack = playlists.Playlists.Find((Playlist p) => p.Name == trackBpmCmd.PlaylistName)?.Tracks.Find((Track t) => t.FilePath == trackBpmCmd.TrackFilePath);
				if (bpmTrack != null)
				{
					float? bpm = trackBpmCmd.Bpm;
					bpmTrack.Bpm = ((bpm.HasValue && bpm.GetValueOrDefault() > 0f) ? trackBpmCmd.Bpm : ((float?)null));
					playlists.Save();
					if (mixer.DeckA.LoadedTrackFilePath == bpmTrack.FilePath)
					{
						mixer.DeckA.SetLoadedTrackBpm(bpmTrack.Bpm);
					}
					if (mixer.DeckB.LoadedTrackFilePath == bpmTrack.FilePath)
					{
						mixer.DeckB.SetLoadedTrackBpm(bpmTrack.Bpm);
					}
					mixer.RecomputeSyncRatios();
				}
				playlistsDirty = true;
				break;
			}
			case 'm':
				if (type == "PromoteHost" && broadcastHost?.PromoteAsync(envelope.ReadPayload<PromoteHostCommand>().TargetHostId) == null)
				{
					_ = Task.CompletedTask;
				}
				break;
			case 'S':
				if (type == "SetShowName")
				{
					SetShowNameCommand showNameCmd = envelope.ReadPayload<SetShowNameCommand>();
					if (broadcastHost?.SetShowNameAsync(showNameCmd.ShowName) == null)
					{
						_ = Task.CompletedTask;
					}
				}
				break;
			case 'u':
				if (type == "RequestSong")
				{
					RequestSongAsync(envelope.ReadPayload<RequestSongCommand>());
				}
				break;
			}
			break;
		case 12:
			switch (type[3])
			{
			case 'D':
				if (type == "SetDeckTempo")
				{
					SetDeckTempoCommand tempoCmd = envelope.ReadPayload<SetDeckTempoCommand>();
					mixer.SetDeckTempo(tempoCmd.Deck, tempoCmd.Ratio);
				}
				break;
			case 'v':
				if (type == "PreviewTrack")
				{
					PreviewTrackCommand previewCmd = envelope.ReadPayload<PreviewTrackCommand>();
					if (!string.IsNullOrEmpty(previewCmd.FilePath) && File.Exists(previewCmd.FilePath))
					{
						mixer.StartPreview(previewCmd.FilePath);
					}
				}
				break;
			case 'T':
				if (type == "SetTrackGain")
				{
					SetTrackGainCommand trackGainCmd = envelope.ReadPayload<SetTrackGainCommand>();
					Track gainTrack = playlists.Playlists.Find((Playlist p) => p.Name == trackGainCmd.PlaylistName)?.Tracks.Find((Track t) => t.FilePath == trackGainCmd.TrackFilePath);
					if (gainTrack != null)
					{
						gainTrack.Gain = Math.Clamp(trackGainCmd.Gain, 0f, 2f);
						playlists.Save();
					}
					playlistsDirty = true;
				}
				break;
			case 'y':
			{
				if (!(type == "PlaySoundPad"))
				{
					break;
				}
				SoundPadIndexCommand playPadCmd = envelope.ReadPayload<SoundPadIndexCommand>();
				if (playPadCmd.PadIndex >= 0 && playPadCmd.PadIndex < soundPads.Pads.Count)
				{
					SoundPad pad = soundPads.Pads[playPadCmd.PadIndex];
					if (!string.IsNullOrEmpty(pad.FilePath) && File.Exists(pad.FilePath))
					{
						mixer.PlaySoundEffect(pad.FilePath, pad.Volume);
					}
				}
				break;
			}
			case 'S':
				if (type == "SetShowImage")
				{
					SetShowImageCommand showImageCmd = envelope.ReadPayload<SetShowImageCommand>();
					if (broadcastHost?.SendShowImageAsync(showImageCmd.SourceFilePath) == null)
					{
						_ = Task.CompletedTask;
					}
				}
				break;
			}
			break;
		case 7:
			switch (type[3])
			{
			case 'G':
				if (type == "SetGain")
				{
					SetGainCommand gainCmd = envelope.ReadPayload<SetGainCommand>();
					if (IsSpotifyDeckA(gainCmd.Deck))
					{
						mixer.SpotifyGain = gainCmd.Gain;
					}
					else if (IsExternalInputDeckA(gainCmd.Deck))
					{
						mixer.ExternalInputGain = gainCmd.Gain;
					}
					else if (IsExternalInputDeckB(gainCmd.Deck))
					{
						mixer.ExternalInputGain2 = gainCmd.Gain;
					}
					else
					{
						GetDeck(gainCmd.Deck).Gain = gainCmd.Gain;
					}
				}
				break;
			case 'T':
				if (type == "SetTrim")
				{
					SetTrimCommand trimCmd = envelope.ReadPayload<SetTrimCommand>();
					if (IsSpotifyDeckA(trimCmd.Deck))
					{
						mixer.SpotifyTrim = trimCmd.Trim;
					}
					else if (IsExternalInputDeckA(trimCmd.Deck))
					{
						mixer.ExternalInputTrim = trimCmd.Trim;
					}
					else if (IsExternalInputDeckB(trimCmd.Deck))
					{
						mixer.ExternalInputTrim2 = trimCmd.Trim;
					}
					else
					{
						GetDeck(trimCmd.Deck).Trim = trimCmd.Trim;
					}
				}
				break;
			}
			break;
		case 13:
			switch (type[1])
			{
			case 'e':
				if (type == "SetCrossfader")
				{
					mixer.CrossfaderPosition = envelope.ReadPayload<SetCrossfaderCommand>().Position;
					mixer.CancelAutoDjFade();
				}
				break;
			case 't':
				if (type == "StopBroadcast")
				{
					StopBroadcastAsync();
				}
				break;
			case 'a':
				if (type == "SaveDjProfile")
				{
					SaveDjProfileAsync(envelope.ReadPayload<SaveDjProfileMessage>());
				}
				break;
			}
			break;
		case 18:
			switch (type[0])
			{
			case 'S':
				if (type == "SetCrossfaderCurve")
				{
					mixer.CrossfaderCurve = envelope.ReadPayload<SetCrossfaderCurveCommand>().Curve;
				}
				break;
			case 'D':
				if (type == "DeclineSongRequest")
				{
					DeclineSongRequest(envelope.ReadPayload<DeclineSongRequestCommand>(), "The DJ declined this request.");
				}
				break;
			case 'R':
				if (type == "RequestPublicShows")
				{
					RequestPublicShowsAsync();
				}
				break;
			case 'G':
				if (type == "GetDjProfileDetail")
				{
					GetDjProfileDetailAsync(envelope.ReadPayload<GetDjProfileDetailMessage>());
				}
				break;
			}
			break;
		case 14:
			switch (type[2])
			{
			case 't':
				if (type == "SetOutputMuted")
				{
					SetOutputMutedCommand muteCmd = envelope.ReadPayload<SetOutputMutedCommand>();
					Console.WriteLine($"[EchoMix.AudioHost] SetOutputMuted received: {muteCmd.Muted}");
					mixer.OutputMuted = muteCmd.Muted;
				}
				break;
			case 'e':
				if (type == "CreatePlaylist")
				{
					playlists.CreatePlaylist(envelope.ReadPayload<PlaylistNameCommand>().PlaylistName);
					playlistsDirty = true;
				}
				break;
			case 'l':
			{
				if (!(type == "DeletePlaylist"))
				{
					if (type == "UploadSoundPad")
					{
						UploadSoundPadCommand uploadPadCmd = envelope.ReadPayload<UploadSoundPadCommand>();
						soundPads.Upload(uploadPadCmd.PadIndex, uploadPadCmd.SourceFilePath);
						soundPadsDirty = true;
					}
					break;
				}
				PlaylistNameCommand deleteCmd = envelope.ReadPayload<PlaylistNameCommand>();
				Playlist toDelete = playlists.Playlists.Find((Playlist p) => p.Name == deleteCmd.PlaylistName);
				if (toDelete != null)
				{
					playlists.DeletePlaylist(toDelete);
				}
				playlistsDirty = true;
				break;
			}
			case 'n':
				if (type == "RenamePlaylist")
				{
					RenamePlaylistCommand renameCmd = envelope.ReadPayload<RenamePlaylistCommand>();
					Playlist toRename = playlists.Playlists.Find((Playlist p) => p.Name == renameCmd.PlaylistName);
					if (toRename != null)
					{
						playlists.RenamePlaylist(toRename, renameCmd.NewName);
					}
					playlistsDirty = true;
				}
				break;
			case 'm':
				if (type == "RemoveSoundPad")
				{
					SoundPadIndexCommand removePadCmd = envelope.ReadPayload<SoundPadIndexCommand>();
					soundPads.Remove(removePadCmd.PadIndex);
					if (removePadCmd.PadIndex >= 0 && removePadCmd.PadIndex < nextLoopTriggerUtc.Length)
					{
						nextLoopTriggerUtc[removePadCmd.PadIndex] = null;
					}
					soundPadsDirty = true;
				}
				break;
			case 'a':
				if (type == "StartBroadcast")
				{
					StartBroadcastAsync(envelope.ReadPayload<StartBroadcastCommand>());
				}
				break;
			}
			break;
		case 16:
			switch (type[5])
			{
			case 's':
				if (!(type == "RequestPlaylists"))
				{
					if (type == "RequestSoundPads")
					{
						soundPadsDirty = true;
					}
				}
				else
				{
					playlistsDirty = true;
				}
				break;
			case 'r':
				if (type == "StopPreviewTrack")
				{
					mixer.StopPreview();
				}
				break;
			case 'e':
				if (type == "SetPreviewVolume")
				{
					mixer.PreviewVolume = envelope.ReadPayload<SetPreviewVolumeCommand>().Volume;
				}
				break;
			case 'u':
				if (type == "SetSoundPadLabel")
				{
					SetSoundPadLabelCommand labelCmd = envelope.ReadPayload<SetSoundPadLabelCommand>();
					soundPads.SetLabel(labelCmd.PadIndex, labelCmd.Label);
					soundPadsDirty = true;
				}
				break;
			case 'n':
				if (type == "SetMonitorVolume" && broadcastHost != null)
				{
					broadcastHost.MonitorVolume = envelope.ReadPayload<SetMonitorVolumeCommand>().Volume;
				}
				break;
			case 'o':
				if (type == "SetProximityMode")
				{
					SetProximityModeCommand proximityCmd = envelope.ReadPayload<SetProximityModeCommand>();
					if (broadcastHost?.SetProximitySettingsAsync(proximityCmd.IsProximityAudio, proximityCmd.ProximityRange) == null)
					{
						_ = Task.CompletedTask;
					}
				}
				break;
			case 'c':
				if (type == "SetLocalIdentity")
				{
					SetLocalIdentity(envelope.ReadPayload<SetLocalIdentityCommand>().CharacterName);
				}
				break;
			case 'S':
				if (type == "StartSpotifyMode")
				{
					StartSpotifyModeAsync();
				}
				break;
			}
			break;
		case 17:
			switch (type[3])
			{
			case 'i':
				if (type == "AssignTrackToDeck")
				{
					AssignTrackToDeckCommand assignCmd = envelope.ReadPayload<AssignTrackToDeckCommand>();
					deckQueues.Assign(assignCmd.Deck, new Track
					{
						Title = assignCmd.Title,
						FilePath = assignCmd.FilePath,
						Gain = assignCmd.Gain,
						DurationSeconds = assignCmd.DurationSeconds,
						Bpm = assignCmd.Bpm,
						BeatGridOffsetSeconds = assignCmd.BeatGridOffsetSeconds
					});
					deckQueues.Pump(GetDeck(assignCmd.Deck), assignCmd.Deck);
					queuesDirty = true;
				}
				break;
			case 'S':
				if (type == "SetSoundPadVolume")
				{
					SetSoundPadVolumeCommand volumeCmd = envelope.ReadPayload<SetSoundPadVolumeCommand>();
					soundPads.SetVolume(volumeCmd.PadIndex, volumeCmd.Volume);
					soundPadsDirty = true;
				}
				break;
			case 'e':
				if (type == "AcceptSongRequest")
				{
					AcceptSongRequest(envelope.ReadPayload<AcceptSongRequestCommand>());
				}
				break;
			case 'u':
				if (type == "RequestDjProfiles")
				{
					RequestDjProfilesAsync(envelope.ReadPayload<RequestDjProfilesMessage>());
				}
				break;
			case 'D':
				if (type == "SetDjProfileImage")
				{
					SetDjProfileImageAsync(envelope.ReadPayload<SetDjProfileImageCommand>());
				}
				break;
			}
			break;
		case 19:
			switch (type[0])
			{
			case 'R':
				if (type == "RemoveFromDeckQueue")
				{
					RemoveFromDeckQueueCommand removeQueueCmd = envelope.ReadPayload<RemoveFromDeckQueueCommand>();
					deckQueues.RemoveAt(removeQueueCmd.Deck, removeQueueCmd.Index);
					queuesDirty = true;
				}
				break;
			case 'T':
				if (type == "ToggleDjProfileLike")
				{
					ToggleDjProfileLikeAsync(envelope.ReadPayload<ToggleDjProfileLikeMessage>());
				}
				break;
			case 'S':
				if (type == "SpotifySkipPrevious" && mixer.IsSpotifyModeActive)
				{
					spotifyNowPlayingReader.SkipPreviousAsync();
				}
				break;
			}
			break;
		case 22:
			switch (type[1])
			{
			case 'e':
				if (type == "SetPreviewDampenVolume")
				{
					mixer.PreviewDampenVolume = envelope.ReadPayload<SetPreviewDampenVolumeCommand>().Volume;
				}
				break;
			case 'p':
				if (type == "SpotifyTogglePlayPause" && mixer.IsSpotifyModeActive)
				{
					spotifyNowPlayingReader.TogglePlayPauseAsync();
				}
				break;
			case 't':
				if (type == "StartExternalInputMode")
				{
					StartExternalInputModeAsync(envelope.ReadPayload<StartExternalInputModeCommand>());
				}
				break;
			}
			break;
		case 21:
			switch (type[0])
			{
			case 'T':
				if (type == "ToggleDjProfileFollow")
				{
					ToggleDjProfileFollowAsync(envelope.ReadPayload<ToggleDjProfileFollowMessage>());
				}
				break;
			case 'S':
				if (type == "StopExternalInputMode")
				{
					mixer.StopExternalInputMode();
					lastExternalInputModeError = null;
				}
				break;
			}
			break;
		case 6:
			if (type == "SetCue")
			{
				GetDeck(envelope.ReadPayload<DeckCommand>().Deck).SetCue();
			}
			break;
		case 5:
		{
			if (!(type == "SetEq"))
			{
				break;
			}
			SetEqCommand eqCmd = envelope.ReadPayload<SetEqCommand>();
			EqSampleProvider eq = (IsSpotifyDeckA(eqCmd.Deck) ? mixer.SpotifyEq : (IsExternalInputDeckA(eqCmd.Deck) ? mixer.ExternalInputEq : (IsExternalInputDeckB(eqCmd.Deck) ? mixer.ExternalInputEq2 : GetDeck(eqCmd.Deck).Eq)));
			if (eq != null)
			{
				switch (eqCmd.Band)
				{
				case EqBand.Low:
					eq.LowGainDb = eqCmd.GainDb;
					break;
				case EqBand.Mid:
					eq.MidGainDb = eqCmd.GainDb;
					break;
				case EqBand.High:
					eq.HighGainDb = eqCmd.GainDb;
					break;
				}
			}
			break;
		}
		case 23:
			if (type == "SetSoundPadLoopInterval")
			{
				SetSoundPadLoopIntervalCommand intervalCmd = envelope.ReadPayload<SetSoundPadLoopIntervalCommand>();
				soundPads.SetLoopInterval(intervalCmd.PadIndex, intervalCmd.IntervalSeconds);
				soundPadsDirty = true;
			}
			break;
		case 20:
			if (type == "DisconnectFromRemote")
			{
				DisconnectFromRemoteAsync();
			}
			break;
		case 27:
		{
			if (!(type == "SetSongRequestAccessControl"))
			{
				break;
			}
			SetSongRequestAccessControlCommand accessCmd = envelope.ReadPayload<SetSongRequestAccessControlCommand>();
			songRequestAccessMode = accessCmd.Mode;
			songRequestWhitelist.Clear();
			foreach (string name in accessCmd.Whitelist)
			{
				songRequestWhitelist.Add(name);
			}
			songRequestBlacklist.Clear();
			{
				foreach (string name2 in accessCmd.Blacklist)
				{
					songRequestBlacklist.Add(name2);
				}
				break;
			}
		}
		case 24:
			if (type == "RequestAudioInputDevices")
			{
				audioInputDevicesDirty = true;
			}
			break;
		case 26:
			if (type == "RequestCapturableProcesses")
			{
				capturableProcessesDirty = true;
			}
			break;
		case 8:
			if (type == "Shutdown")
			{
				Console.WriteLine("[EchoMix.AudioHost] Shutdown requested by plugin - exiting.");
				GracefulShutdownBeforeExit();
				Environment.Exit(0);
			}
			break;
		case 25:
			break;
		}
	}

	private void GracefulShutdownBeforeExit()
	{
		try
		{
			broadcastHost?.DisposeAsync().AsTask().Wait(TimeSpan.FromSeconds(2L));
		}
		catch
		{
		}
		try
		{
			CleanupSongRequestSession();
		}
		catch
		{
		}
		try
		{
			listenClient?.DisposeAsync().AsTask().Wait(TimeSpan.FromSeconds(2L));
		}
		catch
		{
		}
		try
		{
			mixer.StopSpotifyMode();
		}
		catch
		{
		}
		try
		{
			mixer.StopExternalInputMode();
		}
		catch
		{
		}
	}

	private async Task StartBroadcastAsync(StartBroadcastCommand cmd)
	{
		if (broadcastHost != null || listenClient != null || isConnectOrHostRequestInFlight)
		{
			lastBroadcastError = ((listenClient != null) ? "You're currently listening to a show - disconnect first." : (isConnectOrHostRequestInFlight ? "Still connecting - hang on a moment." : "Already broadcasting - stop your current show first."));
			return;
		}
		isConnectOrHostRequestInFlight = true;
		try
		{
			BroadcastHostConnection connection = new BroadcastHostConnection();
			if (!(await connection.StartAsync(cmd.RoomCode, isCoHostJoin: false, cmd.Password, cmd.HostPassword, cmd.DjName, cmd.CharacterName, cmd.IsProximityAudio, cmd.ProximityRange, cmd.IsPubliclyListed, cmd.ShowName, cmd.VenueName, cmd.VenueDataCenter, cmd.VenueWorld, cmd.VenueHousingArea, cmd.VenueWard, cmd.VenuePlot, cmd.VenueIsApartment, cmd.VenueSubdivision)))
			{
				await connection.DisposeAsync();
				lastBroadcastError = connection.LastError;
				return;
			}
			broadcastHost = connection;
			mixer.BroadcastConnection = connection;
			mixer.AttachMonitorSource(connection.MonitorSource);
			lastBroadcastError = null;
			StartSongRequestSession();
			Console.WriteLine($"[EchoMix.AudioHost] Went live as lead of room {connection.RoomCode} (DJ \"{cmd.DjName}\").");
		}
		finally
		{
			isConnectOrHostRequestInFlight = false;
		}
	}

	private async Task JoinAsHostAsync(JoinAsHostCommand cmd)
	{
		if (broadcastHost != null || listenClient != null || isConnectOrHostRequestInFlight)
		{
			lastBroadcastError = ((listenClient != null) ? "You're currently listening to a show - disconnect first." : (isConnectOrHostRequestInFlight ? "Still connecting - hang on a moment." : "Already broadcasting/co-hosting - stop that first."));
			return;
		}
		isConnectOrHostRequestInFlight = true;
		try
		{
			BroadcastHostConnection connection = new BroadcastHostConnection();
			if (!(await connection.StartAsync(cmd.RoomCode, isCoHostJoin: true, string.Empty, cmd.HostPassword, cmd.DjName, cmd.CharacterName, isProximityAudio: true, 30f)))
			{
				await connection.DisposeAsync();
				lastBroadcastError = connection.LastError;
				return;
			}
			broadcastHost = connection;
			mixer.BroadcastConnection = connection;
			mixer.AttachMonitorSource(connection.MonitorSource);
			lastBroadcastError = null;
			StartSongRequestSession();
			Console.WriteLine($"[EchoMix.AudioHost] Joined room {connection.RoomCode} as {(connection.IsLead ? "lead" : "co-host")} (DJ \"{cmd.DjName}\").");
		}
		finally
		{
			isConnectOrHostRequestInFlight = false;
		}
	}

	private void StartSongRequestSession()
	{
		pendingSongRequests.Clear();
		pendingSongRequestsDirty = true;
		songRequestSessionTempDir = Path.Combine(Path.GetTempPath(), "EchoMix", "SongRequests", Guid.NewGuid().ToString("N"));
		Directory.CreateDirectory(songRequestSessionTempDir);
	}

	private void CleanupSongRequestSession()
	{
		pendingSongRequests.Clear();
		pendingSongRequestsDirty = true;
		if (songRequestSessionTempDir != null)
		{
			try
			{
				Directory.Delete(songRequestSessionTempDir, recursive: true);
			}
			catch
			{
			}
			songRequestSessionTempDir = null;
		}
	}

	private async Task StopBroadcastAsync()
	{
		if (broadcastHost != null)
		{
			mixer.BroadcastConnection = null;
			mixer.AttachMonitorSource(null);
			BroadcastHostConnection connection = broadcastHost;
			broadcastHost = null;
			if (connection.LastError != null)
			{
				lastBroadcastError = connection.LastError;
			}
			Console.WriteLine($"[EchoMix.AudioHost] Stopped {(connection.IsLead ? "broadcasting" : "co-hosting")} (was room {connection.RoomCode}).");
			await connection.DisposeAsync();
			CleanupSongRequestSession();
		}
	}

	private async Task RequestSongAsync(RequestSongCommand cmd)
	{
		BroadcastHostConnection broadcastHostConnection = broadcastHost;
		if (broadcastHostConnection != null && !broadcastHostConnection.IsLead)
		{
			lastSongRequestError = await broadcastHost.RequestSongAsync(cmd.SourceFilePath, cmd.RequesterName);
			return;
		}
		string text = ((listenClient != null) ? (await listenClient.RequestSongAsync(cmd.SourceFilePath, cmd.RequesterName)) : "Not connected to a show.");
		lastSongRequestError = text;
	}

	private void AcceptSongRequest(AcceptSongRequestCommand cmd)
	{
		int index = pendingSongRequests.FindIndex((PendingSongRequest r) => r.RequestId == cmd.RequestId);
		if (index >= 0)
		{
			PendingSongRequest request = pendingSongRequests[index];
			pendingSongRequests.RemoveAt(index);
			pendingSongRequestsDirty = true;
			deckQueues.Assign(cmd.Deck, new Track
			{
				Title = Path.GetFileNameWithoutExtension(request.FileName),
				FilePath = request.FilePath,
				Gain = 1f,
				DurationSeconds = request.DurationSeconds
			});
			deckQueues.Pump(GetDeck(cmd.Deck), cmd.Deck);
			queuesDirty = true;
		}
	}

	private void DeclineSongRequest(DeclineSongRequestCommand cmd, string reason)
	{
		int index = pendingSongRequests.FindIndex((PendingSongRequest r) => r.RequestId == cmd.RequestId);
		if (index >= 0)
		{
			PendingSongRequest request = pendingSongRequests[index];
			pendingSongRequests.RemoveAt(index);
			pendingSongRequestsDirty = true;
			if (broadcastHost?.DeclineSongRequestAsync(cmd.RequestId, request.ListenerId, reason, request.IsFromCoHost) == null)
			{
				_ = Task.CompletedTask;
			}
		}
	}

	private bool IsSongRequestAllowed(string requesterName)
	{
		return songRequestAccessMode switch
		{
			SongRequestAccessMode.Whitelist => songRequestWhitelist.Contains(requesterName), 
			SongRequestAccessMode.Blacklist => !songRequestBlacklist.Contains(requesterName), 
			_ => true, 
		};
	}

	private void DrainCompletedSongRequests()
	{
		if (broadcastHost == null)
		{
			return;
		}
		CompletedSongRequest completed;
		while (broadcastHost.TryDequeueCompletedSongRequest(out completed))
		{
			if (!completed.IsFromCoHost && !IsSongRequestAllowed(completed.RequesterName))
			{
				broadcastHost.DeclineSongRequestAsync(completed.RequestId, completed.ListenerId, "This DJ isn't accepting requests from you right now.", completed.IsFromCoHost);
				continue;
			}
			if (!SongRequestLimits.IsSupported(completed.FileName) || SongRequestLimits.ExceedsMaxSize(completed.FileBytes.LongLength) || songRequestSessionTempDir == null)
			{
				broadcastHost.DeclineSongRequestAsync(completed.RequestId, completed.ListenerId, "That file couldn't be accepted.", completed.IsFromCoHost);
				continue;
			}
			string destPath = Path.Combine(songRequestSessionTempDir, $"{completed.RequestId:N}{Path.GetExtension(completed.FileName)}");
			double durationSeconds;
			try
			{
				File.WriteAllBytes(destPath, completed.FileBytes);
				using WaveStream probe = AudioReaderFactory.Open(destPath);
				durationSeconds = probe.TotalTime.TotalSeconds;
			}
			catch
			{
				broadcastHost.DeclineSongRequestAsync(completed.RequestId, completed.ListenerId, "That file couldn't be read.", completed.IsFromCoHost);
				continue;
			}
			pendingSongRequests.Add(new PendingSongRequest
			{
				RequestId = completed.RequestId,
				ListenerId = completed.ListenerId,
				RequesterName = completed.RequesterName,
				FileName = completed.FileName,
				FilePath = destPath,
				DurationSeconds = durationSeconds,
				ReceivedAtUtc = DateTime.UtcNow,
				IsFromCoHost = completed.IsFromCoHost
			});
			pendingSongRequestsDirty = true;
		}
	}

	private async Task SubmitBugReportAsync(SubmitBugReportCommand cmd)
	{
		string logContent = null;
		try
		{
			string logPath = Path.Combine(libraryRoot, "audiohost.log");
			if (File.Exists(logPath))
			{
				using FileStream stream = new FileStream(logPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
				using StreamReader reader = new StreamReader(stream, Encoding.UTF8);
				logContent = reader.ReadToEnd();
			}
		}
		catch (Exception ex)
		{
			logContent = "(couldn't read audiohost.log: " + ex.Message + ")";
		}
		(bool, string) obj = await BugReportClient.SubmitAsync(new SubmitBugReportMessage
		{
			PluginVersion = cmd.PluginVersion,
			CharacterName = cmd.CharacterName,
			DjName = broadcastHost?.Roster.FirstOrDefault((HostRosterEntryDto h) => h.HostId == broadcastHost.HostId)?.DjName,
			Description = cmd.Description,
			DiscordName = cmd.DiscordName,
			StatusSnapshot = BuildStatusSnapshotForReport(),
			SystemInfo = cmd.SystemInfo,
			LogContent = logContent
		});
		bool success = obj.Item1;
		string error = obj.Item2;
		bugReportResultSuccess = success;
		bugReportResultError = error;
		bugReportResultDirty = true;
	}

	private async Task RequestPublicShowsAsync()
	{
		(bool, string, PublicShowsSnapshotMessage) obj = await PublicShowsClient.RequestAsync();
		bool success = obj.Item1;
		string error = obj.Item2;
		PublicShowsSnapshotMessage snapshot = obj.Item3;
		publicShowsSnapshot = (success ? snapshot : new PublicShowsSnapshotMessage
		{
			Error = error
		});
		publicShowsResultDirty = true;
	}

	private async Task SubmitShowReportAsync(ReportShowCommand cmd)
	{
		(bool, string) obj = await ShowReportClient.SubmitAsync(new SubmitShowReportMessage
		{
			RoomCode = cmd.RoomCode,
			ShowName = cmd.ShowName,
			DjName = cmd.DjName,
			Reason = cmd.Reason,
			ReporterCharacterName = cmd.ReporterCharacterName
		});
		bool success = obj.Item1;
		string error = obj.Item2;
		reportShowResultSuccess = success;
		reportShowResultError = error;
		reportShowResultDirty = true;
	}

	private async Task RequestDjProfilesAsync(RequestDjProfilesMessage cmd)
	{
		(bool, string, DjProfilesSnapshotMessage) obj = await DjProfileClient.RequestProfilesAsync(cmd);
		bool success = obj.Item1;
		string error = obj.Item2;
		DjProfilesSnapshotMessage result = obj.Item3;
		djProfilesSnapshot = (success ? result : new DjProfilesSnapshotMessage
		{
			Error = error
		});
		djProfilesResultDirty = true;
	}

	private async Task GetDjProfileDetailAsync(GetDjProfileDetailMessage cmd)
	{
		(bool, string, DjProfileDetailSnapshotMessage) obj = await DjProfileClient.GetDetailAsync(cmd);
		bool success = obj.Item1;
		string error = obj.Item2;
		DjProfileDetailSnapshotMessage result = obj.Item3;
		djProfileDetailSnapshot = (success ? result : new DjProfileDetailSnapshotMessage
		{
			Error = error
		});
		djProfileDetailResultDirty = true;
	}

	private async Task SaveDjProfileAsync(SaveDjProfileMessage cmd)
	{
		(bool, string, DjProfileSaveResultMessage) obj = await DjProfileClient.SaveAsync(cmd);
		bool success = obj.Item1;
		string error = obj.Item2;
		DjProfileSaveResultMessage result = obj.Item3;
		djProfileSaveResult = (success ? result : new DjProfileSaveResultMessage
		{
			Success = false,
			Error = error
		});
		djProfileSaveResultDirty = true;
	}

	private async Task DeleteDjProfileAsync(DeleteDjProfileMessage cmd)
	{
		(bool, string, DjProfileDeleteResultMessage) obj = await DjProfileClient.DeleteAsync(cmd);
		bool success = obj.Item1;
		string error = obj.Item2;
		DjProfileDeleteResultMessage result = obj.Item3;
		djProfileDeleteResult = (success ? result : new DjProfileDeleteResultMessage
		{
			Success = false,
			Error = error
		});
		djProfileDeleteResultDirty = true;
	}

	private async Task ReportDjProfileAsync(SubmitDjProfileReportMessage cmd)
	{
		(bool, string, DjProfileReportAckMessage) obj = await DjProfileClient.ReportAsync(cmd);
		bool success = obj.Item1;
		string error = obj.Item2;
		DjProfileReportAckMessage result = obj.Item3;
		djProfileReportResult = (success ? result : new DjProfileReportAckMessage
		{
			Accepted = false,
			Error = error
		});
		djProfileReportResultDirty = true;
	}

	private async Task SetDjProfileImageAsync(SetDjProfileImageCommand cmd)
	{
		(bool, string) obj = await DjProfileClient.UploadImageAsync(cmd.ProfileId, cmd.CharacterName, cmd.Slot, cmd.SourceFilePath);
		bool success = obj.Item1;
		string error = obj.Item2;
		djProfileImageResult = new DjProfileImageAckMessage
		{
			Success = success,
			Error = error,
			ProfileId = cmd.ProfileId,
			Slot = cmd.Slot
		};
		djProfileImageResultDirty = true;
	}

	private async Task ToggleDjProfileLikeAsync(ToggleDjProfileLikeMessage cmd)
	{
		(bool, string, DjProfileLikeResultMessage) obj = await DjProfileClient.ToggleLikeAsync(cmd);
		bool success = obj.Item1;
		string error = obj.Item2;
		DjProfileLikeResultMessage result = obj.Item3;
		djProfileLikeResult = (success ? result : new DjProfileLikeResultMessage
		{
			Success = false,
			Error = error
		});
		djProfileLikeResultDirty = true;
	}

	private async Task ToggleDjProfileFollowAsync(ToggleDjProfileFollowMessage cmd)
	{
		(bool, string, DjProfileFollowResultMessage) obj = await DjProfileClient.ToggleFollowAsync(cmd);
		bool success = obj.Item1;
		string error = obj.Item2;
		DjProfileFollowResultMessage result = obj.Item3;
		djProfileFollowResult = (success ? result : new DjProfileFollowResultMessage
		{
			Success = false,
			Error = error
		});
		djProfileFollowResultDirty = true;
	}

	private void SetLocalIdentity(string characterName)
	{
		if (!string.IsNullOrWhiteSpace(characterName) && !(characterName == presenceCharacterName))
		{
			presenceCharacterName = characterName;
			RestartPresenceClientAsync(characterName);
		}
	}

	private async Task RestartPresenceClientAsync(string characterName)
	{
		PresenceClient previous = presenceClient;
		presenceClient = new PresenceClient(characterName);
		if (previous != null)
		{
			await previous.DisposeAsync();
		}
	}

	private string BuildStatusSnapshotForReport()
	{
		List<string> lines = new List<string>
		{
			$"Broadcasting: {broadcastHost?.IsLive ?? false} (room {broadcastHost?.RoomCode ?? "-"}, {broadcastHost?.ListenerCount ?? 0} listener(s), lead: {broadcastHost?.IsLead ?? false})",
			$"Listening: {listenClient?.IsConnected ?? false}",
			$"Spotify Mode: {mixer.IsSpotifyModeActive}",
			$"External Input Mode: {mixer.IsExternalInputModeActive}"
		};
		return string.Join("\n", lines);
	}

	private async Task StartSpotifyModeAsync()
	{
		if (listenClient != null)
		{
			lastSpotifyModeError = "Can't use Spotify Mode while listening to another broadcast.";
		}
		else
		{
			lastSpotifyModeError = ((await mixer.StartSpotifyModeAsync()) ? null : mixer.SpotifyModeError);
		}
	}

	private async Task StartExternalInputModeAsync(StartExternalInputModeCommand cmd)
	{
		if (listenClient != null)
		{
			lastExternalInputModeError = "Can't use External Input Mode while listening to another broadcast.";
		}
		else
		{
			lastExternalInputModeError = ((await mixer.StartExternalInputModeAsync(cmd.DeviceId, cmd.ProcessName, cmd.DeviceId2)) ? null : mixer.ExternalInputModeError);
		}
	}

	private async Task ConnectToRemoteAsync(ConnectToRemoteCommand cmd)
	{
		if (listenClient != null || broadcastHost != null || isConnectOrHostRequestInFlight)
		{
			lastListenError = ((broadcastHost != null) ? "You're currently broadcasting - stop your show first." : (isConnectOrHostRequestInFlight ? "Still connecting - hang on a moment." : "Already connected to a show - disconnect first."));
			return;
		}
		isConnectOrHostRequestInFlight = true;
		try
		{
			if (mixer.IsSpotifyModeActive)
			{
				mixer.StopSpotifyMode();
			}
			if (mixer.IsExternalInputModeActive)
			{
				mixer.StopExternalInputMode();
			}
			BroadcastListenClient client = new BroadcastListenClient();
			if (!(await client.ConnectAsync(cmd.RoomCode, cmd.Password, cmd.CharacterName)))
			{
				lastListenError = client.LastError;
				await client.DisposeAsync();
			}
			else
			{
				mixer.Stop();
				listenClient = client;
				lastListenError = null;
			}
		}
		finally
		{
			isConnectOrHostRequestInFlight = false;
		}
	}

	private async Task DisconnectFromRemoteAsync()
	{
		if (listenClient != null)
		{
			BroadcastListenClient client = listenClient;
			listenClient = null;
			lastListenError = client.LastError;
			await client.DisposeAsync();
			mixer.Start();
		}
	}

	private async Task PollSpotifyNowPlayingAsync()
	{
		latestSpotifyNowPlaying = await spotifyNowPlayingReader.PollAsync();
	}

	private DeckEngine GetDeck(DeckId id)
	{
		if (id != DeckId.A)
		{
			return mixer.DeckB;
		}
		return mixer.DeckA;
	}

	private bool IsSpotifyDeckA(DeckId deck)
	{
		if (deck == DeckId.A)
		{
			return mixer.IsSpotifyModeActive;
		}
		return false;
	}

	private bool IsExternalInputDeckA(DeckId deck)
	{
		if (deck == DeckId.A)
		{
			return mixer.IsExternalInputModeActive;
		}
		return false;
	}

	private bool IsExternalInputDeckB(DeckId deck)
	{
		if (deck == DeckId.B)
		{
			return mixer.IsExternalInput2Active;
		}
		return false;
	}

	private async Task StatusPushLoop(NamedPipeServerStream pipe, CancellationToken token)
	{
		_ = 27;
		try
		{
			while (pipe.IsConnected && !token.IsCancellationRequested)
			{
				if (listenClient != null && !listenClient.IsConnected && !listenClient.IsReconnecting)
				{
					await DisconnectFromRemoteAsync();
				}
				if (broadcastHost != null && !broadcastHost.IsLive && !broadcastHost.IsReconnecting)
				{
					await StopBroadcastAsync();
				}
				if (mixer.IsSpotifyModeActive && !mixer.IsSpotifyCaptureAlive)
				{
					mixer.StopSpotifyMode();
					lastSpotifyModeError = "Spotify closed - Spotify Mode stopped.";
				}
				if (mixer.IsExternalInputModeActive && !mixer.IsExternalInputCaptureAlive)
				{
					mixer.StopExternalInputMode();
					lastExternalInputModeError = "Selected input device disconnected - External Input Mode stopped.";
				}
				if (mixer.IsSpotifyModeActive && DateTime.UtcNow - lastSpotifyPollUtc >= TimeSpan.FromSeconds(1L))
				{
					lastSpotifyPollUtc = DateTime.UtcNow;
					PollSpotifyNowPlayingAsync();
				}
				TriggerDueLoops();
				if (deckQueues.Pump(mixer.DeckA, DeckId.A))
				{
					queuesDirty = true;
				}
				if (deckQueues.Pump(mixer.DeckB, DeckId.B))
				{
					queuesDirty = true;
				}
				mixer.RecomputeSyncRatios();
				float deltaSeconds = (float)tickStopwatch.Elapsed.TotalSeconds;
				tickStopwatch.Restart();
				mixer.Tick(deltaSeconds);
				FollowedDjWentLiveMessage wentLive = presenceClient?.DrainNotification();
				if (wentLive != null)
				{
					followedDjWentLive = wentLive;
					followedDjWentLiveDirty = true;
				}
				bool gotBpmResult = false;
				(Track, BpmAnalysisResult) bpmResult;
				while (pendingBpmResults.TryDequeue(out bpmResult))
				{
					gotBpmResult = true;
					bpmResult.Item1.Bpm = bpmResult.Item2.Bpm;
					bpmResult.Item1.BeatGridOffsetSeconds = bpmResult.Item2.BeatGridOffsetSeconds;
					if (mixer.DeckA.LoadedTrackFilePath == bpmResult.Item1.FilePath)
					{
						mixer.DeckA.SetLoadedTrackBpm(bpmResult.Item2.Bpm);
						mixer.DeckA.SetLoadedTrackBeatGridOffset(bpmResult.Item2.BeatGridOffsetSeconds);
					}
					if (mixer.DeckB.LoadedTrackFilePath == bpmResult.Item1.FilePath)
					{
						mixer.DeckB.SetLoadedTrackBpm(bpmResult.Item2.Bpm);
						mixer.DeckB.SetLoadedTrackBeatGridOffset(bpmResult.Item2.BeatGridOffsetSeconds);
					}
				}
				if (gotBpmResult)
				{
					playlists.Save();
					playlistsDirty = true;
					mixer.RecomputeSyncRatios();
				}
				DrainCompletedSongRequests();
				await SendAsync(pipe, IpcEnvelope.For("MixerStatus", BuildMixerStatus()), token);
				await SendAsync(pipe, IpcEnvelope.For("Spectrum", new SpectrumMessage
				{
					Deck = DeckId.A,
					Bands = mixer.AnalyzerA.GetSpectrum(40)
				}), token);
				await SendAsync(pipe, IpcEnvelope.For("Spectrum", new SpectrumMessage
				{
					Deck = DeckId.B,
					Bands = mixer.AnalyzerB.GetSpectrum(40)
				}), token);
				if (listenClient != null)
				{
					await SendAsync(pipe, IpcEnvelope.For("ListenSpectrum", new ListenSpectrumMessage
					{
						Bands = listenClient.Analyzer.GetSpectrum(40),
						BandsA = listenClient.SpectrumA,
						BandsB = listenClient.SpectrumB
					}), token);
				}
				if (broadcastHost != null && DateTime.UtcNow - lastTrackInfoPushUtc >= TimeSpan.FromSeconds(1L))
				{
					lastTrackInfoPushUtc = DateTime.UtcNow;
					var (titleA, positionA, durationA) = GetDeckTrackInfo(DeckId.A);
					var (titleB, positionB, durationB) = GetDeckTrackInfo(DeckId.B);
					await broadcastHost.SetTrackInfoAsync(titleA, positionA, durationA, titleB, positionB, durationB, mixer.IsSpotifyModeActive);
				}
				if (broadcastHost != null && DateTime.UtcNow - lastSpectrumPushUtc >= TimeSpan.FromMilliseconds(66L))
				{
					lastSpectrumPushUtc = DateTime.UtcNow;
					await broadcastHost.SetSpectrumAsync(mixer.AnalyzerA.GetSpectrum(40), mixer.AnalyzerB.GetSpectrum(40));
				}
				if (playlistsDirty)
				{
					playlistsDirty = false;
					await SendAsync(pipe, IpcEnvelope.For("PlaylistsSnapshot", BuildPlaylistsSnapshot()), token);
				}
				if (soundPadsDirty)
				{
					soundPadsDirty = false;
					await SendAsync(pipe, IpcEnvelope.For("SoundPadsSnapshot", BuildSoundPadsSnapshot()), token);
				}
				if (queuesDirty)
				{
					queuesDirty = false;
					DeckQueuesSnapshotMessage queuesSnapshot = BuildDeckQueuesSnapshot();
					await SendAsync(pipe, IpcEnvelope.For("DeckQueuesSnapshot", queuesSnapshot), token);
					BroadcastHostConnection broadcastHostConnection = broadcastHost;
					if (broadcastHostConnection != null && broadcastHostConnection.IsLead)
					{
						await broadcastHost.SetDeckQueuesAsync(queuesSnapshot.QueueA, queuesSnapshot.QueueB);
					}
				}
				if (audioInputDevicesDirty)
				{
					audioInputDevicesDirty = false;
					await SendAsync(pipe, IpcEnvelope.For("AudioInputDevicesSnapshot", BuildAudioInputDevicesSnapshot()), token);
				}
				if (capturableProcessesDirty)
				{
					capturableProcessesDirty = false;
					await SendAsync(pipe, IpcEnvelope.For("CapturableProcessesSnapshot", BuildCapturableProcessesSnapshot()), token);
				}
				if (pendingSongRequestsDirty)
				{
					pendingSongRequestsDirty = false;
					await SendAsync(pipe, IpcEnvelope.For("PendingSongRequestsSnapshot", BuildPendingSongRequestsSnapshot()), token);
				}
				if (bugReportResultDirty)
				{
					bugReportResultDirty = false;
					await SendAsync(pipe, IpcEnvelope.For("BugReportResult", new BugReportResultMessage
					{
						Success = bugReportResultSuccess,
						Error = bugReportResultError
					}), token);
				}
				if (publicShowsResultDirty)
				{
					publicShowsResultDirty = false;
					await SendAsync(pipe, IpcEnvelope.For("PublicShowsSnapshot", publicShowsSnapshot), token);
				}
				if (reportShowResultDirty)
				{
					reportShowResultDirty = false;
					await SendAsync(pipe, IpcEnvelope.For("ReportShowResult", new ReportShowResultMessage
					{
						Success = reportShowResultSuccess,
						Error = reportShowResultError
					}), token);
				}
				if (djProfilesResultDirty)
				{
					djProfilesResultDirty = false;
					await SendAsync(pipe, IpcEnvelope.For("DjProfilesSnapshot", djProfilesSnapshot), token);
				}
				if (djProfileDetailResultDirty)
				{
					djProfileDetailResultDirty = false;
					await SendAsync(pipe, IpcEnvelope.For("DjProfileDetailSnapshot", djProfileDetailSnapshot), token);
				}
				if (djProfileSaveResultDirty)
				{
					djProfileSaveResultDirty = false;
					await SendAsync(pipe, IpcEnvelope.For("DjProfileSaveResult", djProfileSaveResult), token);
				}
				if (djProfileDeleteResultDirty)
				{
					djProfileDeleteResultDirty = false;
					await SendAsync(pipe, IpcEnvelope.For("DjProfileDeleteResult", djProfileDeleteResult), token);
				}
				if (djProfileReportResultDirty)
				{
					djProfileReportResultDirty = false;
					await SendAsync(pipe, IpcEnvelope.For("DjProfileReportResult", djProfileReportResult), token);
				}
				if (djProfileImageResultDirty)
				{
					djProfileImageResultDirty = false;
					await SendAsync(pipe, IpcEnvelope.For("DjProfileImageResult", djProfileImageResult), token);
				}
				if (djProfileLikeResultDirty)
				{
					djProfileLikeResultDirty = false;
					await SendAsync(pipe, IpcEnvelope.For("DjProfileLikeResult", djProfileLikeResult), token);
				}
				if (djProfileFollowResultDirty)
				{
					djProfileFollowResultDirty = false;
					await SendAsync(pipe, IpcEnvelope.For("DjProfileFollowResult", djProfileFollowResult), token);
				}
				if (followedDjWentLiveDirty)
				{
					followedDjWentLiveDirty = false;
					await SendAsync(pipe, IpcEnvelope.For("FollowedDjWentLive", followedDjWentLive), token);
				}
				await Task.Delay(StatusInterval, token);
			}
		}
		catch (OperationCanceledException)
		{
		}
		catch (IOException)
		{
		}
	}

	private void AnalyzeBpmInBackground(Track track)
	{
		BpmAnalysisResult result = BpmAnalyzer.Analyze(track.FilePath);
		float? bpm = result.Bpm;
		if (bpm.HasValue && bpm.GetValueOrDefault() > 0f)
		{
			pendingBpmResults.Enqueue((track, result));
		}
	}

	private void TriggerDueLoops()
	{
		DateTime now = DateTime.UtcNow;
		for (int i = 0; i < soundPads.Pads.Count; i++)
		{
			SoundPad pad = soundPads.Pads[i];
			if (!pad.Looping || string.IsNullOrEmpty(pad.FilePath))
			{
				nextLoopTriggerUtc[i] = null;
				continue;
			}
			if (nextLoopTriggerUtc[i].HasValue)
			{
				DateTime value = now;
				DateTime? dateTime = nextLoopTriggerUtc[i];
				if (value < dateTime)
				{
					continue;
				}
			}
			if (File.Exists(pad.FilePath))
			{
				mixer.PlaySoundEffect(pad.FilePath, pad.Volume);
			}
			nextLoopTriggerUtc[i] = now.AddSeconds(Math.Max(0.1f, pad.LoopIntervalSeconds));
		}
	}

	private static async Task SendAsync(NamedPipeServerStream pipe, IpcEnvelope envelope, CancellationToken token)
	{
		string json = JsonConvert.SerializeObject(envelope);
		byte[] bytes = Encoding.UTF8.GetBytes(json + "\n");
		await pipe.WriteAsync(bytes, token);
		await pipe.FlushAsync(token);
	}

	private (string? Title, double Position, double Duration) GetDeckTrackInfo(DeckId id)
	{
		if (id == DeckId.A && mixer.IsSpotifyModeActive && latestSpotifyNowPlaying != null && !string.IsNullOrEmpty(latestSpotifyNowPlaying.Title))
		{
			string artistPart = (string.IsNullOrEmpty(latestSpotifyNowPlaying.Artist) ? string.Empty : (" - " + latestSpotifyNowPlaying.Artist));
			return (Title: latestSpotifyNowPlaying.Title + artistPart, Position: latestSpotifyNowPlaying.ProgressMs / 1000.0, Duration: latestSpotifyNowPlaying.DurationMs / 1000.0);
		}
		if (id == DeckId.A && mixer.IsExternalInputModeActive)
		{
			return (Title: "Live Input", Position: 0.0, Duration: 0.0);
		}
		if (id == DeckId.B && mixer.IsExternalInput2Active)
		{
			return (Title: "Live Input", Position: 0.0, Duration: 0.0);
		}
		DeckEngine deck = ((id == DeckId.A) ? mixer.DeckA : mixer.DeckB);
		if (!deck.HasTrack)
		{
			return (Title: null, Position: 0.0, Duration: 0.0);
		}
		return (Title: deck.LoadedTrackTitle, Position: deck.Position.TotalSeconds, Duration: deck.Duration.TotalSeconds);
	}

	private MixerStatusMessage BuildMixerStatus()
	{
		return new MixerStatusMessage
		{
			DeckA = BuildDeckStatus(DeckId.A, mixer.DeckA, mixer.PeakA),
			DeckB = BuildDeckStatus(DeckId.B, mixer.DeckB, mixer.PeakB),
			CrossfaderPosition = mixer.CrossfaderPosition,
			CrossfaderCurve = mixer.CrossfaderCurve,
			AutoDjEnabled = mixer.AutoDjEnabled,
			AutoDjFadeSeconds = mixer.AutoDjFadeSeconds,
			MasterVolume = mixer.MasterVolume,
			IsOutputMuted = mixer.OutputMuted,
			OutputPeak = mixer.OutputPeak,
			Broadcast = BuildBroadcastStatus(),
			SpotifyMode = BuildSpotifyModeStatus(),
			ExternalInputMode = BuildExternalInputModeStatus(),
			PreviewingFilePath = mixer.PreviewingFilePath
		};
	}

	private SpotifyModeStatusMessage BuildSpotifyModeStatus()
	{
		bool active = mixer.IsSpotifyModeActive;
		SpotifyNowPlaying nowPlaying = (active ? latestSpotifyNowPlaying : null);
		return new SpotifyModeStatusMessage
		{
			IsActive = active,
			Error = (mixer.SpotifyModeError ?? lastSpotifyModeError),
			NowPlayingTitle = nowPlaying?.Title,
			NowPlayingArtist = nowPlaying?.Artist,
			NowPlayingPositionSeconds = (nowPlaying?.ProgressMs ?? 0.0) / 1000.0,
			NowPlayingDurationSeconds = (nowPlaying?.DurationMs ?? 0.0) / 1000.0,
			NowPlayingIsPlaying = (nowPlaying?.IsPlaying ?? false)
		};
	}

	private ExternalInputModeStatusMessage BuildExternalInputModeStatus()
	{
		return new ExternalInputModeStatusMessage
		{
			IsActive = mixer.IsExternalInputModeActive,
			Error = (mixer.ExternalInputModeError ?? lastExternalInputModeError),
			DeviceName = mixer.ExternalInputDeviceName,
			IsSecondActive = mixer.IsExternalInput2Active,
			DeviceName2 = mixer.ExternalInputDeviceName2
		};
	}

	private AudioInputDevicesSnapshotMessage BuildAudioInputDevicesSnapshot()
	{
		return new AudioInputDevicesSnapshotMessage
		{
			Devices = (from d in AudioInputDevices.List()
				select new AudioInputDeviceDto
				{
					Id = d.Id,
					Name = d.Name
				}).ToList()
		};
	}

	private CapturableProcessesSnapshotMessage BuildCapturableProcessesSnapshot()
	{
		return new CapturableProcessesSnapshotMessage
		{
			Processes = (from p in CapturableProcesses.List()
				select new CapturableProcessDto
				{
					ProcessName = p.ProcessName,
					DisplayName = p.DisplayName
				}).ToList()
		};
	}

	private BroadcastStatusMessage BuildBroadcastStatus()
	{
		return new BroadcastStatusMessage
		{
			IsLive = (broadcastHost?.IsLive ?? false),
			RoomCode = (broadcastHost?.RoomCode ?? listenClient?.RoomCode),
			ListenerCount = (broadcastHost?.ListenerCount ?? 0),
			ListenerRoster = (broadcastHost?.ListenerRoster.ToList() ?? new List<ListenerRosterEntryDto>()),
			BroadcastError = (broadcastHost?.LastError ?? lastBroadcastError),
			LiveSinceUtc = (broadcastHost?.RoomLiveSinceUtc ?? listenClient?.RoomLiveSinceUtc),
			IsListening = (listenClient?.IsConnected ?? false),
			IsListenerReconnecting = (listenClient?.IsReconnecting ?? false),
			IsHostReconnecting = (broadcastHost?.IsReconnecting ?? false),
			HostDjName = listenClient?.HostDjName,
			HostCharacterName = listenClient?.HostCharacterName,
			IsProximityAudio = (listenClient?.IsProximityAudio ?? false),
			ProximityRange = (listenClient?.ProximityRange ?? 30f),
			NowPlayingTitleA = (listenClient?.NowPlayingTitleA ?? broadcastHost?.LatestLeadTrackInfo?.TitleA),
			NowPlayingPositionSecondsA = (listenClient?.NowPlayingPositionSecondsA ?? (broadcastHost?.LatestLeadTrackInfo?.PositionSecondsA).GetValueOrDefault()),
			NowPlayingDurationSecondsA = (listenClient?.NowPlayingDurationSecondsA ?? (broadcastHost?.LatestLeadTrackInfo?.DurationSecondsA).GetValueOrDefault()),
			NowPlayingTitleB = (listenClient?.NowPlayingTitleB ?? broadcastHost?.LatestLeadTrackInfo?.TitleB),
			NowPlayingPositionSecondsB = (listenClient?.NowPlayingPositionSecondsB ?? (broadcastHost?.LatestLeadTrackInfo?.PositionSecondsB).GetValueOrDefault()),
			NowPlayingDurationSecondsB = (listenClient?.NowPlayingDurationSecondsB ?? (broadcastHost?.LatestLeadTrackInfo?.DurationSecondsB).GetValueOrDefault()),
			IsHostSpotifyModeActive = (listenClient?.IsHostSpotifyModeActive ?? (broadcastHost?.LatestLeadTrackInfo?.IsSpotifyModeActive == true)),
			ListenError = (listenClient?.LastError ?? lastListenError),
			IsLead = (broadcastHost?.IsLead ?? true),
			HostId = (broadcastHost?.HostId ?? Guid.Empty),
			LeadHostId = (broadcastHost?.LeadHostId ?? Guid.Empty),
			HostRoster = (broadcastHost?.Roster.ToList() ?? new List<HostRosterEntryDto>()),
			MonitorVolume = (broadcastHost?.MonitorVolume ?? 1f),
			LeadQueueA = broadcastHost?.LatestLeadQueues?.QueueA,
			LeadQueueB = broadcastHost?.LatestLeadQueues?.QueueB,
			LeadSpectrumBandsA = broadcastHost?.LatestLeadSpectrum?.BandsA,
			LeadSpectrumBandsB = broadcastHost?.LatestLeadSpectrum?.BandsB,
			SongRequestCooldownSecondsRemaining = ((listenClient != null) ? ((float)listenClient.SongRequestCooldownRemaining.TotalSeconds) : 0f),
			SongRequestError = (lastSongRequestError ?? listenClient?.LastSongRequestFeedback),
			ServerNotice = (broadcastHost?.LatestServerNotice ?? listenClient?.LatestServerNotice),
			ServerNoticeReceivedUtc = (broadcastHost?.ServerNoticeReceivedUtc ?? listenClient?.ServerNoticeReceivedUtc)
		};
	}

	private DeckStatus BuildDeckStatus(DeckId id, DeckEngine deck, float peakLevel)
	{
		DeckStatus status = new DeckStatus
		{
			HasTrack = deck.HasTrack,
			TrackTitle = deck.LoadedTrackTitle,
			IsPlaying = deck.IsPlaying,
			PositionSeconds = deck.Position.TotalSeconds,
			DurationSeconds = deck.Duration.TotalSeconds,
			CuePointSeconds = deck.CuePoint.TotalSeconds,
			Gain = deck.Gain,
			Trim = deck.Trim,
			LowGainDb = (deck.Eq?.LowGainDb ?? 0f),
			MidGainDb = (deck.Eq?.MidGainDb ?? 0f),
			HighGainDb = (deck.Eq?.HighGainDb ?? 0f),
			FilterKnob = (deck.Filter?.Knob ?? 0f),
			PeakLevel = peakLevel,
			AutoplayEnabled = deckQueues.IsAutoplayEnabled(id),
			Bpm = deck.LoadedTrackBpm,
			SyncEnabled = ((id == DeckId.A) ? mixer.SyncEnabledA : mixer.SyncEnabledB),
			TempoRatio = deck.TempoRatio
		};
		if (IsSpotifyDeckA(id))
		{
			status.Gain = mixer.SpotifyGain;
			status.Trim = mixer.SpotifyTrim;
			status.LowGainDb = mixer.SpotifyEq?.LowGainDb ?? 0f;
			status.MidGainDb = mixer.SpotifyEq?.MidGainDb ?? 0f;
			status.HighGainDb = mixer.SpotifyEq?.HighGainDb ?? 0f;
			status.FilterKnob = mixer.SpotifyFilter?.Knob ?? 0f;
			status.Bpm = null;
		}
		else if (IsExternalInputDeckA(id))
		{
			status.Gain = mixer.ExternalInputGain;
			status.Trim = mixer.ExternalInputTrim;
			status.LowGainDb = mixer.ExternalInputEq?.LowGainDb ?? 0f;
			status.MidGainDb = mixer.ExternalInputEq?.MidGainDb ?? 0f;
			status.HighGainDb = mixer.ExternalInputEq?.HighGainDb ?? 0f;
			status.FilterKnob = mixer.ExternalInputFilter?.Knob ?? 0f;
			status.Bpm = null;
		}
		else if (IsExternalInputDeckB(id))
		{
			status.Gain = mixer.ExternalInputGain2;
			status.Trim = mixer.ExternalInputTrim2;
			status.LowGainDb = mixer.ExternalInputEq2?.LowGainDb ?? 0f;
			status.MidGainDb = mixer.ExternalInputEq2?.MidGainDb ?? 0f;
			status.HighGainDb = mixer.ExternalInputEq2?.HighGainDb ?? 0f;
			status.FilterKnob = mixer.ExternalInputFilter2?.Knob ?? 0f;
			status.Bpm = null;
		}
		return status;
	}

	private PlaylistsSnapshotMessage BuildPlaylistsSnapshot()
	{
		return new PlaylistsSnapshotMessage
		{
			Playlists = playlists.Playlists.Select((Playlist p) => new PlaylistDto
			{
				Name = p.Name,
				Tracks = p.Tracks.Select(ToTrackDto).ToList()
			}).ToList()
		};
	}

	private DeckQueuesSnapshotMessage BuildDeckQueuesSnapshot()
	{
		return new DeckQueuesSnapshotMessage
		{
			QueueA = new DeckQueueDto
			{
				Tracks = deckQueues.QueueA.Select(ToTrackDto).ToList()
			},
			QueueB = new DeckQueueDto
			{
				Tracks = deckQueues.QueueB.Select(ToTrackDto).ToList()
			}
		};
	}

	private PendingSongRequestsSnapshotMessage BuildPendingSongRequestsSnapshot()
	{
		return new PendingSongRequestsSnapshotMessage
		{
			Requests = pendingSongRequests.Select((PendingSongRequest r) => new PendingSongRequestDto
			{
				RequestId = r.RequestId,
				RequesterName = r.RequesterName,
				FileName = r.FileName,
				DurationSeconds = r.DurationSeconds,
				ReceivedAtUtc = r.ReceivedAtUtc,
				IsFromCoHost = r.IsFromCoHost
			}).ToList()
		};
	}

	private static TrackDto ToTrackDto(Track t)
	{
		return new TrackDto
		{
			Title = t.Title,
			FilePath = t.FilePath,
			DurationSeconds = t.DurationSeconds,
			Gain = t.Gain,
			Bpm = t.Bpm,
			BeatGridOffsetSeconds = t.BeatGridOffsetSeconds
		};
	}

	private SoundPadsSnapshotMessage BuildSoundPadsSnapshot()
	{
		return new SoundPadsSnapshotMessage
		{
			Pads = soundPads.Pads.Select((SoundPad p) => new SoundPadDto
			{
				Label = p.Label,
				FilePath = p.FilePath,
				Looping = p.Looping,
				LoopIntervalSeconds = p.LoopIntervalSeconds,
				Volume = p.Volume
			}).ToList()
		};
	}
}
