using System;
using NAudio.Dsp;
using NAudio.Wave;

namespace EchoMix.AudioHost.Audio.Effects;

public sealed class EqSampleProvider : ISampleProvider
{
	private const float LowFreq = 150f;

	private const float MidFreq = 1000f;

	private const float HighFreq = 6000f;

	private const float Bandwidth = 1.2f;

	private const float DenormalPreventionOffset = 1E-07f;

	private bool denormalToggle;

	private readonly ISampleProvider source;

	private readonly int sampleRate;

	private readonly BiQuadFilter[] low = new BiQuadFilter[2];

	private readonly BiQuadFilter[] mid = new BiQuadFilter[2];

	private readonly BiQuadFilter[] high = new BiQuadFilter[2];

	private float lowGainDb;

	private float midGainDb;

	private float highGainDb;

	public WaveFormat WaveFormat => source.WaveFormat;

	public float LowGainDb
	{
		get
		{
			return lowGainDb;
		}
		set
		{
			lowGainDb = Clamp(value);
			Apply(low, 150f, lowGainDb);
		}
	}

	public float MidGainDb
	{
		get
		{
			return midGainDb;
		}
		set
		{
			midGainDb = Clamp(value);
			Apply(mid, 1000f, midGainDb);
		}
	}

	public float HighGainDb
	{
		get
		{
			return highGainDb;
		}
		set
		{
			highGainDb = Clamp(value);
			Apply(high, 6000f, highGainDb);
		}
	}

	public EqSampleProvider(ISampleProvider source, int sampleRate)
	{
		this.source = source;
		this.sampleRate = sampleRate;
		for (int ch = 0; ch < 2; ch++)
		{
			low[ch] = BiQuadFilter.PeakingEQ(sampleRate, 150f, 1.2f, 0f);
			mid[ch] = BiQuadFilter.PeakingEQ(sampleRate, 1000f, 1.2f, 0f);
			high[ch] = BiQuadFilter.PeakingEQ(sampleRate, 6000f, 1.2f, 0f);
		}
	}

	private static float Clamp(float db)
	{
		return Math.Clamp(db, -15f, 15f);
	}

	private void Apply(BiQuadFilter[] band, float freq, float gainDb)
	{
		for (int ch = 0; ch < 2; ch++)
		{
			band[ch].SetPeakingEq(sampleRate, freq, 1.2f, gainDb);
		}
	}

	public int Read(float[] buffer, int offset, int count)
	{
		int samplesRead = source.Read(buffer, offset, count);
		int channels = Math.Max(1, WaveFormat.Channels);
		for (int n = 0; n < samplesRead; n++)
		{
			int ch = n % channels;
			denormalToggle = !denormalToggle;
			float sample = buffer[offset + n] + (denormalToggle ? 1E-07f : (-1E-07f));
			sample = low[ch].Transform(sample);
			sample = mid[ch].Transform(sample);
			sample = high[ch].Transform(sample);
			buffer[offset + n] = sample;
		}
		return samplesRead;
	}
}
