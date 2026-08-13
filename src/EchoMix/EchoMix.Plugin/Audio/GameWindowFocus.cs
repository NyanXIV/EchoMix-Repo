using System;
using System.Runtime.InteropServices;

namespace EchoMix.Plugin.Audio;

public static class GameWindowFocus
{
	public static bool IsGameFocused
	{
		get
		{
			nint foregroundWindow = GetForegroundWindow();
			if (foregroundWindow == IntPtr.Zero)
			{
				return false;
			}
			GetWindowThreadProcessId(foregroundWindow, out var foregroundProcessId);
			return foregroundProcessId == (uint)Environment.ProcessId;
		}
	}

	[DllImport("user32.dll")]
	private static extern nint GetForegroundWindow();

	[DllImport("user32.dll")]
	private static extern uint GetWindowThreadProcessId(nint hWnd, out uint processId);
}
