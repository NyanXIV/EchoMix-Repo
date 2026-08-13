namespace EchoMix.Shared;

public sealed class SetDeckTempoCommand
{
	public DeckId Deck { get; set; }

	public float Ratio { get; set; }
}
