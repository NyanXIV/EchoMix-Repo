using System;
using System.IO;
using NAudio.Vorbis;
using NAudio.Wave;

namespace EchoMix.AudioHost.Audio;

public static class AudioReaderFactory
{
	public static WaveStream Open(string filePath)
	{
		if (!Path.GetExtension(filePath).Equals(".ogg", StringComparison.OrdinalIgnoreCase))
		{
			return new AudioFileReader(filePath);
		}
		return new VorbisWaveReader(filePath);
	}
}
