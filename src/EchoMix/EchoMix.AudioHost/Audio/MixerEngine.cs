using System;
using System.Threading;
using System.Threading.Tasks;
using EchoMix.AudioHost.Audio.Effects;
using EchoMix.AudioHost.Audio.ExternalInput;
using EchoMix.AudioHost.Audio.Spotify;
using EchoMix.AudioHost.Broadcast;
using EchoMix.Shared;
using NAudio.CoreAudioApi;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace EchoMix.AudioHost.Audio;

public sealed class MixerEngine : IDisposable
{
	private readonly TapSampleProvider tapA;

	private readonly TapSampleProvider tapB;

	private readonly CrossfadeSampleProvider crossfade;

	private readonly SourceSwitchSampleProvider modeSwitch;

	private readonly SoundEffectMixer soundEffects;

	private readonly VolumeSampleProvider masterVolume;

	private readonly BroadcastTapSampleProvider broadcastTap;

	private readonly SmoothedVolumeSampleProvider monitorMainVolume;

	private readonly MixingSampleProvider monitorMixer;

	private readonly MuteGateSampleProvider outputGate;

	private ISampleProvider? attachedMonitorSource;

	private SmoothedVolumeSampleProvider? attachedPreviewSource;

	private EventHandler<SampleProviderEventArgs>? previewEndedHandler;

	private WaveStream? previewReader;

	private WasapiOut? output;

	private MMDeviceEnumerator? deviceEnumerator;

	private MMDevice? device;

	private SimpleAudioVolume? sessionVolume;

	private Timer? sessionMuteDelayTimer;

	private ProcessLoopbackCapture? spotifyCapture;

	private SmoothedVolumeSampleProvider? spotifyTrimStage;

	private EqSampleProvider? spotifyEq;

	private FilterSampleProvider? spotifyFilterStage;

	private SmoothedVolumeSampleProvider? spotifyGainStage;

	private readonly object externalInputStopGate = new object();

	private IExternalAudioSource? externalInputCapture;

	private SmoothedVolumeSampleProvider? externalInputTrimStage;

	private EqSampleProvider? externalInputEq;

	private FilterSampleProvider? externalInputFilterStage;

	private SmoothedVolumeSampleProvider? externalInputGainStage;

	private ExternalInputCapture? externalInputCapture2;

	private SmoothedVolumeSampleProvider? externalInputTrimStage2;

	private EqSampleProvider? externalInputEq2;

	private FilterSampleProvider? externalInputFilterStage2;

	private SmoothedVolumeSampleProvider? externalInputGainStage2;

	private const int WasapiBufferMs = 100;

	private const int FadeOutMs = 120;

	private const int SessionMuteDelayMs = 260;

	private string? lastPhaseSnapSlaveFilePath;

	private string? lastPhaseSnapMasterFilePath;

	private float previewDampenVolume = 0.5f;

	private float previewVolume = 0.6f;

	private bool autoDjFading;

	private float autoDjFadeElapsed;

	private float autoDjFadeStartPosition;

	private float autoDjFadeTargetPosition;

	public DeckEngine DeckA { get; } = new DeckEngine();

	public DeckEngine DeckB { get; } = new DeckEngine();

	public FftAnalyzer AnalyzerA { get; } = new FftAnalyzer();

	public FftAnalyzer AnalyzerB { get; } = new FftAnalyzer();

	public bool SyncEnabledA { get; private set; }

	public bool SyncEnabledB { get; private set; }

	public float PeakA => tapA.Peak;

	public float PeakB => tapB.Peak;

	public BroadcastHostConnection? BroadcastConnection
	{
		get
		{
			return broadcastTap.Broadcast;
		}
		set
		{
			broadcastTap.Broadcast = value;
		}
	}

	public float PreviewDampenVolume
	{
		get
		{
			return previewDampenVolume;
		}
		set
		{
			previewDampenVolume = Math.Clamp(value, 0f, 1f);
			if (attachedPreviewSource != null)
			{
				monitorMainVolume.Volume = previewDampenVolume;
			}
		}
	}

