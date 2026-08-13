using System;

namespace EchoMix.Shared;

public sealed class HostRosterEntryDto
{
	public Guid HostId { get; set; }

	public string DjName { get; set; } = string.Empty;

	public string CharacterName { get; set; } = string.Empty;

	public DateTime ConnectedAtUtc { get; set; }
}
