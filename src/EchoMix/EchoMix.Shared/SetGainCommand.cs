namespace EchoMix.Shared;

public sealed class SetGainCommand
{
	public DeckId Deck { get; set; }

	public float Gain { get; set; }
}