	public float PreviewVolume
	{
		get
		{
			return previewVolume;
		}
		set
		{
			previewVolume = Math.Clamp(value, 0f, 1.5f);
			if (attachedPreviewSource != null)
			{
				attachedPreviewSource.Volume = previewVolume;
			}
		}
	}

	public string? PreviewingFilePath { get; private set; }

	public float CrossfaderPosition
	{
		get
		{
			return crossfade.Position;
		}
		set
		{
			crossfade.Position = value;
		}
	}

	public CrossfaderCurve? CrossfaderCurve
	{
		get
		{
			return crossfade.Curve;
		}
		set
		{
			crossfade.Curve = value;
		}
	}

	public bool AutoDjEnabled { get; set; }

	public float AutoDjFadeSeconds { get; set; } = 6f;

	public float MasterVolume
	{
		get
		{
			return masterVolume.Volume;
		}
		set
		{
			masterVolume.Volume = Math.Clamp(value, 0f, 2f);
		}
	}

	public bool OutputMuted
	{
		get
		{
			return outputGate.Muted;
		}
		set
		{
			outputGate.Muted = value;
			EnsureSessionVolumeControl();
			sessionMuteDelayTimer?.Dispose();
			sessionMuteDelayTimer = null;
			if (value)
			{
				sessionMuteDelayTimer = new Timer(delegate
				{
					if (sessionVolume != null)
					{
						sessionVolume.Mute = true;
					}
				}, null, 260, -1);
			}
			else if (sessionVolume != null)
			{
				sessionVolume.Mute = false;
			}
		}
	}

	public float OutputPeak => outputGate.LastPeak;

	public bool IsSpotifyModeActive => modeSwitch.UseSecondary;

	public bool IsSpotifyCaptureAlive => spotifyCapture?.IsRunning ?? true;

	public string? SpotifyModeError { get; private set; }

	public float SpotifyGain
	{
		get
		{
			return spotifyGainStage?.Volume ?? 1f;
		}
		set
		{
			if (spotifyGainStage != null)
			{
				spotifyGainStage.Volume = Math.Clamp(value, 0f, 2f);
			}
		}
	}

	public float SpotifyTrim
	{
		get
		{
			return spotifyTrimStage?.Volume ?? 1f;
		}
		set
		{
			if (spotifyTrimStage != null)
			{
				spotifyTrimStage.Volume = Math.Clamp(value, 0f, 2f);
			}
		}
	}

	public EqSampleProvider? SpotifyEq => spotifyEq;

	public FilterSampleProvider? SpotifyFilter => spotifyFilterStage;

	public bool IsExternalInputModeActive => externalInputCapture != null;

	public bool IsExternalInput2Active => externalInputCapture2 != null;

	public bool IsExternalInputCaptureAlive
	{
		get
		{
			IExternalAudioSource? externalAudioSource = externalInputCapture;
			if (externalAudioSource == null || externalAudioSource.IsAlive)
			{
				return externalInputCapture2?.IsAlive ?? true;
			}
			return false;
		}
	}

	public string? ExternalInputModeError { get; private set; }

	public string? ExternalInputDeviceName => externalInputCapture?.SourceName;

	public string? ExternalInputDeviceName2 => externalInputCapture2?.DeviceName;

	public float ExternalInputGain
	{
		get
		{
			return externalInputGainStage?.Volume ?? 1f;
		}
		set
		{
			if (externalInputGainStage != null)
			{
				externalInputGainStage.Volume = Math.Clamp(value, 0f, 2f);
			}
		}
	}

	public float ExternalInputTrim
	{
		get
		{
			return externalInputTrimStage?.Volume ?? 1f;
		}
		set
		{
			if (externalInputTrimStage != null)
			{
				externalInputTrimStage.Volume = Math.Clamp(value, 0f, 2f);
			}
		}
	}

	public EqSampleProvider? ExternalInputEq => externalInputEq;

	public FilterSampleProvider? ExternalInputFilter => externalInputFilterStage;

