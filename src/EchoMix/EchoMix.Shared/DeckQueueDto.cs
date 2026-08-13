using System.Collections.Generic;

namespace EchoMix.Shared;

public sealed class DeckQueueDto
{
	public List<TrackDto> Tracks { get; set; } = new List<TrackDto>();
}
