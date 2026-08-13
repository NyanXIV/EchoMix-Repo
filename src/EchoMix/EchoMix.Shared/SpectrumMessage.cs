using System;

namespace EchoMix.Shared;

public sealed class SpectrumMessage
{
	public DeckId Deck { get; set; }

	public float[] Bands { get; set; } = Array.Empty<float>();
}
