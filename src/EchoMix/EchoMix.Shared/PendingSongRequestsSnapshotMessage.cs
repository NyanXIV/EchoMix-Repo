using System.Collections.Generic;

namespace EchoMix.Shared;

public sealed class PendingSongRequestsSnapshotMessage
{
	public List<PendingSongRequestDto> Requests { get; set; } = new List<PendingSongRequestDto>();
}
