using System;
using System.Collections.Concurrent;
using NAudio.Wave;

namespace EchoMix.AudioHost.Broadcast;

public sealed class QueueSampleProvider : ISampleProvider
{
	private const int MaxQueuedSamples = 480000;

	private const float NearFullThreshold = 0.9f;

	private static readonly TimeSpan OverflowRecoveryWindow = TimeSpan.FromSeconds(2L);

	private DateTime? nearFullSinceUtc;

	private static readonly TimeSpan UnderrunRecoveryWindow = TimeSpan.FromSeconds(2L);

	private DateTime? emptySinceUtc;

	private readonly ConcurrentQueue<float> queue = new ConcurrentQueue<float>();

	private readonly string name;

	private readonly int prefillSamples;

	private volatile bool hasPrefilled;

	public WaveFormat WaveFormat { get; }

	public QueueSampleProvider(string name, WaveFormat waveFormat, int prefillSamples = 0)
	{
		this.name = name;
		WaveFormat = waveFormat;
		this.prefillSamples = prefillSamples;
	}

	public void Enqueue(float[] buffer, int offset, int count)
	{
		for (int i = 0; i < count; i++)
		{
			queue.Enqueue(buffer[offset + i]);
		}
		float result;
		while (queue.Count > 480000 && queue.TryDequeue(out result))
		{
		}
		CheckOverflowHealth();
	}

	private void CheckOverflowHealth()
	{
		if ((float)queue.Count < 432000f)
		{
			nearFullSinceUtc = null;
			return;
		}
		DateTime valueOrDefault = nearFullSinceUtc.GetValueOrDefault();
		if (!nearFullSinceUtc.HasValue)
		{
			valueOrDefault = DateTime.UtcNow;
			nearFullSinceUtc = valueOrDefault;
		}
		if (!(DateTime.UtcNow - nearFullSinceUtc.Value < OverflowRecoveryWindow))
		{
			Console.WriteLine("[EchoMix.AudioHost] The " + name + " queue looked stuck (chronic overflow) - resetting it.");
			float result;
			while (queue.TryDequeue(out result))
			{
			}
			hasPrefilled = false;
			nearFullSinceUtc = null;
		}
	}

	public int Read(float[] buffer, int offset, int count)
	{
		if (!hasPrefilled)
		{
			if (queue.Count < prefillSamples)
			{
				Array.Clear(buffer, offset, count);
				return count;
			}
			hasPrefilled = true;
		}
		int read;
		for (read = 0; read < count; read++)
		{
			if (!queue.TryDequeue(out var sample))
			{
				break;
			}
			buffer[offset + read] = sample;
		}
		if (read < count)
		{
			Array.Clear(buffer, offset + read, count - read);
		}
		CheckUnderrunHealth();
		return count;
	}

	private void CheckUnderrunHealth()
	{
		if (prefillSamples <= 0 || queue.Count > 0)
		{
			emptySinceUtc = null;
			return;
		}
		DateTime valueOrDefault = emptySinceUtc.GetValueOrDefault();
		if (!emptySinceUtc.HasValue)
		{
			valueOrDefault = DateTime.UtcNow;
			emptySinceUtc = valueOrDefault;
		}
		if (!(DateTime.UtcNow - emptySinceUtc.Value < UnderrunRecoveryWindow))
		{
			Console.WriteLine("[EchoMix.AudioHost] The " + name + " queue's producer looked stalled - re-arming its prefill cushion.");
			hasPrefilled = false;
			emptySinceUtc = null;
		}
	}
}
