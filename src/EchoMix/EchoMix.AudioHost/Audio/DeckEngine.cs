using System;
using System.IO;
using EchoMix.AudioHost.Audio.Effects;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace EchoMix.AudioHost.Audio;

public sealed class DeckEngine : ISampleProvider, IDisposable
{
	public const int MasterSampleRate = 44100;

	private const int DeclickFadeSamples = 1800;

	private const int PlayFadeSamples = 1800;

	private readonly object gate = new object();

	private WaveStream? reader;

	private ISampleProvider? chain;

	private TimeStretchSampleProvider? timeStretch;

	private SmoothedVolumeSampleProvider? trimStage;

	private SmoothedVolumeSampleProvider? gainStage;

	private TimeSpan cuePoint = TimeSpan.Zero;

	private float declickGain = 1f;

	private bool declickFadingOut;

	private bool seekPending;

	private TimeSpan pendingSeekTarget;

	private bool tempoChangePending;

	private float pendingTempoRatio = 1f;

	private float playGain;

	private volatile bool unloadPending;

	public WaveFormat WaveFormat { get; } = NAudio.Wave.WaveFormat.CreateIeeeFloatWaveFormat(44100, 2);

	public string? LoadedTrackTitle { get; private set; }

	public string? LoadedTrackFilePath { get; private set; }

	public float? LoadedTrackBpm { get; private set; }

	public float? LoadedTrackBeatGridOffset { get; private set; }

	public float? EffectiveBpm
	{
		get
		{
			if (!LoadedTrackBpm.HasValue)
			{
				return null;
			}
			return LoadedTrackBpm.Value * TempoRatio;
		}
	}

	public bool IsPlaying { get; private set; }

	public bool HasTrack => chain != null;

	public bool HasEnded { get; private set; }

	public EqSampleProvider? Eq { get; private set; }

	public FilterSampleProvider? Filter { get; private set; }

	public float Gain
	{
		get
		{
			return gainStage?.Volume ?? 1f;
		}
		set
		{
			if (gainStage != null)
			{
				gainStage.Volume = Math.Clamp(value, 0f, 2f);
			}
		}
	}

	public float Trim
	{
		get
		{
			return trimStage?.Volume ?? 1f;
		}
		set
		{
			if (trimStage != null)
			{
				trimStage.Volume = Math.Clamp(value, 0f, 2f);
			}
		}
	}

	public float TempoRatio
	{
		get
		{
			return timeStretch?.TempoRatio ?? 1f;
		}
		set
		{
			if (timeStretch == null)
			{
				return;
			}
			bool num = timeStretch.TempoRatio == 1f;
			bool willBeBypass = Math.Clamp(value, 0.5f, 2f) == 1f;
			if (num == willBeBypass)
			{
				timeStretch.TempoRatio = value;
				return;
			}
			lock (gate)
			{
				pendingTempoRatio = value;
				tempoChangePending = true;
				declickFadingOut = true;
			}
		}
	}

	public float? CurrentBeatPhase01
	{
		get
		{
			float? loadedTrackBpm = LoadedTrackBpm;
			if (loadedTrackBpm.HasValue && loadedTrackBpm.GetValueOrDefault() > 0f)
			{
				loadedTrackBpm = LoadedTrackBeatGridOffset;
				if (loadedTrackBpm.HasValue)
				{
					float offset = loadedTrackBpm.GetValueOrDefault();
					double beatInterval = 60.0 / (double)LoadedTrackBpm.Value;
					double phase = (Position.TotalSeconds - (double)offset) % beatInterval;
					if (phase < 0.0)
					{
						phase += beatInterval;
					}
					return (float)(phase / beatInterval);
				}
			}
			return null;
		}
	}

	public TimeSpan Duration => reader?.TotalTime ?? TimeSpan.Zero;

	public TimeSpan CuePoint => cuePoint;

	public TimeSpan Position
	{
		get
		{
			return reader?.CurrentTime ?? TimeSpan.Zero;
		}
		set
		{
			if (reader == null)
			{
				return;
			}
			TimeSpan clamped = ((value < TimeSpan.Zero) ? TimeSpan.Zero : ((value > reader.TotalTime) ? reader.TotalTime : value));
			lock (gate)
			{
				RequestSeek(clamped);
			}
		}
	}

	public void SetLoadedTrackBpm(float? bpm)
	{
		LoadedTrackBpm = bpm;
	}

	public void SetLoadedTrackBeatGridOffset(float? beatGridOffsetSeconds)
	{
		LoadedTrackBeatGridOffset = beatGridOffsetSeconds;
	}

	private void RequestSeek(TimeSpan target)
	{
		pendingSeekTarget = target;
		seekPending = true;
		declickFadingOut = true;
		HasEnded = false;
	}

