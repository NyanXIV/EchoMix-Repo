using System.Collections.Generic;

namespace EchoMix.Shared;

public sealed class PublicShowsSnapshotMessage
{
	public List<PublicShowEntryDto> Shows { get; set; } = new List<PublicShowEntryDto>();

	public string? Error { get; set; }
}
