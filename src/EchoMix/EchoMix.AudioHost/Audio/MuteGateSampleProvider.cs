using System;
using NAudio.Wave;

namespace EchoMix.AudioHost.Audio;

public sealed class MuteGateSampleProvider : ISampleProvider
{
	private const float FadeSeconds = 0.12f;

	private readonly ISampleProvider source;

	private readonly float gainStep;

	private float currentGain = 1f;

	private float targetGain = 1f;

	public bool Muted
	{
		get
		{
			return targetGain == 0f;
		}
		set
		{
			targetGain = (value ? 0f : 1f);
		}
	}

	public float LastPeak { get; private set; }

	public WaveFormat WaveFormat => source.WaveFormat;

	public MuteGateSampleProvider(ISampleProvider source)
	{
		this.source = source;
		gainStep = 1f / (0.12f * (float)source.WaveFormat.SampleRate);
	}

	public int Read(float[] buffer, int offset, int count)
	{
		int read = source.Read(buffer, offset, count);
		int channels = Math.Max(1, WaveFormat.Channels);
		float peak = 0f;
		for (int i = 0; i < read; i += channels)
		{
			if (currentGain < targetGain)
			{
				currentGain = Math.Min(targetGain, currentGain + gainStep);
			}
			else if (currentGain > targetGain)
			{
				currentGain = Math.Max(targetGain, currentGain - gainStep);
			}
			for (int c = 0; c < channels && i + c < read; c++)
			{
				float abs = Math.Abs(buffer[offset + i + c] *= currentGain);
				if (abs > peak)
				{
					peak = abs;
				}
			}
		}
		LastPeak = peak;
		return read;
	}
}
