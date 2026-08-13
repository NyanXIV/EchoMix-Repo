using System;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;

namespace EchoMix.AudioHost.Audio;

public sealed class SoundEffectMixer : ISampleProvider
{
	private readonly MixingSampleProvider mixer;

	public WaveFormat WaveFormat { get; }

	public SoundEffectMixer(ISampleProvider baseSource)
	{
		WaveFormat = baseSource.WaveFormat;
		mixer = new MixingSampleProvider(WaveFormat)
		{
			ReadFully = true
		};
		mixer.AddMixerInput(baseSource);
	}

	public void Play(string filePath, float volume = 1f)
	{
		AudioFileReader reader = new AudioFileReader(filePath)
		{
			Volume = Math.Clamp(volume, 0f, 2f)
		};
		ISampleProvider src = reader;
		if (src.WaveFormat.Channels == 1)
		{
			src = new MonoToStereoSampleProvider(src);
		}
		if (src.WaveFormat.SampleRate != WaveFormat.SampleRate)
		{
			src = new WdlResamplingSampleProvider(src, WaveFormat.SampleRate);
		}
		ISampleProvider toDispose = src;
		mixer.MixerInputEnded += OnEnded;
		mixer.AddMixerInput(src);
		void OnEnded(object? sender, SampleProviderEventArgs e)
		{
			if (e.SampleProvider == toDispose)
			{
				reader.Dispose();
				mixer.MixerInputEnded -= OnEnded;
			}
		}
	}

	public int Read(float[] buffer, int offset, int count)
	{
		return mixer.Read(buffer, offset, count);
	}
}
