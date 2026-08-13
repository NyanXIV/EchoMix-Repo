using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Pipes;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using EchoMix.Shared;
using Newtonsoft.Json;

namespace EchoMix.Plugin.Ipc;

public sealed class AudioHostClient : IDisposable
{
	private static readonly string PipeName = PipeNaming.ForProcess(Environment.ProcessId);

	private readonly object cacheGate = new object();

	private readonly object writeGate = new object();

	private NamedPipeClientStream? pipe;

	private StreamWriter? writer;

	private CancellationTokenSource? readCts;

	private MixerStatusMessage latestStatus = new MixerStatusMessage();

	private float[] latestSpectrumA = Array.Empty<float>();

	private float[] latestSpectrumB = Array.Empty<float>();

	private float[] latestListenSpectrum = Array.Empty<float>();

	private float[] latestListenSpectrumA = Array.Empty<float>();

	private float[] latestListenSpectrumB = Array.Empty<float>();

	private List<PlaylistDto> latestPlaylists = new List<PlaylistDto>();

	private List<SoundPadDto> latestSoundPads = new List<SoundPadDto>();

	private DeckQueuesSnapshotMessage latestDeckQueues = new DeckQueuesSnapshotMessage();

	private List<AudioInputDeviceDto> latestAudioInputDevices = new List<AudioInputDeviceDto>();

	private List<CapturableProcessDto> latestCapturableProcesses = new List<CapturableProcessDto>();

	private List<PendingSongRequestDto> latestPendingSongRequests = new List<PendingSongRequestDto>();

	private BugReportResultMessage? latestBugReportResult;

	private PublicShowsSnapshotMessage? latestPublicShows;

	private ReportShowResultMessage? latestReportShowResult;

	private DjProfilesSnapshotMessage? latestDjProfiles;

	private DjProfileDetailSnapshotMessage? latestDjProfileDetail;

	private DjProfileSaveResultMessage? latestDjProfileSaveResult;

	private DjProfileDeleteResultMessage? latestDjProfileDeleteResult;

	private DjProfileReportAckMessage? latestDjProfileReportResult;

	private DjProfileImageAckMessage? latestDjProfileImageResult;

	private DjProfileLikeResultMessage? latestDjProfileLikeResult;

	private DjProfileFollowResultMessage? latestDjProfileFollowResult;

	private FollowedDjWentLiveMessage? latestFollowedDjWentLive;

	public bool IsConnected => pipe?.IsConnected ?? false;

	public MixerStatusMessage LatestStatus
	{
		get
		{
			lock (cacheGate)
			{
				return latestStatus;
			}
		}
	}

	public float[] LatestSpectrumA
	{
		get
		{
			lock (cacheGate)
			{
				return latestSpectrumA;
			}
		}
	}

	public float[] LatestSpectrumB
	{
		get
		{
			lock (cacheGate)
			{
				return latestSpectrumB;
			}
		}
	}

	public float[] LatestListenSpectrum
	{
		get
		{
			lock (cacheGate)
			{
				return latestListenSpectrum;
			}
		}
	}

	public float[] LatestListenSpectrumA
	{
		get
		{
			lock (cacheGate)
			{
				return latestListenSpectrumA;
			}
		}
	}

	public float[] LatestListenSpectrumB
	{
		get
		{
			lock (cacheGate)
			{
				return latestListenSpectrumB;
			}
		}
	}

	public IReadOnlyList<PlaylistDto> LatestPlaylists
	{
		get
		{
			lock (cacheGate)
			{
				return latestPlaylists;
			}
		}
	}

	public IReadOnlyList<SoundPadDto> LatestSoundPads
	{
		get
		{
			lock (cacheGate)
			{
				return latestSoundPads;
			}
		}
	}

	public DeckQueuesSnapshotMessage LatestDeckQueues
	{
		get
		{
			lock (cacheGate)
			{
				return latestDeckQueues;
			}
		}
	}

