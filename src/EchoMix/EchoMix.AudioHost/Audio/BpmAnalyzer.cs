using System;
using NAudio.Wave;
using SoundTouch;

namespace EchoMix.AudioHost.Audio;

public static class BpmAnalyzer
{
	private const int ReadBufferFrames = 4096;

	private const float MinBeatConsiderSeconds = 0.5f;

	public static BpmAnalysisResult Analyze(string filePath)
	{
		try
		{
			using WaveStream reader = AudioReaderFactory.Open(filePath);
			ISampleProvider source = reader.ToSampleProvider();
			int channels = Math.Max(1, source.WaveFormat.Channels);
			BpmDetect detector = new BpmDetect(channels, source.WaveFormat.SampleRate);
			float[] buffer = new float[4096 * channels];
			int read;
			while ((read = source.Read(buffer, 0, buffer.Length)) > 0)
			{
				detector.InputSamples(buffer.AsSpan(0, read), read / channels);
			}
			float bpm = detector.GetBpm();
			if (bpm <= 0f)
			{
				return default(BpmAnalysisResult);
			}
			return new BpmAnalysisResult(bpm, FindBeatGridOffset(detector));
		}
		catch
		{
			return default(BpmAnalysisResult);
		}
	}

	private static float? FindBeatGridOffset(BpmDetect detector)
	{
		int count = detector.GetBeats(Span<float>.Empty, Span<float>.Empty);
		if (count == 0)
		{
			return null;
		}
		float[] positions = new float[count];
		float[] strengths = new float[count];
		detector.GetBeats(positions, strengths);
		for (int i = 0; i < count; i++)
		{
			if (positions[i] >= 0.5f)
			{
				return positions[i];
			}
		}
		return null;
	}
}
