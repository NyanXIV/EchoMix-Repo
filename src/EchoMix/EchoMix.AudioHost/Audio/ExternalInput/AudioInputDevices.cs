using System.Collections.Generic;
using NAudio.CoreAudioApi;

namespace EchoMix.AudioHost.Audio.ExternalInput;

public static class AudioInputDevices
{
	public sealed record Entry(string Id, string Name);

	public static List<Entry> List()
	{
		List<Entry> result = new List<Entry>();
		try
		{
			using MMDeviceEnumerator enumerator = new MMDeviceEnumerator();
			foreach (MMDevice device in enumerator.EnumerateAudioEndPoints(DataFlow.Capture, DeviceState.Active))
			{
				result.Add(new Entry(device.ID, device.FriendlyName));
				device.Dispose();
			}
		}
		catch
		{
		}
		return result;
	}

	public static MMDevice? FindById(string deviceId)
	{
		try
		{
			using MMDeviceEnumerator enumerator = new MMDeviceEnumerator();
			foreach (MMDevice device in enumerator.EnumerateAudioEndPoints(DataFlow.Capture, DeviceState.Active))
			{
				if (device.ID == deviceId)
				{
					return device;
				}
				device.Dispose();
			}
		}
		catch
		{
		}
		return null;
	}
}