	public IReadOnlyList<AudioInputDeviceDto> LatestAudioInputDevices
	{
		get
		{
			lock (cacheGate)
			{
				return latestAudioInputDevices;
			}
		}
	}

	public IReadOnlyList<CapturableProcessDto> LatestCapturableProcesses
	{
		get
		{
			lock (cacheGate)
			{
				return latestCapturableProcesses;
			}
		}
	}

	public IReadOnlyList<PendingSongRequestDto> LatestPendingSongRequests
	{
		get
		{
			lock (cacheGate)
			{
				return latestPendingSongRequests;
			}
		}
	}

	public PublicShowsSnapshotMessage? LatestPublicShows
	{
		get
		{
			lock (cacheGate)
			{
				return latestPublicShows;
			}
		}
	}

	public DjProfilesSnapshotMessage? LatestDjProfiles
	{
		get
		{
			lock (cacheGate)
			{
				return latestDjProfiles;
			}
		}
	}

	public DjProfileDetailSnapshotMessage? LatestDjProfileDetail
	{
		get
		{
			lock (cacheGate)
			{
				return latestDjProfileDetail;
			}
		}
	}

	public BugReportResultMessage? ConsumeBugReportResult()
	{
		lock (cacheGate)
		{
			BugReportResultMessage? result = latestBugReportResult;
			latestBugReportResult = null;
			return result;
		}
	}

	public ReportShowResultMessage? ConsumeReportShowResult()
	{
		lock (cacheGate)
		{
			ReportShowResultMessage? result = latestReportShowResult;
			latestReportShowResult = null;
			return result;
		}
	}

	public DjProfileSaveResultMessage? ConsumeDjProfileSaveResult()
	{
		lock (cacheGate)
		{
			DjProfileSaveResultMessage? result = latestDjProfileSaveResult;
			latestDjProfileSaveResult = null;
			return result;
		}
	}

	public DjProfileDeleteResultMessage? ConsumeDjProfileDeleteResult()
	{
		lock (cacheGate)
		{
			DjProfileDeleteResultMessage? result = latestDjProfileDeleteResult;
			latestDjProfileDeleteResult = null;
			return result;
		}
	}

	public DjProfileReportAckMessage? ConsumeDjProfileReportResult()
	{
		lock (cacheGate)
		{
			DjProfileReportAckMessage? result = latestDjProfileReportResult;
			latestDjProfileReportResult = null;
			return result;
		}
	}

	public DjProfileImageAckMessage? ConsumeDjProfileImageResult()
	{
		lock (cacheGate)
		{
			DjProfileImageAckMessage? result = latestDjProfileImageResult;
			latestDjProfileImageResult = null;
			return result;
		}
	}

	public DjProfileLikeResultMessage? ConsumeDjProfileLikeResult()
	{
		lock (cacheGate)
		{
			DjProfileLikeResultMessage? result = latestDjProfileLikeResult;
			latestDjProfileLikeResult = null;
			return result;
		}
	}

	public DjProfileFollowResultMessage? ConsumeDjProfileFollowResult()
	{
		lock (cacheGate)
		{
			DjProfileFollowResultMessage? result = latestDjProfileFollowResult;
			latestDjProfileFollowResult = null;
			return result;
		}
	}

	public FollowedDjWentLiveMessage? ConsumeFollowedDjWentLive()
	{
		lock (cacheGate)
		{
			FollowedDjWentLiveMessage? result = latestFollowedDjWentLive;
			latestFollowedDjWentLive = null;
			return result;
		}
	}

