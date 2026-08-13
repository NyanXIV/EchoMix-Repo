using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using EchoMix.Shared;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using Newtonsoft.Json;

namespace EchoMix.AudioHost.Broadcast;

public sealed class BroadcastHostConnection : IAsyncDisposable
{
	private sealed class SongRequestReceiveState
	{
		public Guid ListenerId;

		public string RequesterName = string.Empty;

		public string FileName = string.Empty;

		public byte[]?[] Chunks = Array.Empty<byte[]>();

		public int ReceivedCount;

		public bool IsFromCoHost;
	}

	private TcpClient? tcpClient;

	private SslStream? ssl;

	private QueueSampleProvider? feedQueue;

	private ISampleProvider? resampledSource;

	private OpusEncoderStream? encoder;

	private OpusDecoderStream? monitorDecoder;

	private QueueSampleProvider? monitorQueue;

	private VolumeSampleProvider? monitorVolumeStage;

	private CancellationTokenSource? lifetimeCts;

	private CancellationTokenSource? cts;

	private Task? sendLoopTask;

	private Task? receiveLoopTask;

	private Task? reconnectLoopTask;

	private volatile bool disposed;

	private string? savedRoomCode;

	private bool savedIsCoHostJoin;

	private string savedPassword = string.Empty;

	private string savedHostPassword = string.Empty;

	private string savedDjName = string.Empty;

	private string savedCharacterName = string.Empty;

	private bool savedIsProximityAudio;

	private float savedProximityRange;

	private bool savedIsPubliclyListed;

	private string? savedShowName;

	private string? savedVenueName;

	private string? savedVenueDataCenter;

	private string? savedVenueWorld;

	private string? savedVenueHousingArea;

	private string? savedVenueWard;

	private string? savedVenuePlot;

	private bool savedVenueIsApartment;

	private bool savedVenueSubdivision;

	private const int MaxReconnectAttempts = 8;

	private static readonly TimeSpan NetworkWriteTimeout = TimeSpan.FromSeconds(5L);

	private readonly ConcurrentDictionary<Guid, SongRequestReceiveState> songRequestReceiveStates = new ConcurrentDictionary<Guid, SongRequestReceiveState>();

	private readonly ConcurrentQueue<CompletedSongRequest> completedSongRequests = new ConcurrentQueue<CompletedSongRequest>();

	private readonly SemaphoreSlim writeLock = new SemaphoreSlim(1, 1);

	private readonly SemaphoreSlim showImageSendLock = new SemaphoreSlim(1, 1);

	private const int ShowImageChunkSize = 65536;

	private readonly SemaphoreSlim songRequestSendLock = new SemaphoreSlim(1, 1);

	private const int SongRequestChunkSize = 262144;

	public bool IsReconnecting { get; private set; }

	public bool IsLive { get; private set; }

	public string? RoomCode { get; private set; }

	public string? LastError { get; private set; }

	public DateTime? RoomLiveSinceUtc { get; private set; }

	public string? LatestServerNotice { get; private set; }

	public DateTime? ServerNoticeReceivedUtc { get; private set; }

	public IReadOnlyList<ListenerRosterEntryDto> ListenerRoster { get; private set; } = Array.Empty<ListenerRosterEntryDto>();

	public int ListenerCount => ListenerRoster.Count;

	public Guid HostId { get; private set; }

	public bool IsLead { get; private set; } = true;

	public Guid LeadHostId { get; private set; }

	public IReadOnlyList<HostRosterEntryDto> Roster { get; private set; } = Array.Empty<HostRosterEntryDto>();

	public TrackInfoMessage? LatestLeadTrackInfo { get; private set; }

	public SpectrumUpdateMessage? LatestLeadSpectrum { get; private set; }

	public DeckQueuesUpdateMessage? LatestLeadQueues { get; private set; }

	public ISampleProvider? MonitorSource => monitorVolumeStage;

	public float MonitorVolume
	{
		get
		{
			return monitorVolumeStage?.Volume ?? 1f;
		}
		set
		{
			if (monitorVolumeStage != null)
			{
				monitorVolumeStage.Volume = Math.Clamp(value, 0f, 1.5f);
			}
		}
	}

