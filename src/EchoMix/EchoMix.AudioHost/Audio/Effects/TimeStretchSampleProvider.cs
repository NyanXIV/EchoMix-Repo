using System;
using NAudio.Wave;
using SoundTouch;

namespace EchoMix.AudioHost.Audio.Effects;

public sealed class TimeStretchSampleProvider : ISampleProvider
{
	private readonly ISampleProvider source;

	private readonly SoundTouchProcessor processor;

	private readonly int channels;

	private float tempoRatio = 1f;

	private bool sourceExhausted;

	private float[] pullScratch = Array.Empty<float>();

	private float[] receiveScratch = Array.Empty<float>();

	public WaveFormat WaveFormat => source.WaveFormat;

	public float TempoRatio
	{
		get
		{
			return tempoRatio;
		}
		set
		{
			float clamped = Math.Clamp(value, 0.5f, 2f);
			if (clamped != tempoRatio)
			{
				tempoRatio = clamped;
				if (tempoRatio == 1f)
				{
					processor.Clear();
				}
				processor.Tempo = tempoRatio;
			}
		}
	}

	public TimeStretchSampleProvider(ISampleProvider source, int sampleRate)
	{
		this.source = source;
		channels = Math.Max(1, source.WaveFormat.Channels);
		processor = new SoundTouchProcessor
		{
			SampleRate = sampleRate,
			Channels = channels
		};
	}

	public void Reset()
	{
		processor.Clear();
		sourceExhausted = false;
	}

	public int Read(float[] buffer, int offset, int count)
	{
		if (tempoRatio == 1f)
		{
			return source.Read(buffer, offset, count);
		}
		int framesNeeded = count / channels;
		int framesWritten = DrainInto(buffer, offset, framesNeeded);
		if (!sourceExhausted)
		{
			EnsurePullScratch(count);
			for (; framesWritten < framesNeeded; framesWritten += DrainInto(buffer, offset + framesWritten * channels, framesNeeded - framesWritten))
			{
				int pulled = source.Read(pullScratch, 0, count);
				if (pulled == 0)
				{
					sourceExhausted = true;
					processor.Flush();
					framesWritten += DrainInto(buffer, offset + framesWritten * channels, framesNeeded - framesWritten);
					break;
				}
				processor.PutSamples((ReadOnlySpan<float>)pullScratch.AsSpan(0, pulled), pulled / channels);
			}
		}
		int samplesWritten = framesWritten * channels;
		if (samplesWritten < count)
		{
			Array.Clear(buffer, offset + samplesWritten, count - samplesWritten);
		}
		return samplesWritten;
	}

	private int DrainInto(float[] dest, int destOffset, int maxFrames)
	{
		if (maxFrames <= 0)
		{
			return 0;
		}
		EnsureReceiveScratch(maxFrames * channels);
		int got = processor.ReceiveSamples(receiveScratch.AsSpan(0, maxFrames * channels), maxFrames);
		if (got > 0)
		{
			Array.Copy(receiveScratch, 0, dest, destOffset, got * channels);
		}
		return got;
	}

	private void EnsurePullScratch(int minLength)
	{
		if (pullScratch.Length < minLength)
		{
			pullScratch = new float[minLength];
		}
	}

	private void EnsureReceiveScratch(int minLength)
	{
		if (receiveScratch.Length < minLength)
		{
			receiveScratch = new float[minLength];
		}
	}
}
