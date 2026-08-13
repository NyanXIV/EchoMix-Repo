using System;
using System.IO;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using EchoMix.AudioHost.Audio;
using EchoMix.Shared;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using Newtonsoft.Json;

namespace EchoMix.AudioHost.Broadcast;

public sealed class BroadcastListenClient : IAsyncDisposable
{
	private TcpClient? tcpClient;

	private SslStream? ssl;

	private OpusDecoderStream? decoder;

	private QueueSampleProvider? playbackQueue;

	private VolumeSampleProvider? volumeStage;

	private WasapiOut? output;

	private CancellationTokenSource? cts;

	private Task? receiveLoopTask;

	private Task? reconnectLoopTask;

	private string? savedRoomCode;

	private string? savedPassword;

	private string? savedCharacterName;

	private volatile bool disposed;

	private const int MaxReconnectAttempts = 8;

	private readonly SemaphoreSlim songRequestSendLock = new SemaphoreSlim(1, 1);

	private DateTime lastSongRequestSentUtc = DateTime.MinValue;

	private static readonly TimeSpan SongRequestCooldown = TimeSpan.FromSeconds(60L);

	private const int SongRequestChunkSize = 262144;

	public bool IsConnected { get; private set; }

	public bool IsReconnecting { get; private set; }

	public string? RoomCode { get; private set; }

	public DateTime? RoomLiveSinceUtc { get; private set; }

	public string? HostDjName { get; private set; }

	public string? HostCharacterName { get; private set; }

	public bool IsProximityAudio { get; private set; }

	public float ProximityRange { get; private set; } = 30f;

	public string? NowPlayingTitleA { get; private set; }

	public double NowPlayingPositionSecondsA { get; private set; }

	public double NowPlayingDurationSecondsA { get; private set; }

	public string? NowPlayingTitleB { get; private set; }

	public double NowPlayingPositionSecondsB { get; private set; }

	public double NowPlayingDurationSecondsB { get; private set; }

	public bool IsHostSpotifyModeActive { get; private set; }

	public string? LastError { get; private set; }

	public string? LastSongRequestFeedback { get; private set; }

	public string? LatestServerNotice { get; private set; }

	public DateTime? ServerNoticeReceivedUtc { get; private set; }

	public FftAnalyzer Analyzer { get; } = new FftAnalyzer();

	public float[] SpectrumA { get; private set; } = Array.Empty<float>();

	public float[] SpectrumB { get; private set; } = Array.Empty<float>();

	public float Volume
	{
		get
		{
			return volumeStage?.Volume ?? 1f;
		}
		set
		{
			if (volumeStage != null)
			{
				volumeStage.Volume = Math.Clamp(value, 0f, 1.5f);
			}
		}
	}

	public TimeSpan SongRequestCooldownRemaining
	{
		get
		{
			TimeSpan elapsed = DateTime.UtcNow - lastSongRequestSentUtc;
			if (!(elapsed >= SongRequestCooldown))
			{
				return SongRequestCooldown - elapsed;
			}
			return TimeSpan.Zero;
		}
	}