	public float ExternalInputGain2
	{
		get
		{
			return externalInputGainStage2?.Volume ?? 1f;
		}
		set
		{
			if (externalInputGainStage2 != null)
			{
				externalInputGainStage2.Volume = Math.Clamp(value, 0f, 2f);
			}
		}
	}

	public float ExternalInputTrim2
	{
		get
		{
			return externalInputTrimStage2?.Volume ?? 1f;
		}
		set
		{
			if (externalInputTrimStage2 != null)
			{
				externalInputTrimStage2.Volume = Math.Clamp(value, 0f, 2f);
			}
		}
	}

	public EqSampleProvider? ExternalInputEq2 => externalInputEq2;

	public FilterSampleProvider? ExternalInputFilter2 => externalInputFilterStage2;

	public MixerEngine()
	{
		tapA = new TapSampleProvider(DeckA, AnalyzerA);
		tapB = new TapSampleProvider(DeckB, AnalyzerB);
		crossfade = new CrossfadeSampleProvider(tapA, tapB);
		modeSwitch = new SourceSwitchSampleProvider(crossfade);
		soundEffects = new SoundEffectMixer(modeSwitch);
		masterVolume = new VolumeSampleProvider(soundEffects)
		{
			Volume = 1f
		};
		broadcastTap = new BroadcastTapSampleProvider(masterVolume);
		monitorMainVolume = new SmoothedVolumeSampleProvider(broadcastTap)
		{
			Volume = 1f
		};
		monitorMixer = new MixingSampleProvider(broadcastTap.WaveFormat)
		{
			ReadFully = true
		};
		monitorMixer.AddMixerInput(monitorMainVolume);
		outputGate = new MuteGateSampleProvider(monitorMixer);
	}

	public void PlaySoundEffect(string filePath, float volume = 1f)
	{
		soundEffects.Play(filePath, volume);
	}

	public void SetDeckSync(DeckId deck, bool enabled)
	{
		if (deck == DeckId.A)
		{
			if (enabled && SyncEnabledB)
			{
				SetDeckSync(DeckId.B, enabled: false);
			}
			SyncEnabledA = enabled;
			if (!enabled)
			{
				DeckA.TempoRatio = 1f;
			}
		}
		else
		{
			if (enabled && SyncEnabledA)
			{
				SetDeckSync(DeckId.A, enabled: false);
			}
			SyncEnabledB = enabled;
			if (!enabled)
			{
				DeckB.TempoRatio = 1f;
			}
		}
		RecomputeSyncRatios();
	}

	public void SetDeckTempo(DeckId deck, float ratio)
	{
		if (deck == DeckId.A)
		{
			SyncEnabledA = false;
			DeckA.TempoRatio = ratio;
		}
		else
		{
			SyncEnabledB = false;
			DeckB.TempoRatio = ratio;
		}
	}

	public void RecomputeSyncRatios()
	{
		if (SyncEnabledA)
		{
			DeckA.TempoRatio = ComputeSyncRatio(DeckB.EffectiveBpm, DeckA.LoadedTrackBpm);
			MaybeSnapPhaseOnTrackChange(DeckA, DeckB);
		}
		else if (SyncEnabledB)
		{
			DeckB.TempoRatio = ComputeSyncRatio(DeckA.EffectiveBpm, DeckB.LoadedTrackBpm);
			MaybeSnapPhaseOnTrackChange(DeckB, DeckA);
		}
		else
		{
			lastPhaseSnapSlaveFilePath = null;
			lastPhaseSnapMasterFilePath = null;
		}
	}

	private static float ComputeSyncRatio(float? masterBpm, float? slaveBpm)
	{
		if (!masterBpm.HasValue || !(masterBpm.GetValueOrDefault() > 0f) || !slaveBpm.HasValue || !(slaveBpm.GetValueOrDefault() > 0f))
		{
			return 1f;
		}
		float ratio;
		for (ratio = masterBpm.Value / slaveBpm.Value; ratio < 0.6f; ratio *= 2f)
		{
		}
		while (ratio > 1.6f)
		{
			ratio /= 2f;
		}
		return ratio;
	}