	public async Task<bool> TryConnectAsync(TimeSpan timeout)
	{
		if (IsConnected)
		{
			return true;
		}
		CleanupConnection();
		NamedPipeClientStream client = new NamedPipeClientStream(".", PipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
		try
		{
			using CancellationTokenSource timeoutCts = new CancellationTokenSource(timeout);
			await client.ConnectAsync(timeoutCts.Token);
		}
		catch (Exception)
		{
			client.Dispose();
			return false;
		}
		pipe = client;
		writer = new StreamWriter(client, Encoding.UTF8)
		{
			AutoFlush = true,
			NewLine = "\n"
		};
		readCts = new CancellationTokenSource();
		Task.Run(() => ReadLoop(client, readCts.Token));
		Send("RequestPlaylists", new object());
		Send("RequestSoundPads", new object());
		Send("RequestAudioInputDevices", new object());
		return true;
	}

	private async Task ReadLoop(NamedPipeClientStream client, CancellationToken token)
	{
		try
		{
			using StreamReader reader = new StreamReader(client, Encoding.UTF8, detectEncodingFromByteOrderMarks: false, 4096, leaveOpen: true);
			while (client.IsConnected && !token.IsCancellationRequested)
			{
				string line = await reader.ReadLineAsync(token);
				if (line != null)
				{
					Handle(line);
					continue;
				}
				break;
			}
		}
		catch (Exception)
		{
		}
	}

	private void Handle(string json)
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
		string type = envelope.Type;
		if (type == null)
		{
			return;
		}
		switch (type.Length)
		{
		case 17:
			switch (type[0])
			{
			case 'P':
				if (!(type == "PlaylistsSnapshot"))
				{
					break;
				}
				lock (cacheGate)
				{
					latestPlaylists = envelope.ReadPayload<PlaylistsSnapshotMessage>().Playlists;
					break;
				}
			case 'S':
				if (!(type == "SoundPadsSnapshot"))
				{
					break;
				}
				lock (cacheGate)
				{
					latestSoundPads = envelope.ReadPayload<SoundPadsSnapshotMessage>().Pads;
					break;
				}
			}
			break;
		case 18:
			switch (type[1])
			{
			case 'e':
				if (!(type == "DeckQueuesSnapshot"))
				{
					break;
				}
				lock (cacheGate)
				{
					latestDeckQueues = envelope.ReadPayload<DeckQueuesSnapshotMessage>();
					break;
				}
			case 'j':
				if (!(type == "DjProfilesSnapshot"))
				{
					break;
				}
				lock (cacheGate)
				{
					latestDjProfiles = envelope.ReadPayload<DjProfilesSnapshotMessage>();
					break;
				}
			case 'o':
				if (!(type == "FollowedDjWentLive"))
				{
					break;
				}
				lock (cacheGate)
				{
					latestFollowedDjWentLive = envelope.ReadPayload<FollowedDjWentLiveMessage>();
					break;
				}
			}
			break;
		case 27:
			switch (type[0])
			{
			case 'C':
				if (!(type == "CapturableProcessesSnapshot"))
				{
					break;
				}
				lock (cacheGate)
				{
					latestCapturableProcesses = envelope.ReadPayload<CapturableProcessesSnapshotMessage>().Processes;
					break;
				}
			case 'P':
				if (!(type == "PendingSongRequestsSnapshot"))
				{
					break;
				}
				lock (cacheGate)
				{
					latestPendingSongRequests = envelope.ReadPayload<PendingSongRequestsSnapshotMessage>().Requests;
					break;
				}
			}
			break;
		case 19:
			switch (type[9])
			{
			case 'w':
				if (!(type == "PublicShowsSnapshot"))
				{
					break;
				}
				lock (cacheGate)
				{
					latestPublicShows = envelope.ReadPayload<PublicShowsSnapshotMessage>();
					break;
				}
			case 'S':
				if (!(type == "DjProfileSaveResult"))
				{
					break;
				}
				lock (cacheGate)
				{
					latestDjProfileSaveResult = envelope.ReadPayload<DjProfileSaveResultMessage>();
					break;
				}
			case 'L':
				if (!(type == "DjProfileLikeResult"))
				{
					break;
				}
				lock (cacheGate)
				{
					latestDjProfileLikeResult = envelope.ReadPayload<DjProfileLikeResultMessage>();
					break;
				}
			}
			break;
		case 21:
			switch (type[9])
			{
			case 'D':
				if (!(type == "DjProfileDeleteResult"))
				{
					break;
				}
				lock (cacheGate)
				{
					latestDjProfileDeleteResult = envelope.ReadPayload<DjProfileDeleteResultMessage>();
					break;
				}
			case 'R':
				if (!(type == "DjProfileReportResult"))
				{
					break;
				}
				lock (cacheGate)
				{
					latestDjProfileReportResult = envelope.ReadPayload<DjProfileReportAckMessage>();
					break;
				}
			case 'F':
				if (!(type == "DjProfileFollowResult"))
				{
					break;
				}
				lock (cacheGate)
				{
					latestDjProfileFollowResult = envelope.ReadPayload<DjProfileFollowResultMessage>();
					break;
				}
			}
			break;
		case 11:
			if (!(type == "MixerStatus"))
			{
				break;
			}
			lock (cacheGate)
			{
				latestStatus = envelope.ReadPayload<MixerStatusMessage>();
				break;
			}
		case 8:
		{
			if (!(type == "Spectrum"))
			{
				break;
			}
			SpectrumMessage spectrum = envelope.ReadPayload<SpectrumMessage>();
			lock (cacheGate)
			{
				if (spectrum.Deck == DeckId.A)
				{
					latestSpectrumA = spectrum.Bands;
				}
				else
				{
					latestSpectrumB = spectrum.Bands;
				}
				break;
			}
		}
		case 14:
		{
			if (!(type == "ListenSpectrum"))
			{
				break;
			}
			ListenSpectrumMessage listenSpectrum = envelope.ReadPayload<ListenSpectrumMessage>();
			lock (cacheGate)
			{
				latestListenSpectrum = listenSpectrum.Bands;
				latestListenSpectrumA = listenSpectrum.BandsA;
				latestListenSpectrumB = listenSpectrum.BandsB;
				break;
			}
		}
		case 25:
			if (!(type == "AudioInputDevicesSnapshot"))
			{
				break;
			}
			lock (cacheGate)
			{
				latestAudioInputDevices = envelope.ReadPayload<AudioInputDevicesSnapshotMessage>().Devices;
				break;
			}
		case 15:
			if (!(type == "BugReportResult"))
			{
				break;
			}
			lock (cacheGate)
			{
				latestBugReportResult = envelope.ReadPayload<BugReportResultMessage>();
				break;
			}
		case 16:
			if (!(type == "ReportShowResult"))
			{
				break;
			}
			lock (cacheGate)
			{
				latestReportShowResult = envelope.ReadPayload<ReportShowResultMessage>();
				break;
			}
		case 23:
			if (!(type == "DjProfileDetailSnapshot"))
			{
				break;
			}
			lock (cacheGate)
			{
				latestDjProfileDetail = envelope.ReadPayload<DjProfileDetailSnapshotMessage>();
				break;
			}
		case 20:
			if (!(type == "DjProfileImageResult"))
			{
				break;
			}
			lock (cacheGate)
			{
				latestDjProfileImageResult = envelope.ReadPayload<DjProfileImageAckMessage>();
				break;
			}
		case 9:
		case 10:
		case 12:
		case 13:
		case 22:
		case 24:
		case 26:
			break;
		}
	}

	public void Send<T>(string type, T payload)
	{
		if (writer == null)
		{
			return;
		}
		try
		{
			lock (writeGate)
			{
				writer.WriteLine(JsonConvert.SerializeObject((object)IpcEnvelope.For(type, payload)));
			}
		}
		catch (Exception)
		{
		}
	}

	private void CleanupConnection()
	{
		readCts?.Cancel();
		writer?.Dispose();
		pipe?.Dispose();
		writer = null;
		pipe = null;
		readCts = null;
	}

	public void Dispose()
	{
		CleanupConnection();
	}
}
