using System.Collections.Generic;

namespace EchoMix.Shared;

public sealed class AudioInputDevicesSnapshotMessage
{
	public List<AudioInputDeviceDto> Devices { get; set; } = new List<AudioInputDeviceDto>();
}
