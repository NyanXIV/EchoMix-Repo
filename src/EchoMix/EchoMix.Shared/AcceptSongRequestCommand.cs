using System;

namespace EchoMix.Shared;

public sealed class AcceptSongRequestCommand
{
	public Guid RequestId { get; set; }

	public DeckId Deck { get; set; }
}
