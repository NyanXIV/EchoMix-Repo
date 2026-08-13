namespace EchoMix.Shared;

public sealed class SetFilterCommand
{
	public DeckId Deck { get; set; }

	public float Knob { get; set; }
}