	private void MaybeSnapPhaseOnTrackChange(DeckEngine slaveDeck, DeckEngine masterDeck)
	{
		if ((!(slaveDeck.LoadedTrackFilePath == lastPhaseSnapSlaveFilePath) || !(masterDeck.LoadedTrackFilePath == lastPhaseSnapMasterFilePath)) && SnapPhase(slaveDeck, masterDeck))
		{
			lastPhaseSnapSlaveFilePath = slaveDeck.LoadedTrackFilePath;
			lastPhaseSnapMasterFilePath = masterDeck.LoadedTrackFilePath;
		}
	}

	private static bool SnapPhase(DeckEngine slaveDeck, DeckEngine masterDeck)
	{
		float? loadedTrackBpm = slaveDeck.LoadedTrackBpm;
		if (loadedTrackBpm.HasValue && loadedTrackBpm.GetValueOrDefault() > 0f)
		{
			loadedTrackBpm = masterDeck.LoadedTrackBpm;
			if (loadedTrackBpm.HasValue && loadedTrackBpm.GetValueOrDefault() > 0f)
			{
				float rawRatio = masterDeck.LoadedTrackBpm.Value / slaveDeck.LoadedTrackBpm.Value;
				if (rawRatio < 0.6f || rawRatio > 1.6f)
				{
					return false;
				}
				loadedTrackBpm = slaveDeck.CurrentBeatPhase01;
				if (loadedTrackBpm.HasValue)
				{
					float slavePhase = loadedTrackBpm.GetValueOrDefault();
					loadedTrackBpm = masterDeck.CurrentBeatPhase01;
					if (loadedTrackBpm.HasValue)
					{
						float masterPhase = loadedTrackBpm.GetValueOrDefault();
						double beatInterval = 60.0 / (double)slaveDeck.LoadedTrackBpm.Value;
						float phaseDelta = masterPhase - slavePhase;
						if (phaseDelta > 0.5f)
						{
							phaseDelta -= 1f;
						}
						else if (phaseDelta < -0.5f)
						{
							phaseDelta += 1f;
						}
						slaveDeck.Position += TimeSpan.FromSeconds((double)phaseDelta * beatInterval);
						return true;
					}
				}
				return false;
			}
		}
		return false;
	}

	public void AttachMonitorSource(ISampleProvider? source)
	{
		if (attachedMonitorSource != null)
		{
			monitorMixer.RemoveMixerInput(attachedMonitorSource);
		}
		attachedMonitorSource = source;
		if (source != null)
		{
			monitorMixer.AddMixerInput(source);
		}
	}

	public void StartPreview(string filePath)
	{
		StopPreview();
		WaveStream reader;
		try
		{
			reader = AudioReaderFactory.Open(filePath);
		}
		catch
		{
			return;
		}
		ISampleProvider src = reader.ToSampleProvider();
		if (src.WaveFormat.Channels == 1)
		{
			src = new MonoToStereoSampleProvider(src);
		}
		if (src.WaveFormat.SampleRate != 44100)
		{
			src = new WdlResamplingSampleProvider(src, 44100);
		}
		SmoothedVolumeSampleProvider previewStage = new SmoothedVolumeSampleProvider(src, 0f)
		{
			Volume = previewVolume
		};
		previewReader = reader;
		attachedPreviewSource = previewStage;
		PreviewingFilePath = filePath;
		monitorMainVolume.Volume = previewDampenVolume;
		previewEndedHandler = delegate(object? _, SampleProviderEventArgs e)
		{
			if (e.SampleProvider == previewStage)
			{
				FinishPreview(alreadyRemovedFromMixer: true);
			}
		};
		monitorMixer.MixerInputEnded += previewEndedHandler;
		monitorMixer.AddMixerInput(previewStage);
	}

	public void StopPreview()
	{
		FinishPreview(alreadyRemovedFromMixer: false);
	}

