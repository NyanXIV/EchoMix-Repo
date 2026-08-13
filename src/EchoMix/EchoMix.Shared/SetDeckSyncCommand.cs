namespace EchoMix.Shared;

public sealed class SetDeckSyncCommand
{
	public DeckId Deck { get; set; }

	public bool Enabled { get; set; }
}
