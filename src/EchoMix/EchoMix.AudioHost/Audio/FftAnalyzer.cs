using System;
using NAudio.Dsp;

namespace EchoMix.AudioHost.Audio;

public sealed class FftAnalyzer
{
	private const int FftLength = 2048;

	private readonly float[] sampleRing = new float[2048];

	private readonly object gate = new object();

	private int ringPos;

	private bool ready;

	public void Feed(float[] buffer, int offset, int count, int channels)
	{
		if (count <= 0 || channels <= 0)
		{
			return;
		}
		lock (gate)
		{
			for (int i = 0; i + channels <= count; i += channels)
			{
				float sum = 0f;
				for (int c = 0; c < channels; c++)
				{
					sum += buffer[offset + i + c];
				}
				sampleRing[ringPos] = sum / (float)channels;
				ringPos = (ringPos + 1) % 2048;
			}
			ready = true;
		}
	}

	public float[] GetSpectrum(int bands)
	{
		float[] result = new float[bands];
		Complex[] work = new Complex[2048];
		lock (gate)
		{
			if (!ready)
			{
				return result;
			}
			for (int i = 0; i < 2048; i++)
			{
				int idx = (ringPos + i) % 2048;
				double window = 0.5 * (1.0 - Math.Cos(Math.PI * 2.0 * (double)i / 2047.0));
				work[i].X = (float)((double)sampleRing[idx] * window);
				work[i].Y = 0f;
			}
		}
		FastFourierTransform.FFT(forward: true, (int)Math.Log2(2048.0), work);
		int magnitudeCount = 1024;
		float[] magnitudes = new float[magnitudeCount];
		for (int j = 0; j < magnitudeCount; j++)
		{
			magnitudes[j] = MathF.Sqrt(work[j].X * work[j].X + work[j].Y * work[j].Y);
		}
		double maxLog = Math.Log10(magnitudeCount);
		for (int b = 0; b < bands; b++)
		{
			double loLog = maxLog * (double)b / (double)bands;
			double hiLog = maxLog * (double)(b + 1) / (double)bands;
			int lo = Math.Max(1, (int)Math.Pow(10.0, loLog));
			int hi = Math.Min(magnitudeCount, Math.Max(lo + 1, (int)Math.Pow(10.0, hiLog)));
			float peak = 0f;
			for (int k = lo; k < hi; k++)
			{
				peak = Math.Max(peak, magnitudes[k]);
			}
			result[b] = peak;
		}
		return result;
	}
}