	public async Task<bool> StartAsync(string? roomCode, bool isCoHostJoin, string password, string hostPassword, string djName, string characterName, bool isProximityAudio, float proximityRange, bool isPubliclyListed = false, string? showName = null, string? venueName = null, string? venueDataCenter = null, string? venueWorld = null, string? venueHousingArea = null, string? venueWard = null, string? venuePlot = null, bool venueIsApartment = false, bool venueSubdivision = false)
	{
		savedRoomCode = roomCode;
		savedIsCoHostJoin = isCoHostJoin;
		savedPassword = password;
		savedHostPassword = hostPassword;
		savedDjName = djName;
		savedCharacterName = characterName;
		savedIsProximityAudio = isProximityAudio;
		savedProximityRange = proximityRange;
		savedIsPubliclyListed = isPubliclyListed;
		savedShowName = showName;
		savedVenueName = venueName;
		savedVenueDataCenter = venueDataCenter;
		savedVenueWorld = venueWorld;
		savedVenueHousingArea = venueHousingArea;
		savedVenueWard = venueWard;
		savedVenuePlot = venuePlot;
		savedVenueIsApartment = venueIsApartment;
		savedVenueSubdivision = venueSubdivision;
		if (!(await NetworkConnectAsync()))
		{
			return false;
		}
		WaveFormat sourceFormat = WaveFormat.CreateIeeeFloatWaveFormat(44100, 2);
		feedQueue = new QueueSampleProvider("broadcast feed", sourceFormat);
		BroadcastHostConnection broadcastHostConnection = this;
		ISampleProvider sampleProvider2;
		if (sourceFormat.SampleRate != 48000)
		{
			ISampleProvider sampleProvider = new WdlResamplingSampleProvider(feedQueue, 48000);
			sampleProvider2 = sampleProvider;
		}
		else
		{
			ISampleProvider sampleProvider = feedQueue;
			sampleProvider2 = sampleProvider;
		}
		broadcastHostConnection.resampledSource = sampleProvider2;
		encoder = new OpusEncoderStream();
		int monitorPrefillSamples = 24000;
		monitorDecoder = new OpusDecoderStream();
		monitorQueue = new QueueSampleProvider("co-host monitor", WaveFormat.CreateIeeeFloatWaveFormat(48000, 2), monitorPrefillSamples);
		ISampleProvider monitorResampled = new WdlResamplingSampleProvider(monitorQueue, 44100);
		monitorVolumeStage = new VolumeSampleProvider(monitorResampled)
		{
			Volume = 1f
		};
		lifetimeCts = new CancellationTokenSource();
		cts = CancellationTokenSource.CreateLinkedTokenSource(lifetimeCts.Token);
		sendLoopTask = Task.Run(() => SendLoopAsync(cts.Token));
		receiveLoopTask = Task.Run(() => ReceiveLoopAsync(cts.Token));
		IsLive = true;
		return true;
	}

