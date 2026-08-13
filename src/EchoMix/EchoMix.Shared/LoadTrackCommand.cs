namespace EchoMix.Shared;

public sealed class LoadTrackCommand
{
	public DeckId Deck { get; set; }

	public string FilePath { get; set; } = string.Empty;
}
