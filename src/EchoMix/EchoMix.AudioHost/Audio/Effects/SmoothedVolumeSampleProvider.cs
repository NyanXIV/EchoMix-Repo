using NAudio.Wave;

namespace EchoMix.AudioHost.Audio.Effects;

public sealed class SmoothedVolumeSampleProvider : ISampleProvider
{
	private const float SmoothingPerSample = 0.005f;

	private readonly ISampleProvider source;

	private float currentVolume;

	public WaveFormat WaveFormat => source.WaveFormat;

	public float Volume { get; set; } = 1f;

	public SmoothedVolumeSampleProvider(ISampleProvider source, float initialVolume = 1f)
	{
		this.source = source;
		currentVolume = initialVolume;
		Volume = initialVolume;
	}

	public int Read(float[] buffer, int offset, int count)
	{
		int read = source.Read(buffer, offset, count);
		for (int i = 0; i < read; i++)
		{
			currentVolume += (Volume - currentVolume) * 0.005f;
			buffer[offset + i] *= currentVolume;
		}
		return read;
	}
}