	private async Task<bool> NetworkConnectAsync()
	{
		_ = 3;
		try
		{
			tcpClient = new TcpClient
			{
				NoDelay = true
			};
			using CancellationTokenSource connectTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(8L));
			await tcpClient.ConnectAsync("relay.echoxiv.com", 8420, connectTimeout.Token);
			ssl = new SslStream(tcpClient.GetStream(), leaveInnerStreamOpen: false, (object _, X509Certificate? cert, X509Chain? _, SslPolicyErrors _) => RelayTls.ValidatePinnedCertificate(cert));
			await ssl.AuthenticateAsClientAsync(new SslClientAuthenticationOptions
			{
				TargetHost = "relay.echoxiv.com",
				EnabledSslProtocols = SslProtocols.None
			}, connectTimeout.Token);
			await SendControlAsync("RegisterHost", new RegisterHostMessage
			{
				RoomCode = savedRoomCode,
				IsCoHostJoin = savedIsCoHostJoin,
				PasswordHash = PasswordHasher.Hash(savedPassword),
				HostPasswordHash = PasswordHasher.Hash(savedHostPassword),
				DjName = savedDjName,
				CharacterName = savedCharacterName,
				IsProximityAudio = savedIsProximityAudio,
				ProximityRange = savedProximityRange,
				SampleRate = 48000,
				IsPubliclyListed = savedIsPubliclyListed,
				ShowName = savedShowName,
				VenueName = savedVenueName,
				VenueDataCenter = savedVenueDataCenter,
				VenueWorld = savedVenueWorld,
				VenueHousingArea = savedVenueHousingArea,
				VenueWard = savedVenueWard,
				VenuePlot = savedVenuePlot,
				VenueIsApartment = savedVenueIsApartment,
				VenueSubdivision = savedVenueSubdivision
			});
			(byte, byte[])? frame = await FrameIO.ReadFrameAsync(ssl, connectTimeout.Token);
			if (!frame.HasValue || frame.Value.Item1 != 0)
			{
				throw new InvalidOperationException("Relay closed the connection before responding.");
			}
			RelayEnvelope envelope = JsonConvert.DeserializeObject<RelayEnvelope>(Encoding.UTF8.GetString(frame.Value.Item2)) ?? throw new InvalidOperationException("Relay sent an unreadable response.");
			if (envelope.Type == "JoinRejected")
			{
				LastError = envelope.ReadPayload<JoinRejectedMessage>().Reason;
				CleanupConnection();
				return false;
			}
			HostRegisteredMessage registered = envelope.ReadPayload<HostRegisteredMessage>();
			if (!registered.Accepted)
			{
				LastError = registered.RejectReason ?? "Registration rejected.";
				CleanupConnection();
				return false;
			}
			RoomCode = registered.RoomCode;
			savedRoomCode = registered.RoomCode;
			HostId = registered.HostId;
			LeadHostId = (registered.IsLead ? registered.HostId : Guid.Empty);
			IsLead = registered.IsLead;
			RoomLiveSinceUtc = registered.RoomCreatedAtUtc;
			LastError = null;
			return true;
		}
		catch (OperationCanceledException)
		{
			LastError = "Couldn't reach the relay - check your connection and try again.";
			CleanupConnection();
			return false;
		}
		catch (Exception ex2)
		{
			LastError = ex2.Message;
			CleanupConnection();
			return false;
		}
	}

	private async Task ReconnectLoopAsync()
	{
		IsReconnecting = true;
		try
		{
			if (receiveLoopTask != null)
			{
				await receiveLoopTask.ContinueWith(delegate
				{
				});
			}
			CleanupConnection();
			cts?.Dispose();
			cts = null;
			for (int attempt = 1; attempt <= 8; attempt++)
			{
				if (disposed)
				{
					return;
				}
				int delaySeconds = Math.Min(3 + (attempt - 1) * 3, 20);
				try
				{
					await Task.Delay(TimeSpan.FromSeconds(delaySeconds), lifetimeCts.Token);
				}
				catch (OperationCanceledException)
				{
					return;
				}
				if (disposed)
				{
					return;
				}
				encoder = new OpusEncoderStream();
				monitorDecoder = new OpusDecoderStream();
				if (await NetworkConnectAsync())
				{
					if (disposed)
					{
						CleanupConnection();
						return;
					}
					cts = CancellationTokenSource.CreateLinkedTokenSource(lifetimeCts.Token);
					sendLoopTask = Task.Run(() => SendLoopAsync(cts.Token));
					receiveLoopTask = Task.Run(() => ReceiveLoopAsync(cts.Token));
					IsLive = true;
					Console.WriteLine($"[EchoMix.AudioHost] Reconnected to room {RoomCode} after an unexpected drop (attempt {attempt}/{8}).");
					return;
				}
				Console.WriteLine($"[EchoMix.AudioHost] Reconnect attempt {attempt}/{8} for room {savedRoomCode} failed: {LastError}");
			}
			LastError = $"Lost connection to the relay and couldn't reconnect after {8} attempts ({LastError}) - go live again to restart your show.";
		}
		finally
		{
			IsReconnecting = false;
		}
	}

	public void Feed(float[] buffer, int offset, int count)
	{
		feedQueue?.Enqueue(buffer, offset, count);
	}

	public Task SetProximitySettingsAsync(bool isProximityAudio, float proximityRange)
	{
		if (!IsLive)
		{
			return Task.CompletedTask;
		}
		return SendControlAsync("ProximityModeChanged", new ProximityModeChangedMessage
		{
			IsProximityAudio = isProximityAudio,
			ProximityRange = proximityRange
		});
	}

	public Task SetShowNameAsync(string? showName)
	{
		if (!IsLive)
		{
			return Task.CompletedTask;
		}
		return SendControlAsync("UpdateShowName", new UpdateShowNameMessage
		{
			ShowName = showName
		});
	}

	public Task SetTrackInfoAsync(string? titleA, double positionSecondsA, double durationSecondsA, string? titleB, double positionSecondsB, double durationSecondsB, bool isSpotifyModeActive)
	{
		if (!IsLive)
		{
			return Task.CompletedTask;
		}
		return SendControlAsync("TrackInfo", new TrackInfoMessage
		{
			TitleA = titleA,
			PositionSecondsA = positionSecondsA,
			DurationSecondsA = durationSecondsA,
			TitleB = titleB,
			PositionSecondsB = positionSecondsB,
			DurationSecondsB = durationSecondsB,
			IsSpotifyModeActive = isSpotifyModeActive
		});
	}

	public Task SetSpectrumAsync(float[] bandsA, float[] bandsB)
	{
		if (!IsLive)
		{
			return Task.CompletedTask;
		}
		return SendControlAsync("SpectrumUpdate", new SpectrumUpdateMessage
		{
			BandsA = bandsA,
			BandsB = bandsB
		});
	}

	public Task SetDeckQueuesAsync(DeckQueueDto queueA, DeckQueueDto queueB)
	{
		if (!IsLive)
		{
			return Task.CompletedTask;
		}
		return SendControlAsync("DeckQueuesUpdate", new DeckQueuesUpdateMessage
		{
			QueueA = queueA,
			QueueB = queueB
		});
	}

	public async Task<string?> RequestSongAsync(string filePath, string requesterName)
	{
		if (!IsLive || ssl == null)
		{
			return "Not connected to a show.";
		}
		if (!SongRequestLimits.IsSupported(filePath))
		{
			return "Unsupported audio format.";
		}
		if (SongRequestLimits.ExceedsMaxSize(filePath))
		{
			return "File is too large (max 20 MB).";
		}
		byte[] bytes;
		try
		{
			bytes = await File.ReadAllBytesAsync(filePath);
		}
		catch (Exception ex)
		{
			return ex.Message;
		}
		Guid requestId = Guid.NewGuid();
		string fileName = Path.GetFileName(filePath);
		int totalChunks = Math.Max(1, (int)Math.Ceiling((double)bytes.Length / 262144.0));
		await songRequestSendLock.WaitAsync();
		try
		{
			for (int i = 0; i < totalChunks; i++)
			{
				int offset = i * 262144;
				int length = Math.Min(262144, bytes.Length - offset);
				byte[] chunkBytes = new byte[length];
				Array.Copy(bytes, offset, chunkBytes, 0, length);
				await SendControlAsync("SongRequestChunk", new SongRequestChunkMessage
				{
					RequestId = requestId,
					RequesterName = requesterName,
					FileName = fileName,
					ChunkIndex = i,
					TotalChunks = totalChunks,
					DataBase64 = Convert.ToBase64String(chunkBytes),
					IsFromCoHost = true
				});
			}
		}
		finally
		{
			songRequestSendLock.Release();
		}
		return null;
	}

	public async Task SendShowImageAsync(string filePath)
	{
		if (!IsLive)
		{
			return;
		}
		byte[] bytes;
		try
		{
			bytes = await File.ReadAllBytesAsync(filePath);
		}
		catch
		{
			return;
		}
		Guid requestId = Guid.NewGuid();
		int totalChunks = Math.Max(1, (int)Math.Ceiling((double)bytes.Length / 65536.0));
		await showImageSendLock.WaitAsync();
		try
		{
			for (int i = 0; i < totalChunks; i++)
			{
				int offset = i * 65536;
				int length = Math.Min(65536, bytes.Length - offset);
				byte[] chunkBytes = new byte[length];
				Array.Copy(bytes, offset, chunkBytes, 0, length);
				await SendControlAsync("ShowImageChunk", new ShowImageChunkMessage
				{
					RequestId = requestId,
					ChunkIndex = i,
					TotalChunks = totalChunks,
					DataBase64 = Convert.ToBase64String(chunkBytes)
				});
			}
		}
		finally
		{
			showImageSendLock.Release();
		}
	}

	public Task PromoteAsync(Guid targetHostId)
	{
		if (!IsLive || !IsLead)
		{
			return Task.CompletedTask;
		}
		return SendControlAsync("PromoteHost", new PromoteHostMessage
		{
			TargetHostId = targetHostId
		});
	}

	public bool TryDequeueCompletedSongRequest(out CompletedSongRequest request)
	{
		return completedSongRequests.TryDequeue(out request);
	}

	public Task DeclineSongRequestAsync(Guid requestId, Guid listenerId, string? reason, bool isFromCoHost = false)
	{
		if (!IsLive)
		{
			return Task.CompletedTask;
		}
		return SendControlAsync("SongRequestDeclined", new SongRequestDeclinedMessage
		{
			RequestId = requestId,
			ListenerId = listenerId,
			Reason = reason,
			IsFromCoHost = isFromCoHost
		});
	}

	private async Task SendLoopAsync(CancellationToken token)
	{
		float[] frameBuffer = new float[1920];
		TimeSpan frameInterval = TimeSpan.FromMilliseconds(20L);
		DateTime nextFrameDue = DateTime.UtcNow;
		try
		{
			while (!token.IsCancellationRequested)
			{
				resampledSource.Read(frameBuffer, 0, frameBuffer.Length);
				if (IsLead)
				{
					byte[] packet = encoder.Encode(frameBuffer).ToArray();
					await writeLock.WaitAsync(token);
					try
					{
						using CancellationTokenSource writeTimeoutCts = CancellationTokenSource.CreateLinkedTokenSource(token);
						writeTimeoutCts.CancelAfter(NetworkWriteTimeout);
						try
						{
							await FrameIO.WriteFrameAsync(ssl, 1, packet, writeTimeoutCts.Token);
						}
						catch (OperationCanceledException) when (!token.IsCancellationRequested)
						{
							throw new TimeoutException($"Sending audio to the relay timed out after {NetworkWriteTimeout.TotalSeconds:0}s - your connection looks stalled.");
						}
					}
					finally
					{
						writeLock.Release();
					}
				}
				nextFrameDue += frameInterval;
				TimeSpan delay = nextFrameDue - DateTime.UtcNow;
				if (delay > TimeSpan.Zero)
				{
					await Task.Delay(delay, token);
				}
				else
				{
					nextFrameDue = DateTime.UtcNow;
				}
			}
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception ex3)
		{
			LastError = ex3.Message;
		}
		finally
		{
			IsLive = false;
			if (!disposed)
			{
				cts?.Cancel();
				reconnectLoopTask = Task.Run((Func<Task?>)ReconnectLoopAsync);
			}
		}
	}

	private async Task ReceiveLoopAsync(CancellationToken token)
	{
		try
		{
			while (!token.IsCancellationRequested)
			{
				(byte, byte[])? frame = await FrameIO.ReadFrameAsync(ssl, token);
				if (!frame.HasValue)
				{
					continue;
				}
				if (frame.Value.Item1 == 1)
				{
					float[] samples = monitorDecoder.Decode(frame.Value.Item2).ToArray();
					monitorQueue.Enqueue(samples, 0, samples.Length);
					continue;
				}
				RelayEnvelope envelope = JsonConvert.DeserializeObject<RelayEnvelope>(Encoding.UTF8.GetString(frame.Value.Item2));
				if (envelope == null)
				{
					continue;
				}
				switch (envelope.Type)
				{
				case "ListenerRosterChanged":
					ListenerRoster = envelope.ReadPayload<ListenerRosterChangedMessage>().Listeners;
					break;
				case "HostRosterChanged":
				{
					HostRosterChangedMessage roster = envelope.ReadPayload<HostRosterChangedMessage>();
					Roster = roster.Hosts;
					LeadHostId = roster.LeadHostId;
					bool wasLead = IsLead;
					IsLead = roster.LeadHostId == HostId;
					if (IsLead != wasLead)
					{
						Console.WriteLine(IsLead ? $"[EchoMix.AudioHost] Now lead of room {RoomCode} ({roster.Hosts.Count} host(s))." : $"[EchoMix.AudioHost] No longer lead of room {RoomCode} - now monitoring the current lead ({roster.Hosts.Count} host(s)).");
					}
					break;
				}
				case "SongRequestChunk":
					HandleSongRequestChunk(envelope.ReadPayload<SongRequestChunkMessage>());
					break;
				case "ServerNotice":
					LatestServerNotice = envelope.ReadPayload<ServerNoticeMessage>().Text;
					ServerNoticeReceivedUtc = DateTime.UtcNow;
					break;
				case "TrackInfo":
					LatestLeadTrackInfo = envelope.ReadPayload<TrackInfoMessage>();
					break;
				case "SpectrumUpdate":
					LatestLeadSpectrum = envelope.ReadPayload<SpectrumUpdateMessage>();
					break;
				case "DeckQueuesUpdate":
					LatestLeadQueues = envelope.ReadPayload<DeckQueuesUpdateMessage>();
					break;
				}
			}
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception ex2)
		{
			LastError = ex2.Message;
		}
	}

	private void HandleSongRequestChunk(SongRequestChunkMessage chunk)
	{
		SongRequestReceiveState state = songRequestReceiveStates.GetOrAdd(chunk.RequestId, (Guid _) => new SongRequestReceiveState
		{
			ListenerId = chunk.ListenerId,
			RequesterName = chunk.RequesterName,
			FileName = chunk.FileName,
			Chunks = new byte[Math.Max(1, chunk.TotalChunks)][],
			IsFromCoHost = chunk.IsFromCoHost
		});
		if (chunk.ChunkIndex < 0 || chunk.ChunkIndex >= state.Chunks.Length || state.Chunks[chunk.ChunkIndex] != null)
		{
			return;
		}
		state.Chunks[chunk.ChunkIndex] = Convert.FromBase64String(chunk.DataBase64);
		state.ReceivedCount++;
		if (state.ReceivedCount >= state.Chunks.Length)
		{
			songRequestReceiveStates.TryRemove(chunk.RequestId, out SongRequestReceiveState _);
			byte[] fileBytes = new byte[state.Chunks.Sum((byte[] c) => c.Length)];
			int offset = 0;
			byte[][] chunks = state.Chunks;
			foreach (byte[] part in chunks)
			{
				Buffer.BlockCopy(part, 0, fileBytes, offset, part.Length);
				offset += part.Length;
			}
			completedSongRequests.Enqueue(new CompletedSongRequest
			{
				RequestId = chunk.RequestId,
				ListenerId = state.ListenerId,
				RequesterName = state.RequesterName,
				FileName = state.FileName,
				FileBytes = fileBytes,
				IsFromCoHost = state.IsFromCoHost
			});
		}
	}

	private async Task SendControlAsync<T>(string type, T payload)
	{
		if (ssl == null)
		{
			return;
		}
		try
		{
			byte[] bytes = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(RelayEnvelope.For(type, payload)));
			await writeLock.WaitAsync();
			try
			{
				await FrameIO.WriteFrameAsync(ssl, 0, bytes);
			}
			finally
			{
				writeLock.Release();
			}
		}
		catch (Exception ex)
		{
			LastError = ex.Message;
		}
	}

	public async ValueTask DisposeAsync()
	{
		disposed = true;
		IsLive = false;
		IsReconnecting = false;
		lifetimeCts?.Cancel();
		cts?.Cancel();
		if (reconnectLoopTask != null)
		{
			await reconnectLoopTask.ContinueWith(delegate
			{
			});
		}
		if (sendLoopTask != null)
		{
			await sendLoopTask.ContinueWith(delegate
			{
			});
		}
		if (receiveLoopTask != null)
		{
			await receiveLoopTask.ContinueWith(delegate
			{
			});
		}
		if (ssl != null)
		{
			try
			{
				await SendControlAsync("Bye", new object());
			}
			catch
			{
			}
		}
		CleanupConnection();
		cts?.Dispose();
		lifetimeCts?.Dispose();
		writeLock.Dispose();
	}

	private void CleanupConnection()
	{
		ssl?.Dispose();
		tcpClient?.Dispose();
		ssl = null;
		tcpClient = null;
	}
}
