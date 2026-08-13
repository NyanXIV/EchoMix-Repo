using System;

namespace EchoMix.Shared;

public sealed class ListenSpectrumMessage
{
	public float[] Bands { get; set; } = Array.Empty<float>();

	public float[] BandsA { get; set; } = Array.Empty<float>();

	public float[] BandsB { get; set; } = Array.Empty<float>();
}
