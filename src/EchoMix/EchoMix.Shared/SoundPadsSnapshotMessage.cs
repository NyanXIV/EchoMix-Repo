using System.Collections.Generic;

namespace EchoMix.Shared;

public sealed class SoundPadsSnapshotMessage
{
	public List<SoundPadDto> Pads { get; set; } = new List<SoundPadDto>();
}