	private void FinishPreview(bool alreadyRemovedFromMixer)
	{
		if (attachedPreviewSource != null)
		{
			if (previewEndedHandler != null)
			{
				monitorMixer.MixerInputEnded -= previewEndedHandler;
				previewEndedHandler = null;
			}
			if (!alreadyRemovedFromMixer)
			{
				monitorMixer.RemoveMixerInput(attachedPreviewSource);
			}
			attachedPreviewSource = null;
			previewReader?.Dispose();
			previewReader = null;
			PreviewingFilePath = null;
			monitorMainVolume.Volume = 1f;
		}
	}

	public void Tick(float deltaSeconds)
	{
		if (!AutoDjEnabled)
		{
			autoDjFading = false;
			return;
		}
		if (autoDjFading)
		{
			autoDjFadeElapsed += deltaSeconds;
			float t = ((AutoDjFadeSeconds <= 0f) ? 1f : Math.Clamp(autoDjFadeElapsed / AutoDjFadeSeconds, 0f, 1f));
			crossfade.Position = autoDjFadeStartPosition + (autoDjFadeTargetPosition - autoDjFadeStartPosition) * t;
			if (t >= 1f)
			{
				autoDjFading = false;
			}
			return;
		}
		bool favoringA = crossfade.Position <= 0.5f;
		DeckEngine favoredDeck = (favoringA ? DeckA : DeckB);
		DeckEngine otherDeck = (favoringA ? DeckB : DeckA);
		if (!otherDeck.HasTrack)
		{
			return;
		}
		float remainingSeconds = (float)(favoredDeck.Duration - favoredDeck.Position).TotalSeconds;
		bool num = favoredDeck.HasTrack && favoredDeck.IsPlaying && remainingSeconds <= AutoDjFadeSeconds;
		bool alreadyStopped = favoredDeck.HasTrack && !favoredDeck.IsPlaying && favoredDeck.HasEnded;
		if (num || alreadyStopped)
		{
			if (!otherDeck.IsPlaying)
			{
				otherDeck.Play();
			}
			autoDjFading = true;
			autoDjFadeElapsed = 0f;
			autoDjFadeStartPosition = crossfade.Position;
			autoDjFadeTargetPosition = (favoringA ? 1f : 0f);
		}
	}

	public void CancelAutoDjFade()
	{
		autoDjFading = false;
	}

	public async Task<bool> StartSpotifyModeAsync()
	{
		if (modeSwitch.UseSecondary)
		{
			return true;
		}
		if (externalInputCapture != null)
		{
			SpotifyModeError = "Can't use Spotify Mode while External Input Mode is active.";
			return false;
		}
		if (!ProcessLoopbackCapture.TryFindProcessId("Spotify", out int pid, out string findError))
		{
			SpotifyModeError = findError;
			Console.WriteLine("[EchoMix.AudioHost] Spotify Mode failed to start: " + findError);
			return false;
		}
		ProcessLoopbackCapture capture = new ProcessLoopbackCapture(pid, "Spotify");
		var (ok, startError) = await capture.StartAsync();
		if (!ok)
		{
			capture.Dispose();
			SpotifyModeError = startError;
			Console.WriteLine("[EchoMix.AudioHost] Spotify Mode failed to start: " + startError);
			return false;
		}
		Console.WriteLine($"[EchoMix.AudioHost] Spotify Mode started (capturing process {pid}, {capture.WaveFormat}).");
		DeckA.Pause();
		DeckB.Pause();
		spotifyCapture = capture;
		ISampleProvider spotifySource = new SanitizingSampleProvider(capture.WaveProvider.ToSampleProvider(), "Spotify");
		spotifyTrimStage = new SmoothedVolumeSampleProvider(spotifySource)
		{
			Volume = 1f
		};
		spotifyEq = new EqSampleProvider(spotifyTrimStage, 44100);
		spotifyFilterStage = new FilterSampleProvider(spotifyEq, 44100);
		spotifyGainStage = new SmoothedVolumeSampleProvider(spotifyFilterStage)
		{
			Volume = 1f
		};
		modeSwitch.Secondary = new TapSampleProvider(spotifyGainStage, AnalyzerA);
		modeSwitch.UseSecondary = true;
		SpotifyModeError = null;
		return true;
	}

