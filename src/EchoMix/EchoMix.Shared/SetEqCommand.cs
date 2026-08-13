namespace EchoMix.Shared;

public sealed class SetEqCommand
{
	public DeckId Deck { get; set; }

	public EqBand Band { get; set; }

	public float GainDb { get; set; }
}
