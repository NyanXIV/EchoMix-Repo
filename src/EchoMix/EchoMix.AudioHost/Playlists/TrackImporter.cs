using System;
using System.IO;
using EchoMix.AudioHost.Audio;
using NAudio.Wave;

namespace EchoMix.AudioHost.Playlists;

public static class TrackImporter
{
	private static readonly string[] SupportedExtensions = new string[7] { ".mp3", ".wav", ".wma", ".aac", ".m4a", ".flac", ".ogg" };

	private const long MaxFileSizeBytes = 104857600L;

	public static bool IsSupported(string filePath)
	{
		return SupportedExtensions.Contains(Path.GetExtension(filePath).ToLowerInvariant());
	}

	public static bool ExceedsMaxSize(string filePath)
	{
		return new FileInfo(filePath).Length > 104857600;
	}

	public static Track Import(string sourceFilePath, string libraryDir)
	{
		if (!IsSupported(sourceFilePath))
		{
			throw new NotSupportedException("Unsupported audio format: " + Path.GetExtension(sourceFilePath));
		}
		if (ExceedsMaxSize(sourceFilePath))
		{
			throw new NotSupportedException($"File is too large (over {100L} MB): {Path.GetFileName(sourceFilePath)}");
		}
		string fileName = Path.GetFileName(sourceFilePath);
		string baseName = Path.GetFileNameWithoutExtension(fileName);
		string ext = Path.GetExtension(fileName);
		string destPath = Path.Combine(libraryDir, fileName);
		int suffix = 1;
		while (File.Exists(destPath))
		{
			destPath = Path.Combine(libraryDir, $"{baseName} ({suffix++}){ext}");
		}
		File.Copy(sourceFilePath, destPath);
		double durationSeconds;
		using (WaveStream probe = AudioReaderFactory.Open(destPath))
		{
			durationSeconds = probe.TotalTime.TotalSeconds;
		}
		return new Track
		{
			Title = Path.GetFileNameWithoutExtension(destPath),
			FilePath = destPath,
			DurationSeconds = durationSeconds
		};
	}
}
