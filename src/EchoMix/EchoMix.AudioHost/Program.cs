using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using EchoMix.AudioHost.Audio;
using EchoMix.AudioHost.Audio.ExternalInput;
using EchoMix.AudioHost.Broadcast;
using EchoMix.AudioHost.Playlists;
using EchoMix.AudioHost.Spotify;
using EchoMix.Shared;
using NAudio.CoreAudioApi;
using NAudio.Wave;

namespace EchoMix.AudioHost;

internal static class Program
{
	private sealed class DualTextWriter(TextWriter first, TextWriter second) : TextWriter
	{
		private readonly object gate = new object();

		public override Encoding Encoding => first.Encoding;

		public override void Write(char value)
		{
			lock (gate)
			{
				first.Write(value);
				second.Write(value);
			}
		}

		public override void Write(string? value)
		{
			lock (gate)
			{
				first.Write(value);
				second.Write(value);
			}
		}

		public override void WriteLine(string? value)
		{
			string stamped = $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss.fff zzz} {value}";
			lock (gate)
			{
				first.WriteLine(stamped);
				second.WriteLine(stamped);
			}
		}
	}

	private sealed record SeedShow(string DjName, string CharacterName, string RoomCode, bool IsProximityAudio, string? ShowName, string? VenueName, string? VenueDataCenter, string? VenueWorld, string? VenueHousingArea, string? VenueWard, string? VenuePlot);

	private const long MaxLogFileBytes = 2097152L;

	private static readonly SeedShow[] SeedShowFixtures = new SeedShow[4]
	{
		new SeedShow("Nova Pulse", "Nova Stardust", "SEED1", IsProximityAudio: true, "Nova's Neon Rave", "The Ruby Bazaar", "Aether", "Cactuar", "The Lavender Beds", "5", "12"),
		new SeedShow("DJ Brimstone", "Brimstone Ashgrave", "SEED2", IsProximityAudio: false, "Brimstone's Wall of Sound", null, null, null, null, null, null),
		new SeedShow("Glitch Oracle", "Oracle Glitchfeather", "SEED3", IsProximityAudio: true, "Fractal Frequencies", "The Fractal Den", "Crystal", "Balmung", "Mist", "10", "3"),
		new SeedShow("Bassline Bandit", "Bandit Coldiron", "SEED4", IsProximityAudio: false, "Bandit's Bass Bunker", null, null, null, null, null, null)
	};

	private static async Task Main(string[] args)
	{
		if (args.Length != 0 && args[0] == "--listen-test")
		{
			await RunListenTestAsync(args);
			return;
		}
		if (args.Length != 0 && args[0] == "--spotify-test")
		{
			await RunSpotifyTestAsync();
			return;
		}
		if (args.Length != 0 && args[0] == "--input-test")
		{
			RunInputTest(args);
			return;
		}
		if (args.Length != 0 && args[0] == "--bpm-test")
		{
			RunBpmTest(args);
			return;
		}
		if (args.Length != 0 && args[0] == "--bugreport-test")
		{
			await RunBugReportTestAsync();
			return;
		}
		if (args.Length != 0 && args[0] == "--seed-shows")
		{
			await RunSeedShowsAsync();
			return;
		}
		if (args.Length == 0 || !(args[0] == "--query-shows"))
		{
			string libraryRoot = ((args.Length != 0 && !string.IsNullOrWhiteSpace(args[0])) ? args[0] : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "XIVLauncher", "pluginConfigs", "EchoMix.Plugin"));
			TryEnableFileLogging(libraryRoot);
			Console.WriteLine("[EchoMix.AudioHost] Starting...");
			int parsedOwnerProcessId;
			int? ownerProcessId = ((args.Length > 1 && int.TryParse(args[1], out parsedOwnerProcessId)) ? new int?(parsedOwnerProcessId) : ((int?)null));
			string pipeName = (ownerProcessId.HasValue ? PipeNaming.ForProcess(ownerProcessId.Value) : "EchoMixAudioHost_dev");
			MixerEngine mixer = new MixerEngine();
			mixer.Start();
			PlaylistManager playlists = new PlaylistManager(libraryRoot);
			SoundPadManager soundPads = new SoundPadManager(libraryRoot);
			DeckQueueManager deckQueues = new DeckQueueManager();
			CancellationTokenSource shutdownCts = new CancellationTokenSource();
			try
			{
				Console.CancelKeyPress += delegate(object? _, ConsoleCancelEventArgs e)
				{
					e.Cancel = true;
					shutdownCts.Cancel();
				};
				await new IpcServer(pipeName, mixer, playlists, soundPads, deckQueues, libraryRoot, ownerProcessId).RunAsync(shutdownCts.Token);
				mixer.Dispose();
				Console.WriteLine("[EchoMix.AudioHost] Stopped.");
				return;
			}
			finally
			{
				if (shutdownCts != null)
				{
					((IDisposable)shutdownCts).Dispose();
				}
			}
		}
		await RunQueryShowsAsync();
	}

	private static void TryEnableFileLogging(string libraryRoot)
	{
		try
		{
			Directory.CreateDirectory(libraryRoot);
			string text = Path.Combine(libraryRoot, "audiohost.log");
			TrimLogIfTooLarge(text);
			StreamWriter fileWriter = new StreamWriter(new FileStream(text, FileMode.Append, FileAccess.Write, FileShare.ReadWrite), Encoding.UTF8)
			{
				AutoFlush = true
			};
			Console.SetOut(new DualTextWriter(Console.Out, fileWriter));
			Console.SetError(new DualTextWriter(Console.Error, fileWriter));
			fileWriter.WriteLine();
			fileWriter.WriteLine($"===== EchoMix.AudioHost session started {DateTime.Now:yyyy-MM-dd HH:mm:ss} =====");
		}
		catch (Exception ex)
		{
			Console.WriteLine("[EchoMix.AudioHost] Couldn't set up file logging: " + ex.Message);
		}
	}

	private static void TrimLogIfTooLarge(string logPath)
	{
		if (!File.Exists(logPath) || new FileInfo(logPath).Length <= 2097152)
		{
			return;
		}
		string tail;
		using (FileStream stream = new FileStream(logPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
		{
			stream.Seek(-2097152L, SeekOrigin.End);
			using StreamReader reader = new StreamReader(stream, Encoding.UTF8);
			tail = reader.ReadToEnd();
		}
		int firstNewline = tail.IndexOf('\n');
		if (firstNewline >= 0 && firstNewline < tail.Length - 1)
		{
			tail = tail.Substring(firstNewline + 1);
		}
		File.WriteAllText(logPath, tail, Encoding.UTF8);
	}

	private static async Task RunListenTestAsync(string[] args)
	{
		if (args.Length < 2)
		{
			Console.WriteLine("Usage: EchoMix.AudioHost.exe --listen-test <roomCode> [password]");
			return;
		}
		string roomCode = args[1];
		string password = ((args.Length > 2) ? args[2] : string.Empty);
		Console.WriteLine($"[ListenTest] Connecting to relay {"relay.echoxiv.com"}:{8420}, room {roomCode}...");
		BroadcastListenClient client = new BroadcastListenClient();
		if (!(await client.ConnectAsync(roomCode, password, "ListenTest")))
		{
			Console.WriteLine("[ListenTest] Failed to join: " + client.LastError);
			return;
		}
		Console.WriteLine($"[ListenTest] Joined! DJ: \"{client.HostDjName}\", proximity mode: {client.IsProximityAudio}");
		Console.WriteLine("[ListenTest] Playing through the default output device. Press Ctrl+C to stop.");
		CancellationTokenSource shutdownCts = new CancellationTokenSource();
		try
		{
			Console.CancelKeyPress += delegate(object? _, ConsoleCancelEventArgs e)
			{
				e.Cancel = true;
				shutdownCts.Cancel();
			};
			try
			{
				while (client.IsConnected)
				{
					Console.Write($"\r[ListenTest] Connected - A: {client.NowPlayingTitleA ?? "(none)"} | B: {client.NowPlayingTitleB ?? "(none)"}          ");
					await Task.Delay(500, shutdownCts.Token);
				}
			}
			catch (OperationCanceledException)
			{
			}
			Console.WriteLine();
			if (!client.IsConnected && client.LastError != null)
			{
				Console.WriteLine("[ListenTest] Disconnected: " + client.LastError);
			}
			await client.DisposeAsync();
			Console.WriteLine("[ListenTest] Stopped.");
		}
		finally
		{
			if (shutdownCts != null)
			{
				((IDisposable)shutdownCts).Dispose();
			}
		}
	}

	private static async Task RunSeedShowsAsync()
	{
		Console.WriteLine($"[SeedShows] Registering {SeedShowFixtures.Length} fake live shows against {"relay.echoxiv.com"}:{8420}...");
		List<BroadcastHostConnection> connections = new List<BroadcastHostConnection>();
		SeedShow[] seedShowFixtures = SeedShowFixtures;
		foreach (SeedShow show in seedShowFixtures)
		{
			BroadcastHostConnection connection = new BroadcastHostConnection();
			if (await connection.StartAsync(show.RoomCode, isCoHostJoin: false, "seed", "seedhost", show.DjName, show.CharacterName, show.IsProximityAudio, 30f, isPubliclyListed: true, show.ShowName, show.VenueName, show.VenueDataCenter, show.VenueWorld, show.VenueHousingArea, show.VenueWard, show.VenuePlot))
			{
				Console.WriteLine($"[SeedShows] \"{show.DjName}\" is live - room {show.RoomCode}.");
				connections.Add(connection);
			}
			else
			{
				Console.WriteLine("[SeedShows] \"" + show.DjName + "\" failed to register.");
				await connection.DisposeAsync();
			}
		}
		if (connections.Count == 0)
		{
			Console.WriteLine("[SeedShows] Nothing registered - exiting.");
			return;
		}
		Console.WriteLine($"[SeedShows] {connections.Count} show(s) live. Press Ctrl+C to end them.");
		CancellationTokenSource shutdownCts = new CancellationTokenSource();
		try
		{
			Console.CancelKeyPress += delegate(object? _, ConsoleCancelEventArgs e)
			{
				e.Cancel = true;
				shutdownCts.Cancel();
			};
			try
			{
				await Task.Delay(-1, shutdownCts.Token);
			}
			catch (OperationCanceledException)
			{
			}
			Console.WriteLine("[SeedShows] Ending shows...");
			foreach (BroadcastHostConnection item in connections)
			{
				await item.DisposeAsync();
			}
			Console.WriteLine("[SeedShows] Stopped.");
		}
		finally
		{
			if (shutdownCts != null)
			{
				((IDisposable)shutdownCts).Dispose();
			}
		}
	}

	private static async Task RunBugReportTestAsync()
	{
		Console.WriteLine("[BugReportTest] Submitting a test report through the relay...");
		var (success, error) = await BugReportClient.SubmitAsync(new SubmitBugReportMessage
		{
			PluginVersion = "test-harness",
			DjName = "Test DJ",
			CharacterName = "Test Character",
			Description = "This is a --bugreport-test smoke test, not a real report.",
			StatusSnapshot = "Broadcasting: false\nListening: false\nSpotify Mode: false",
			LogContent = "[BugReportTest] Sample log content for the test attachment."
		});
		Console.WriteLine(success ? "[BugReportTest] Success - check the Discord channel for the test report." : ("[BugReportTest] Failed: " + error));
	}

	private static async Task RunQueryShowsAsync()
	{
		Console.WriteLine("[QueryShows] Requesting the public shows snapshot from the relay...");
		var (success, error, snapshot) = await PublicShowsClient.RequestAsync();
		if (!success || snapshot == null)
		{
			Console.WriteLine("[QueryShows] Failed: " + error);
			return;
		}
		Console.WriteLine($"[QueryShows] {snapshot.Shows.Count} show(s) listed:");
		foreach (PublicShowEntryDto show in snapshot.Shows)
		{
			Console.WriteLine($"  RoomCode={show.RoomCode} ShowName={show.ShowName} DjName={show.DjName} IsVenueShow={show.IsVenueShow} HostCharacterName='{show.HostCharacterName}' ProximityRange={show.ProximityRange} HasPassword={show.HasPassword}");
		}
	}

	private static async Task RunSpotifyTestAsync()
	{
		Console.WriteLine("[SpotifyTest] Polling Windows' System Media Transport Controls for Spotify every second. Press Ctrl+C to stop.");
		CancellationTokenSource shutdownCts = new CancellationTokenSource();
		try
		{
			Console.CancelKeyPress += delegate(object? _, ConsoleCancelEventArgs e)
			{
				e.Cancel = true;
				shutdownCts.Cancel();
			};
			SpotifyNowPlayingReader reader = new SpotifyNowPlayingReader();
			try
			{
				while (true)
				{
					SpotifyNowPlaying result = await reader.PollAsync();
					if (result == null)
					{
						Console.WriteLine("[SpotifyTest] No Spotify session found (Spotify closed, or nothing loaded).");
					}
					else
					{
						Console.WriteLine($"[SpotifyTest] \"{result.Title}\" - {result.Artist} | {result.ProgressMs / 1000.0:F1}s / {result.DurationMs / 1000.0:F1}s | playing={result.IsPlaying}");
					}
					await Task.Delay(1000, shutdownCts.Token);
				}
			}
			catch (OperationCanceledException)
			{
			}
			Console.WriteLine("[SpotifyTest] Stopped.");
		}
		finally
		{
			if (shutdownCts != null)
			{
				((IDisposable)shutdownCts).Dispose();
			}
		}
	}

	private static void RunInputTest(string[] args)
	{
		List<AudioInputDevices.Entry> devices = AudioInputDevices.List();
		if (devices.Count == 0)
		{
			Console.WriteLine("[InputTest] No Windows recording devices found.");
			return;
		}
		if (args.Length < 2 || !int.TryParse(args[1], out var index) || index < 0 || index >= devices.Count)
		{
			Console.WriteLine("[InputTest] Available recording devices:");
			for (int i = 0; i < devices.Count; i++)
			{
				Console.WriteLine($"  [{i}] {devices[i].Name}");
			}
			Console.WriteLine("Usage: EchoMix.AudioHost.exe --input-test <index>");
			return;
		}
		MMDevice device = AudioInputDevices.FindById(devices[index].Id);
		if (device == null)
		{
			Console.WriteLine("[InputTest] That device disappeared before capture could start.");
			return;
		}
		Console.WriteLine("[InputTest] Device ID: " + device.ID);
		using ExternalInputCapture capture = new ExternalInputCapture(device);
		Console.WriteLine($"[InputTest] Capturing \"{capture.DeviceName}\" ({capture.WaveFormat}). Showing peak level every 500ms. Press Ctrl+C to stop.");
		capture.Start();
		ISampleProvider sampleProvider = capture.WaveProvider.ToSampleProvider();
		float[] buffer = new float[capture.WaveFormat.SampleRate];
		CancellationTokenSource shutdownCts = new CancellationTokenSource();
		try
		{
			Console.CancelKeyPress += delegate(object? _, ConsoleCancelEventArgs e)
			{
				e.Cancel = true;
				shutdownCts.Cancel();
			};
			try
			{
				while (!shutdownCts.IsCancellationRequested)
				{
					int read = sampleProvider.Read(buffer, 0, buffer.Length);
					float peak = 0f;
					for (int i2 = 0; i2 < read; i2++)
					{
						peak = Math.Max(peak, Math.Abs(buffer[i2]));
					}
					Console.Write($"\r[InputTest] running={capture.IsRunning} peak={peak:F3} {new string('#', (int)(peak * 40f))}                    ");
					Thread.Sleep(500);
				}
			}
			catch (OperationCanceledException)
			{
			}
			Console.WriteLine();
			Console.WriteLine("[InputTest] Stopped.");
		}
		finally
		{
			if (shutdownCts != null)
			{
				((IDisposable)shutdownCts).Dispose();
			}
		}
	}

	private static void RunBpmTest(string[] args)
	{
		if (args.Length < 2)
		{
			Console.WriteLine("Usage: EchoMix.AudioHost.exe --bpm-test <filepath> [<expectedBpm>]");
			return;
		}
		string filePath = args[1];
		Console.WriteLine("[BpmTest] Analyzing " + filePath + "...");
		Stopwatch sw = Stopwatch.StartNew();
		BpmAnalysisResult result = BpmAnalyzer.Analyze(filePath);
		sw.Stop();
		float? bpm = result.Bpm;
		if (bpm.HasValue)
		{
			float bpm2 = bpm.GetValueOrDefault();
			bpm = result.BeatGridOffsetSeconds;
			object obj;
			if (bpm.HasValue)
			{
				float offset = bpm.GetValueOrDefault();
				obj = $"{offset:0.000}s";
			}
			else
			{
				obj = "unknown";
			}
			string offsetText = (string)obj;
			Console.WriteLine($"[BpmTest] Detected {bpm2:0.0} BPM, beatgrid anchor {offsetText} ({sw.ElapsedMilliseconds}ms).");
			if (args.Length > 2 && float.TryParse(args[2], out var expected))
			{
				Console.WriteLine($"[BpmTest] Expected {expected:0.0} BPM - delta {bpm2 - expected:+0.0;-0.0}.");
			}
		}
		else
		{
			Console.WriteLine($"[BpmTest] No confident BPM detected ({sw.ElapsedMilliseconds}ms).");
		}
	}
}