	public void StopSpotifyMode()
	{
		if (modeSwitch.UseSecondary)
		{
			Console.WriteLine("[EchoMix.AudioHost] Spotify Mode stopped.");
			modeSwitch.UseSecondary = false;
			modeSwitch.Secondary = null;
			spotifyCapture?.Dispose();
			spotifyCapture = null;
			spotifyTrimStage = null;
			spotifyEq = null;
			spotifyFilterStage = null;
			spotifyGainStage = null;
			SpotifyModeError = null;
		}
	}

	public async Task<bool> StartExternalInputModeAsync(string? deviceId, string? processName, string? deviceId2 = null)
	{
		if (externalInputCapture != null)
		{
			return true;
		}
		if (modeSwitch.UseSecondary)
		{
			ExternalInputModeError = "Can't use External Input Mode while Spotify Mode is active.";
			return false;
		}
		MMDevice device2 = null;
		if (!string.IsNullOrEmpty(deviceId2))
		{
			device2 = AudioInputDevices.FindById(deviceId2);
			if (device2 == null)
			{
				ExternalInputModeError = "Selected second input device wasn't found - it may have been unplugged.";
				return false;
			}
		}
		IExternalAudioSource capture;
		if (!string.IsNullOrEmpty(processName))
		{
			if (!ProcessLoopbackCapture.TryFindProcessId(processName, out int pid, out string findError))
			{
				device2?.Dispose();
				ExternalInputModeError = findError;
				return false;
			}
			ProcessLoopbackCapture processCapture = new ProcessLoopbackCapture(pid, processName);
			var (ok, startError) = await processCapture.StartAsync();
			if (!ok)
			{
				processCapture.Dispose();
				device2?.Dispose();
				ExternalInputModeError = startError;
				return false;
			}
			capture = processCapture;
		}
		else
		{
			MMDevice device3 = AudioInputDevices.FindById(deviceId ?? string.Empty);
			if (device3 == null)
			{
				device2?.Dispose();
				ExternalInputModeError = "Selected input device wasn't found - it may have been unplugged.";
				return false;
			}
			try
			{
				ExternalInputCapture obj = new ExternalInputCapture(device3);
				obj.Start();
				capture = obj;
			}
			catch (Exception ex)
			{
				device3.Dispose();
				device2?.Dispose();
				ExternalInputModeError = "Couldn't start capturing that device: " + ex.Message;
				return false;
			}
		}
		ExternalInputCapture capture2 = null;
		if (device2 != null)
		{
			try
			{
				capture2 = new ExternalInputCapture(device2);
				capture2.Start();
			}
			catch (Exception ex2)
			{
				capture.Dispose();
				device2.Dispose();
				ExternalInputModeError = "Couldn't start capturing the second device: " + ex2.Message;
				return false;
			}
		}
		DeckA.Pause();
		DeckB.Pause();
		externalInputCapture = capture;
		externalInputCapture2 = capture2;
		ISampleProvider broadcastSource = new TapSampleProvider(externalInputGainStage = BuildExternalInputChain(capture, "External Input", delegate(SmoothedVolumeSampleProvider trim)
		{
			externalInputTrimStage = trim;
		}, delegate(EqSampleProvider eq)
		{
			externalInputEq = eq;
		}, delegate(FilterSampleProvider filter)
		{
			externalInputFilterStage = filter;
		}), AnalyzerA);
		if (capture2 != null)
		{
			SmoothedVolumeSampleProvider gainStage2 = (externalInputGainStage2 = BuildExternalInputChain(capture2, "External Input 2", delegate(SmoothedVolumeSampleProvider trim)
			{
				externalInputTrimStage2 = trim;
			}, delegate(EqSampleProvider eq)
			{
				externalInputEq2 = eq;
			}, delegate(FilterSampleProvider filter)
			{
				externalInputFilterStage2 = filter;
			}));
			MixingSampleProvider mixingSampleProvider = new MixingSampleProvider(broadcastSource.WaveFormat);
			mixingSampleProvider.ReadFully = true;
			mixingSampleProvider.AddMixerInput(broadcastSource);
			mixingSampleProvider.AddMixerInput(new TapSampleProvider(gainStage2, AnalyzerB));
			broadcastSource = mixingSampleProvider;
		}
		broadcastTap.BroadcastOnlySource = broadcastSource;
		ExternalInputModeError = null;
		Console.WriteLine("[EchoMix.AudioHost] External Input Mode started (" + capture.SourceName + ((capture2 != null) ? (" + " + capture2.SourceName) : "") + ").");
		return true;
	}

