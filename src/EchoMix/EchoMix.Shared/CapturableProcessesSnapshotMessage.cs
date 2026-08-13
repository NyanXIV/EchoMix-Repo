using System.Collections.Generic;

namespace EchoMix.Shared;

public sealed class CapturableProcessesSnapshotMessage
{
	public List<CapturableProcessDto> Processes { get; set; } = new List<CapturableProcessDto>();
}
