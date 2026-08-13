namespace EchoMix.Shared;

public sealed class SetDeckAutoplayCommand
{
	public DeckId Deck { get; set; }

	public bool Enabled { get; set; }
}
