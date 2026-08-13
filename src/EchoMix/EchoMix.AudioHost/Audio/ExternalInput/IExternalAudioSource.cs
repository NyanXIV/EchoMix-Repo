using System;
using NAudio.Wave;

namespace EchoMix.AudioHost.Audio.ExternalInput;

public interface IExternalAudioSource : IDisposable
{
	WaveFormat WaveFormat { get; }

	BufferedWaveProvider WaveProvider { get; }

	bool IsAlive { get; }

	string SourceName { get; }
}
