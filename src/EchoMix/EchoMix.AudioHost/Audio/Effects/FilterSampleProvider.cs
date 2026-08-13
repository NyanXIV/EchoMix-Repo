using System;
using NAudio.Dsp;
using NAudio.Wave;

namespace EchoMix.AudioHost.Audio.Effects;

public sealed class FilterSampleProvider : ISampleProvider
{
	private const float SmoothingPerSample = 0.006f;

	private const float DenormalPreventionOffset = 1E-07f;

	private bool denormalToggle;

	private const float Resonance = 0.7071f;

	private readonly ISampleProvider source;

	private readonly int sampleRate;

	private readonly BiQuadFilter[] lowFilters = new BiQuadFilter[2];

	private readonly BiQuadFilter[] highFilters = new BiQuadFilter[2];

	private float targetKnob;

	private float smoothedKnob;

	private float lowMix = 0.5f;

	public WaveFormat WaveFormat => source.WaveFormat;

	public float Knob
	{
		get
		{
			return targetKnob;
		}
		set
		{
			targetKnob = Math.Clamp(value, -1f, 1f);
		}
	}

	public FilterSampleProvider(ISampleProvider source, int sampleRate)
	{
		this.source = source;
		this.sampleRate = sampleRate;
		for (int ch = 0; ch < 2; ch++)
		{
			lowFilters[ch] = BiQuadFilter.LowPassFilter(sampleRate, 18000f, 0.7071f);
			highFilters[ch] = BiQuadFilter.HighPassFilter(sampleRate, 60f, 0.7071f);
		}
	}

	public int Read(float[] buffer, int offset, int count)
	{
		int samplesRead = source.Read(buffer, offset, count);
		int channels = Math.Max(1, WaveFormat.Channels);
		for (int n = 0; n < samplesRead; n++)
		{
			int ch = n % channels;
			if (ch == 0)
			{
				smoothedKnob += (targetKnob - smoothedKnob) * 0.006f;
				ApplyKnob(smoothedKnob);
			}
			denormalToggle = !denormalToggle;
			float dry = buffer[offset + n] + (denormalToggle ? 1E-07f : (-1E-07f));
			float low = lowFilters[ch].Transform(dry);
			float high = highFilters[ch].Transform(dry);
			buffer[offset + n] = low * lowMix + high * (1f - lowMix);
		}
		return samplesRead;
	}

	private void ApplyKnob(float knob)
	{
		float lowT = Math.Clamp(0f - knob, 0f, 1f);
		float lowCutoff = 18000f - lowT * 17600f;
		for (int ch = 0; ch < 2; ch++)
		{
			lowFilters[ch].SetLowPassFilter(sampleRate, lowCutoff, 0.7071f);
		}
		float highT = Math.Clamp(knob, 0f, 1f);
		float highCutoff = 60f + highT * 7940f;
		for (int i = 0; i < 2; i++)
		{
			highFilters[i].SetHighPassFilter(sampleRate, highCutoff, 0.7071f);
		}
		lowMix = Math.Clamp((1f - knob) / 2f, 0f, 1f);
	}
}
