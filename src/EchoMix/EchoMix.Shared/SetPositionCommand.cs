namespace EchoMix.Shared;

public sealed class SetPositionCommand
{
	public DeckId Deck { get; set; }

	public double PositionSeconds { get; set; }
}
