using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Dalamud.Bindings.ImGui;
using Dalamud.Plugin;

namespace EchoMix.Plugin;

public static class SystemDiagnostics
{
	private struct RECT
	{
		public int left;

		public int top;

		public int right;

		public int bottom;
	}

	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
	private struct MONITORINFOEX
	{
		public int cbSize;

		public RECT rcMonitor;

		public RECT rcWork;

		public uint dwFlags;

		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
		public string szDevice;
	}

	[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Auto)]
	private struct DISPLAY_DEVICE
	{
		public int cb;

		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
		public string DeviceName;

		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
		public string DeviceString;

		public int StateFlags;

		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
		public string DeviceID;

		[MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
		public string DeviceKey;
	}

	private const int SM_CXSCREEN = 0;

	private const int SM_CYSCREEN = 1;

	private const int SM_CMONITORS = 80;

	private const uint MONITOR_DEFAULTTONEAREST = 2u;

	private const int MDT_EFFECTIVE_DPI = 0;

	public static string Capture(float uiScale)
	{
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		List<string> lines = new List<string>();
		try
		{
			ImGuiIOPtr io = ImGui.GetIO();
			lines.Add($"Game render resolution: {(int)((ImGuiIOPtr)(ref io)).DisplaySize.X}x{(int)((ImGuiIOPtr)(ref io)).DisplaySize.Y}");
			lines.Add($"Multi-viewport (\"drag windows out of Dalamud\") enabled: {((Enum)((ImGuiIOPtr)(ref io)).ConfigFlags).HasFlag((Enum)(object)(ImGuiConfigFlags)1024)}");
			lines.Add($"Dalamud Global Font Scale: {((ImGuiIOPtr)(ref io)).FontGlobalScale * 100f:0}%");
		}
		catch (Exception ex)
		{
			lines.Add("(couldn't read ImGui display info: " + ex.Message + ")");
		}
		lines.Add($"EchoMix UI Scale: {uiScale:0.00}x");
		try
		{
			IDalamudPluginInterface pi = Plugin.PluginInterface;
			lines.Add($"Dalamud version: {typeof(IDalamudPluginInterface).Assembly.GetName().Version}");
			lines.Add($"Dalamud default font size: {pi.UiBuilder.FontDefaultSizePx:0.#}px");
			lines.Add($"Loaded as dev plugin: {pi.IsDev}");
			lines.Add("Dalamud UI language: " + pi.UiLanguage);
		}
		catch (Exception ex2)
		{
			lines.Add("(couldn't read Dalamud info: " + ex2.Message + ")");
		}
		try
		{
			int monitorWidth = GetSystemMetrics(0);
			int monitorHeight = GetSystemMetrics(1);
			int monitorCount = GetSystemMetrics(80);
			lines.Add($"Primary monitor resolution: {monitorWidth}x{monitorHeight}");
			lines.Add($"Monitor count: {monitorCount}");
		}
		catch (Exception ex3)
		{
			lines.Add("(couldn't read monitor info: " + ex3.Message + ")");
		}
		try
		{
			int dpi = GetDpiForSystem();
			lines.Add($"Windows display scale: {(double)dpi / 96.0 * 100.0:0}%");
		}
		catch (Exception ex4)
		{
			lines.Add("(couldn't read DPI: " + ex4.Message + ")");
		}
		try
		{
			nint hMonitor = MonitorFromWindow(Process.GetCurrentProcess().MainWindowHandle, 2u);
			MONITORINFOEX info = new MONITORINFOEX
			{
				cbSize = Marshal.SizeOf<MONITORINFOEX>()
			};
			if (GetMonitorInfo(hMonitor, ref info))
			{
				int width = info.rcMonitor.right - info.rcMonitor.left;
				int height = info.rcMonitor.bottom - info.rcMonitor.top;
				lines.Add($"Game's own monitor resolution: {width}x{height} ({info.szDevice})");
			}
			if (GetDpiForMonitor(hMonitor, 0, out var dpiX, out var _) == 0)
			{
				lines.Add($"Game's own monitor display scale: {(double)dpiX / 96.0 * 100.0:0}%");
			}
		}
		catch (Exception ex5)
		{
			lines.Add("(couldn't read game window's monitor info: " + ex5.Message + ")");
		}
		try
		{
			string gpu = GetPrimaryGpuDescription();
			if (!string.IsNullOrEmpty(gpu))
			{
				lines.Add("GPU: " + gpu);
			}
		}
		catch (Exception ex6)
		{
			lines.Add("(couldn't read GPU info: " + ex6.Message + ")");
		}
		lines.Add("OS: " + Environment.OSVersion.VersionString);
		return string.Join("\n", lines);
	}

	private static string? GetPrimaryGpuDescription()
	{
		DISPLAY_DEVICE device = new DISPLAY_DEVICE
		{
			cb = Marshal.SizeOf<DISPLAY_DEVICE>()
		};
		if (!EnumDisplayDevices(null, 0u, ref device, 0u))
		{
			return null;
		}
		return device.DeviceString;
	}

	[DllImport("user32.dll")]
	private static extern int GetSystemMetrics(int nIndex);

	[DllImport("user32.dll", CharSet = CharSet.Auto)]
	private static extern bool EnumDisplayDevices(string? lpDevice, uint iDevNum, ref DISPLAY_DEVICE lpDisplayDevice, uint dwFlags);

	[DllImport("user32.dll")]
	private static extern int GetDpiForSystem();

	[DllImport("user32.dll")]
	private static extern nint MonitorFromWindow(nint hwnd, uint dwFlags);

	[DllImport("user32.dll", CharSet = CharSet.Auto)]
	private static extern bool GetMonitorInfo(nint hMonitor, ref MONITORINFOEX lpmi);

	[DllImport("shcore.dll")]
	private static extern int GetDpiForMonitor(nint hMonitor, int dpiType, out uint dpiX, out uint dpiY);
}
