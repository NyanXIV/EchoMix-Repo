namespace EchoMix.Shared;

public sealed class SetTrimCommand
{
	public DeckId Deck { get; set; }

	public float Trim { get; set; }
}
