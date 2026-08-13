using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;

namespace EchoMix.AudioHost.Audio.ExternalInput;

public static class CapturableProcesses
{
	public sealed record Entry(string ProcessName, string DisplayName);

	public static List<Entry> List()
	{
		List<Entry> result = new List<Entry>();
		try
		{
			HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			Process[] processes = Process.GetProcesses();
			foreach (Process process in processes)
			{
				try
				{
					if (process.MainWindowHandle != IntPtr.Zero)
					{
						string title = process.MainWindowTitle;
						if (!string.IsNullOrWhiteSpace(title) && seen.Add(process.ProcessName))
						{
							result.Add(new Entry(process.ProcessName, title + " (" + process.ProcessName + ".exe)"));
						}
					}
				}
				catch
				{
				}
				finally
				{
					process.Dispose();
				}
			}
		}
		catch
		{
		}
		return result.OrderBy<Entry, string>((Entry e) => e.DisplayName, StringComparer.OrdinalIgnoreCase).ToList();
	}
}
