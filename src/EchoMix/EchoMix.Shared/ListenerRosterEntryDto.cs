using System;

namespace EchoMix.Shared;

public sealed class ListenerRosterEntryDto
{
	public Guid ListenerId { get; set; }

	public string CharacterName { get; set; } = string.Empty;

	public DateTime ConnectedAtUtc { get; set; }
}
