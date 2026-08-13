using System;
using NAudio.Wave;

namespace EchoMix.AudioHost.Broadcast;

public sealed class BroadcastTapSampleProvider : ISampleProvider
{
	private readonly ISampleProvider source;

	private float[] mixScratch = Array.Empty<float>();

	public BroadcastHostConnection? Broadcast { get; set; }

	public ISampleProvider? BroadcastOnlySource { get; set; }

	public WaveFormat WaveFormat => source.WaveFormat;

	public BroadcastTapSampleProvider(ISampleProvider source)
	{
		this.source = source;
	}

	public int Read(float[] buffer, int offset, int count)
	{
		int read = source.Read(buffer, offset, count);
		ISampleProvider extra = BroadcastOnlySource;
		if (extra == null)
		{
			Broadcast?.Feed(buffer, offset, read);
			return read;
		}
		if (mixScratch.Length < read)
		{
			mixScratch = new float[read];
		}
		int extraRead = extra.Read(mixScratch, 0, read);
		if (Broadcast == null)
		{
			return read;
		}
		for (int i = 0; i < extraRead; i++)
		{
			mixScratch[i] += buffer[offset + i];
		}
		for (int j = extraRead; j < read; j++)
		{
			mixScratch[j] = buffer[offset + j];
		}
		Broadcast.Feed(mixScratch, 0, read);
		return read;
	}
}
