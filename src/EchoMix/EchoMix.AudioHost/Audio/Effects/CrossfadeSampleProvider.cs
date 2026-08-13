using System;
using EchoMix.Shared;
using NAudio.Utils;
using NAudio.Wave;

namespace EchoMix.AudioHost.Audio.Effects;

public sealed class CrossfadeSampleProvider : ISampleProvider
{
	private const float SmoothingPerSample = 0.005f;

	private const float CutExponent = 8f;

	private readonly ISampleProvider a;

	private readonly ISampleProvider b;

	private float position = 0.5f;

	private CrossfaderCurve? curve;

	private float targetGainA = 1f;

	private float targetGainB = 1f;

	private float currentGainA = 1f;

	private float currentGainB = 1f;

	private float[] bufferA = Array.Empty<float>();

	private float[] bufferB = Array.Empty<float>();

	public WaveFormat WaveFormat { get; }

	public float Position
	{
		get
		{
			return position;
		}
		set
		{
			position = Math.Clamp(value, 0f, 1f);
			RecomputeTargetGains();
		}
	}

	public CrossfaderCurve? Curve
	{
		get
		{
			return curve;
		}
		set
		{
			curve = value;
			RecomputeTargetGains();
		}
	}

	public CrossfadeSampleProvider(ISampleProvider a, ISampleProvider b)
	{
		if (!a.WaveFormat.Equals(b.WaveFormat))
		{
			throw new ArgumentException("Both decks must share the same wave format.");
		}
		this.a = a;
		this.b = b;
		WaveFormat = a.WaveFormat;
		RecomputeTargetGains();
		currentGainA = targetGainA;
		currentGainB = targetGainB;
	}

	private void RecomputeTargetGains()
	{
		switch (curve ?? CrossfaderCurve.Power)
		{
		case CrossfaderCurve.Linear:
			targetGainA = 1f - position;
			targetGainB = position;
			break;
		case CrossfaderCurve.Cut:
			targetGainA = MathF.Pow(1f - position, 8f);
			targetGainB = MathF.Pow(position, 8f);
			break;
		default:
		{
			double angle = (double)position * Math.PI / 2.0;
			targetGainA = (float)Math.Cos(angle);
			targetGainB = (float)Math.Sin(angle);
			break;
		}
		}
	}

	public int Read(float[] buffer, int offset, int count)
	{
		bufferA = BufferHelpers.Ensure(bufferA, count);
		bufferB = BufferHelpers.Ensure(bufferB, count);
		int readA = a.Read(bufferA, 0, count);
		int readB = b.Read(bufferB, 0, count);
		int n = Math.Max(readA, readB);
		for (int i = 0; i < n; i++)
		{
			currentGainA += (targetGainA - currentGainA) * 0.005f;
			currentGainB += (targetGainB - currentGainB) * 0.005f;
			float sa = ((i < readA) ? bufferA[i] : 0f);
			float sb = ((i < readB) ? bufferB[i] : 0f);
			buffer[offset + i] = sa * currentGainA + sb * currentGainB;
		}
		return n;
	}
}
