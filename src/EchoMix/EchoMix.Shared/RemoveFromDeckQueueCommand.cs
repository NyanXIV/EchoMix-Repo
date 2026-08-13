namespace EchoMix.Shared;

public sealed class RemoveFromDeckQueueCommand
{
	public DeckId Deck { get; set; }

	public int Index { get; set; }
}
