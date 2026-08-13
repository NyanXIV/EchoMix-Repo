using System;
using NAudio.Wave;

namespace EchoMix.AudioHost.Audio;

public sealed class TapSampleProvider : ISampleProvider
{
	private readonly ISampleProvider source;

	private readonly FftAnalyzer analyzer;

	public float Peak { get; private set; }

	public WaveFormat WaveFormat => source.WaveFormat;

	public TapSampleProvider(ISampleProvider source, FftAnalyzer analyzer)
	{
		this.source = source;
		this.analyzer = analyzer;
	}

	public int Read(float[] buffer, int offset, int count)
	{
		int read = source.Read(buffer, offset, count);
		analyzer.Feed(buffer, offset, read, WaveFormat.Channels);
		float peak = 0f;
		for (int i = 0; i < read; i++)
		{
			float abs = Math.Abs(buffer[offset + i]);
			if (abs > peak)
			{
				peak = abs;
			}
		}
		Peak = peak;
		return read;
	}
}