	public void LoadTrack(string filePath, string? title = null, float? bpm = null, float? beatGridOffsetSeconds = null)
	{
		lock (gate)
		{
			reader?.Dispose();
			reader = AudioReaderFactory.Open(filePath);
			ISampleProvider src = reader.ToSampleProvider();
			if (src.WaveFormat.Channels == 1)
			{
				src = new MonoToStereoSampleProvider(src);
			}
			if (src.WaveFormat.SampleRate != 44100)
			{
				src = new WdlResamplingSampleProvider(src, 44100);
			}
			timeStretch = new TimeStretchSampleProvider(src, 44100);
			trimStage = new SmoothedVolumeSampleProvider(timeStretch)
			{
				Volume = 1f
			};
			Eq = new EqSampleProvider(trimStage, 44100);
			Filter = new FilterSampleProvider(Eq, 44100);
			gainStage = new SmoothedVolumeSampleProvider(Filter)
			{
				Volume = 1f
			};
			chain = gainStage;
			LoadedTrackTitle = ((!string.IsNullOrEmpty(title)) ? title : Path.GetFileNameWithoutExtension(filePath));
			LoadedTrackFilePath = filePath;
			LoadedTrackBpm = bpm;
			LoadedTrackBeatGridOffset = beatGridOffsetSeconds;
			IsPlaying = false;
			HasEnded = false;
			cuePoint = TimeSpan.Zero;
			declickGain = 1f;
			declickFadingOut = false;
			seekPending = false;
			tempoChangePending = false;
			playGain = 0f;
		}
	}

	public void Unload()
	{
		lock (gate)
		{
			IsPlaying = false;
			unloadPending = true;
		}
	}

	private void FinishPendingUnload()
	{
		if (!unloadPending)
		{
			return;
		}
		lock (gate)
		{
			if (unloadPending)
			{
				reader?.Dispose();
				reader = null;
				chain = null;
				timeStretch = null;
				trimStage = null;
				Eq = null;
				Filter = null;
				gainStage = null;
				LoadedTrackTitle = null;
				LoadedTrackFilePath = null;
				LoadedTrackBpm = null;
				LoadedTrackBeatGridOffset = null;
				IsPlaying = false;
				HasEnded = false;
				unloadPending = false;
				cuePoint = TimeSpan.Zero;
				declickGain = 1f;
				declickFadingOut = false;
				seekPending = false;
				tempoChangePending = false;
				playGain = 0f;
			}
		}
	}

	public void Play()
	{
		lock (gate)
		{
			IsPlaying = chain != null;
			HasEnded = false;
		}
	}

	public void Pause()
	{
		lock (gate)
		{
			IsPlaying = false;
		}
	}

	public void TogglePlay()
	{
		lock (gate)
		{
			IsPlaying = chain != null && !IsPlaying;
			if (IsPlaying)
			{
				HasEnded = false;
			}
		}
	}

	public void SetCue()
	{
		lock (gate)
		{
			if (reader != null)
			{
				cuePoint = reader.CurrentTime;
			}
		}
	}

	public void JumpToCue()
	{
		lock (gate)
		{
			if (reader != null)
			{
				RequestSeek(cuePoint);
			}
		}
	}

	public int Read(float[] buffer, int offset, int count)
	{
		ISampleProvider c;
		bool playing;
		lock (gate)
		{
			c = chain;
			playing = IsPlaying;
		}
		bool needsAudio = playing || playGain > 0f;
		if (c == null || !needsAudio)
		{
			Array.Clear(buffer, offset, count);
			playGain = 0f;
			FinishPendingUnload();
			return count;
		}
		int read = c.Read(buffer, offset, count);
		if (read < count)
		{
			Array.Clear(buffer, offset + read, count - read);
			lock (gate)
			{
				IsPlaying = false;
				HasEnded = true;
			}
			read = count;
		}
		ApplyDeclick(c, buffer, offset, read);
		ApplyPlayFade(buffer, offset, read, playing);
		if (unloadPending && playGain <= 0f)
		{
			FinishPendingUnload();
		}
		return read;
	}

	private void ApplyDeclick(ISampleProvider chainProvider, float[] buffer, int offset, int count)
	{
		int channels = Math.Max(1, WaveFormat.Channels);
		for (int i = 0; i < count; i++)
		{
			if (i % channels == 0)
			{
				if (declickFadingOut)
				{
					declickGain = MathF.Max(0f, declickGain - 0.00055555557f);
					if (declickGain <= 0f)
					{
						declickFadingOut = false;
						lock (gate)
						{
							if (seekPending && reader != null)
							{
								reader.CurrentTime = pendingSeekTarget;
								seekPending = false;
							}
							if (tempoChangePending && timeStretch != null)
							{
								timeStretch.TempoRatio = pendingTempoRatio;
								tempoChangePending = false;
							}
						}
						timeStretch?.Reset();
						int remaining = count - i;
						if (remaining > 0)
						{
							chainProvider.Read(buffer, offset + i, remaining);
						}
					}
				}
				else if (declickGain < 1f)
				{
					declickGain = MathF.Min(1f, declickGain + 0.00055555557f);
				}
			}
			buffer[offset + i] *= declickGain;
		}
	}

	private void ApplyPlayFade(float[] buffer, int offset, int count, bool playing)
	{
		int channels = Math.Max(1, WaveFormat.Channels);
		float target = (playing ? 1f : 0f);
		for (int i = 0; i < count; i++)
		{
			if (i % channels == 0)
			{
				if (playGain < target)
				{
					playGain = MathF.Min(target, playGain + 0.00055555557f);
				}
				else if (playGain > target)
				{
					playGain = MathF.Max(target, playGain - 0.00055555557f);
				}
			}
			buffer[offset + i] *= playGain;
		}
	}

	public void Dispose()
	{
		reader?.Dispose();
	}
}
