using System;
using Concentus;

namespace EchoMix.AudioHost.Broadcast;

public sealed class OpusDecoderStream
{
	private readonly IOpusDecoder decoder = OpusCodecFactory.CreateDecoder(48000, 2);

	private readonly float[] outputBuffer = new float[1920];

	public ReadOnlySpan<float> Decode(ReadOnlySpan<byte> packet)
	{
		int samplesPerChannel = decoder.Decode(packet, outputBuffer, 960);
		return outputBuffer.AsSpan(0, samplesPerChannel * 2);
	}
}
