using System;
using System.Runtime.InteropServices;

namespace EchoNav.Nav;

public static class KeyboardInput
{
	private struct KeyboardInputData
	{
		public ushort VirtualKey;

		public ushort ScanCode;

		public uint Flags;

		public uint Time;

		public nint ExtraInfo;
	}

	private struct InputUnion
	{
		public uint Type;

		public KeyboardInputData Keyboard;

		private readonly int padding1;

		private readonly int padding2;
	}

	public const ushort ScanW = 17;

	public const ushort ScanA = 30;

	public const ushort ScanS = 31;

	public const ushort ScanD = 32;

	private const uint InputKeyboard = 1u;

	private const uint KeyEventKeyUp = 2u;

	private const uint KeyEventScanCode = 8u;

	public static bool IsGameFocused
	{
		get
		{
			nint foreground = GetForegroundWindow();
			if (foreground == IntPtr.Zero)
			{
				return false;
			}
			GetWindowThreadProcessId(foreground, out var processId);
			return processId == (uint)Environment.ProcessId;
		}
	}

	[DllImport("user32.dll", SetLastError = true)]
	private static extern uint SendInput(uint count, [In] InputUnion[] inputs, int size);

	[DllImport("user32.dll")]
	private static extern nint GetForegroundWindow();

	[DllImport("user32.dll")]
	private static extern uint GetWindowThreadProcessId(nint hWnd, out uint processId);

	public static void Press(ushort scanCode)
	{
		Send(scanCode, keyUp: false);
	}

	public static void Release(ushort scanCode)
	{
		Send(scanCode, keyUp: true);
	}

	private static void Send(ushort scanCode, bool keyUp)
	{
		InputUnion input = new InputUnion
		{
			Type = 1u,
			Keyboard = new KeyboardInputData
			{
				VirtualKey = 0,
				ScanCode = scanCode,
				Flags = (uint)(8 | (keyUp ? 2 : 0)),
				Time = 0u,
				ExtraInfo = IntPtr.Zero
			}
		};
		SendInput(1u, new InputUnion[1] { input }, Marshal.SizeOf<InputUnion>());
	}
}