	public async Task<string?> RequestSongAsync(string filePath, string requesterName)
	{
		if (!IsConnected || ssl == null)
		{
			return "Not connected to a show.";
		}
		if (SongRequestCooldownRemaining > TimeSpan.Zero)
		{
			return $"Wait {(int)Math.Ceiling(SongRequestCooldownRemaining.TotalSeconds)}s before requesting again.";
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
		lastSongRequestSentUtc = DateTime.UtcNow;
		LastSongRequestFeedback = null;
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
					DataBase64 = Convert.ToBase64String(chunkBytes)
				});
			}
		}
		finally
		{
			songRequestSendLock.Release();
		}
		return null;
	}

	public async Task<bool> ConnectAsync(string roomCode, string password, string characterName)
	{
		savedRoomCode = roomCode;
		savedPassword = password;
		savedCharacterName = characterName;
		if (!(await NetworkConnectAsync(roomCode, password, characterName)))
		{
			return false;
		}
		int prefillSamples = 24000;
		decoder = new OpusDecoderStream();
		playbackQueue = new QueueSampleProvider("listener playback", WaveFormat.CreateIeeeFloatWaveFormat(48000, 2), prefillSamples);
		volumeStage = new VolumeSampleProvider(playbackQueue)
		{
			Volume = 1f
		};
		output = new WasapiOut(AudioClientShareMode.Shared, 100);
		output.Init(volumeStage);
		output.Play();
		cts = new CancellationTokenSource();
		receiveLoopTask = Task.Run(() => ReceiveLoopAsync(cts.Token));
		IsConnected = true;
		return true;
	}

	private async Task<bool> NetworkConnectAsync(string roomCode, string password, string characterName)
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
			await SendControlAsync("JoinRoom", new JoinRoomMessage
			{
				RoomCode = roomCode,
				PasswordHash = PasswordHasher.Hash(password),
				CharacterName = characterName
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
			JoinAcceptedMessage accepted = envelope.ReadPayload<JoinAcceptedMessage>();
			RoomCode = roomCode;
			RoomLiveSinceUtc = accepted.RoomCreatedAtUtc;
			HostDjName = accepted.DjName;
			HostCharacterName = accepted.CharacterName;
			IsProximityAudio = accepted.IsProximityAudio;
			ProximityRange = accepted.ProximityRange;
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

	private async Task ReceiveLoopAsync(CancellationToken token)
	{
		bool suppressReconnect = false;
		try
		{
			while (!token.IsCancellationRequested)
			{
				(byte, byte[])? frame = await FrameIO.ReadFrameAsync(ssl, token);
				if (!frame.HasValue)
				{
					break;
				}
				if (frame.Value.Item1 == 1)
				{
					float[] samples = decoder.Decode(frame.Value.Item2).ToArray();
					playbackQueue.Enqueue(samples, 0, samples.Length);
					Analyzer.Feed(samples, 0, samples.Length, 2);
					continue;
				}
				RelayEnvelope envelope = JsonConvert.DeserializeObject<RelayEnvelope>(Encoding.UTF8.GetString(frame.Value.Item2));
				if (envelope != null)
				{
					switch (envelope.Type)
					{
					case "TrackInfo":
					{
						TrackInfoMessage trackInfo = envelope.ReadPayload<TrackInfoMessage>();
						NowPlayingTitleA = trackInfo.TitleA;
						NowPlayingPositionSecondsA = trackInfo.PositionSecondsA;
						NowPlayingDurationSecondsA = trackInfo.DurationSecondsA;
						NowPlayingTitleB = trackInfo.TitleB;
						NowPlayingPositionSecondsB = trackInfo.PositionSecondsB;
						NowPlayingDurationSecondsB = trackInfo.DurationSecondsB;
						IsHostSpotifyModeActive = trackInfo.IsSpotifyModeActive;
						break;
					}
					case "ProximityModeChanged":
					{
						ProximityModeChangedMessage proximityChange = envelope.ReadPayload<ProximityModeChangedMessage>();
						IsProximityAudio = proximityChange.IsProximityAudio;
						ProximityRange = proximityChange.ProximityRange;
						break;
					}
					case "SpectrumUpdate":
					{
						SpectrumUpdateMessage spectrumUpdate = envelope.ReadPayload<SpectrumUpdateMessage>();
						SpectrumA = spectrumUpdate.BandsA;
						SpectrumB = spectrumUpdate.BandsB;
						break;
					}
					case "SongRequestDeclined":
					{
						SongRequestDeclinedMessage declined = envelope.ReadPayload<SongRequestDeclinedMessage>();
						LastSongRequestFeedback = declined.Reason ?? "Your song request was declined.";
						break;
					}
					case "Bye":
						LastError = "The host ended the broadcast.";
						return;
					case "ServerNotice":
						LatestServerNotice = envelope.ReadPayload<ServerNoticeMessage>().Text;
						ServerNoticeReceivedUtc = DateTime.UtcNow;
						break;
					}
				}
			}
		}
		catch (OperationCanceledException)
		{
			suppressReconnect = true;
		}
		catch (Exception ex2)
		{
			LastError = ex2.Message;
		}
		finally
		{
			IsConnected = false;
			CleanupConnection();
			if (!suppressReconnect && !disposed)
			{
				reconnectLoopTask = Task.Run(() => ReconnectLoopAsync(token));
			}
		}
	}

	private async Task ReconnectLoopAsync(CancellationToken token)
	{
		IsReconnecting = true;
		try
		{
			for (int attempt = 1; attempt <= 8; attempt++)
			{
				int delaySeconds = Math.Min(3 + (attempt - 1) * 3, 20);
				try
				{
					await Task.Delay(TimeSpan.FromSeconds(delaySeconds), token);
				}
				catch (OperationCanceledException)
				{
					break;
				}
				if (disposed)
				{
					break;
				}
				decoder = new OpusDecoderStream();
				if (await NetworkConnectAsync(savedRoomCode, savedPassword, savedCharacterName))
				{
					if (disposed)
					{
						CleanupConnection();
						break;
					}
					IsConnected = true;
					receiveLoopTask = Task.Run(() => ReceiveLoopAsync(token));
					break;
				}
				string lastError = LastError;
				if ((lastError == "Incorrect password." || lastError == "Room is full.") ? true : false)
				{
					break;
				}
			}
		}
		finally
		{
			IsReconnecting = false;
		}
	}

	private async Task SendControlAsync<T>(string type, T payload)
	{
		if (ssl != null)
		{
			byte[] bytes = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(RelayEnvelope.For(type, payload)));
			await FrameIO.WriteFrameAsync(ssl, 0, bytes);
		}
	}

	public async ValueTask DisposeAsync()
	{
		disposed = true;
		IsConnected = false;
		IsReconnecting = false;
		cts?.Cancel();
		if (receiveLoopTask != null)
		{
			await receiveLoopTask.ContinueWith(delegate
			{
			});
		}
		if (reconnectLoopTask != null)
		{
			await reconnectLoopTask.ContinueWith(delegate
			{
			});
		}
		output?.Stop();
		output?.Dispose();
		output = null;
		CleanupConnection();
		cts?.Dispose();
	}

	private void CleanupConnection()
	{
		ssl?.Dispose();
		tcpClient?.Dispose();
		ssl = null;
		tcpClient = null;
	}
}
