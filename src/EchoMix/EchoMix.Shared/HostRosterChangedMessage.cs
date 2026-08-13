using System;
using System.Collections.Generic;

namespace EchoMix.Shared;

public sealed class HostRosterChangedMessage
{
	public List<HostRosterEntryDto> Hosts { get; set; } = new List<HostRosterEntryDto>();

	public Guid LeadHostId { get; set; }
}
