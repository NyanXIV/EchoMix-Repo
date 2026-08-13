using System.IO;
using EchoMix.AudioHost.Playlists;

namespace EchoMix.AudioHost.Broadcast;

public static class SongRequestLimits
{
	private const long MaxFileSizeBytes = 20971520L;

	public static bool IsSupported(string filePath)
	{
		return TrackImporter.IsSupported(filePath);
	}

	public static bool ExceedsMaxSize(string filePath)
	{
		return new FileInfo(filePath).Length > 20971520;
	}

	public static bool ExceedsMaxSize(long fileSizeBytes)
	{
		return fileSizeBytes > 20971520;
	}
}
