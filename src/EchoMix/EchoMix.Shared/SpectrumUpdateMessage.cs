using System;

namespace EchoMix.Shared;

public sealed class SpectrumUpdateMessage
{
	public float[] BandsA { get; set; } = Array.Empty<float>();

	public float[] BandsB { get; set; } = Array.Empty<float>();
}
