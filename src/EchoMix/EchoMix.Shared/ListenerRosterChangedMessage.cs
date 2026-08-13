using System.Collections.Generic;

namespace EchoMix.Shared;

public sealed class ListenerRosterChangedMessage
{
	public List<ListenerRosterEntryDto> Listeners { get; set; } = new List<ListenerRosterEntryDto>();
}
