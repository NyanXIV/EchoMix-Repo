using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using Dalamud.Plugin.Services;

namespace EchoMix.Plugin.Ipc;

public static class AudioHostLauncher
{
	public static async Task ConnectOrLaunchAsync(AudioHostClient client, string pluginAssemblyDirectory, string pluginConfigDirectory, IPluginLog log)
	{
		if (await client.TryConnectAsync(TimeSpan.FromMilliseconds(300L)))
		{
			return;
		}
		string exePath = ResolveAudioHostPath(pluginAssemblyDirectory, log);
		if (exePath != null)
		{
			try
			{
				log.Debug("[EchoMix] Launching AudioHost: " + exePath, Array.Empty<object>());
				Process.Start(new ProcessStartInfo
				{
					FileName = exePath,
					Arguments = $"\"{pluginConfigDirectory}\" {Environment.ProcessId}",
					UseShellExecute = false,
					CreateNoWindow = true
				});
			}
			catch (Exception ex)
			{
				log.Error(ex, "[EchoMix] Failed to launch AudioHost.exe", Array.Empty<object>());
			}
		}
		for (int attempt = 0; attempt < 20; attempt++)
		{
			if (await client.TryConnectAsync(TimeSpan.FromMilliseconds(500L)))
			{
				return;
			}
			await Task.Delay(250);
		}
		log.Warning("[EchoMix] Gave up trying to connect to AudioHost after launch.", Array.Empty<object>());
	}

	private static string? ResolveAudioHostPath(string pluginAssemblyDirectory, IPluginLog log)
	{
		string path = Path.Combine(pluginAssemblyDirectory, "AudioHost", "EchoMix.AudioHost.exe");
		if (File.Exists(path))
		{
			return path;
		}
		log.Error("[EchoMix] AudioHost.exe not found at expected path: " + path, Array.Empty<object>());
		return null;
	}
}