	private static SmoothedVolumeSampleProvider BuildExternalInputChain(IExternalAudioSource capture, string sanitizeLabel, Action<SmoothedVolumeSampleProvider> setTrim, Action<EqSampleProvider> setEq, Action<FilterSampleProvider> setFilter)
	{
		ISampleProvider src = new SanitizingSampleProvider(capture.WaveProvider.ToSampleProvider(), sanitizeLabel);
		if (src.WaveFormat.Channels == 1)
		{
			src = new MonoToStereoSampleProvider(src);
		}
		if (src.WaveFormat.SampleRate != 44100)
		{
			src = new WdlResamplingSampleProvider(src, 44100);
		}
		SmoothedVolumeSampleProvider trimStage = new SmoothedVolumeSampleProvider(src)
		{
			Volume = 1f
		};
		EqSampleProvider eq = new EqSampleProvider(trimStage, 44100);
		FilterSampleProvider filterStage = new FilterSampleProvider(eq, 44100);
		SmoothedVolumeSampleProvider result = new SmoothedVolumeSampleProvider(filterStage)
		{
			Volume = 1f
		};
		setTrim(trimStage);
		setEq(eq);
		setFilter(filterStage);
		return result;
	}

	public void StopExternalInputMode()
	{
		IExternalAudioSource capture;
		ExternalInputCapture capture2;
		lock (externalInputStopGate)
		{
			if (externalInputCapture == null)
			{
				return;
			}
			capture = externalInputCapture;
			capture2 = externalInputCapture2;
			externalInputCapture = null;
			externalInputCapture2 = null;
		}
		Console.WriteLine("[EchoMix.AudioHost] External Input Mode stopping (" + capture.SourceName + ((capture2 != null) ? (" + " + capture2.SourceName) : "") + ").");
		broadcastTap.BroadcastOnlySource = null;
		capture.Dispose();
		externalInputTrimStage = null;
		externalInputEq = null;
		externalInputFilterStage = null;
		externalInputGainStage = null;
		capture2?.Dispose();
		externalInputTrimStage2 = null;
		externalInputEq2 = null;
		externalInputFilterStage2 = null;
		externalInputGainStage2 = null;
		ExternalInputModeError = null;
		Console.WriteLine("[EchoMix.AudioHost] External Input Mode stopped.");
	}

	public void Start()
	{
		if (output == null)
		{
			output = new WasapiOut(AudioClientShareMode.Shared, 100);
			output.Init(outputGate);
			output.Play();
			EnsureSessionVolumeControl();
		}
	}

	public void Stop()
	{
		output?.Stop();
		output?.Dispose();
		output = null;
	}

	private void EnsureSessionVolumeControl()
	{
		if (sessionVolume != null)
		{
			return;
		}
		try
		{
			if (deviceEnumerator == null)
			{
				deviceEnumerator = new MMDeviceEnumerator();
			}
			if (device == null)
			{
				device = deviceEnumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
			}
			SessionCollection sessions = device.AudioSessionManager.Sessions;
			for (int i = 0; i < sessions.Count; i++)
			{
				AudioSessionControl session = sessions[i];
				if (session.GetProcessID == (uint)Environment.ProcessId)
				{
					sessionVolume = session.SimpleAudioVolume;
					break;
				}
			}
		}
		catch
		{
		}
	}

	public void Dispose()
	{
		sessionMuteDelayTimer?.Dispose();
		StopPreview();
		spotifyCapture?.Dispose();
		externalInputCapture?.Dispose();
		externalInputCapture2?.Dispose();
		output?.Stop();
		output?.Dispose();
		device?.Dispose();
		DeckA.Dispose();
		DeckB.Dispose();
	}
}
