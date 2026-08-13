using System;
using Concentus;

namespace EchoMix.AudioHost.Broadcast;

public sealed class OpusEncoderStream
{
	public const int SampleRate = 48000;

	public const int Channels = 2;

	public const int FrameSamplesPerChannel = 960;

	public const int FrameSamplesTotal = 1920;

	private readonly IOpusEncoder encoder;

	private readonly byte[] outputBuffer = new byte[4000];

	public OpusEncoderStream(int bitrate = 128000)
	{
		encoder = OpusCodecFactory.CreateEncoder(48000, 2);
		encoder.Bitrate = bitrate;
	}

	public ReadOnlySpan<byte> Encode(ReadOnlySpan<float> pcm)
	{
		int length = encoder.Encode(pcm, 960, outputBuffer, outputBuffer.Length);
		return outputBuffer.AsSpan(0, length);
	}
}
