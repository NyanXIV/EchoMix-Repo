using System;
using System.Numerics;
using Dalamud.Hooking;
using Dalamud.Plugin.Services;

namespace EchoNav.Nav;

public sealed class MovementOverride : IDisposable
{
	private unsafe delegate void RMIWalkDelegate(void* self, float* sumLeft, float* sumForward, float* sumTurnLeft, byte* haveBackwardOrStrafe, byte* a6, byte bAdditiveUnk);

	private unsafe delegate bool RMIWalkIsInputEnabledDelegate(void* self);

	private const string RmiWalkSignature = "E8 ?? ?? ?? ?? 80 7B 3E 00 48 8D 3D";

	private const string InputEnabled1Signature = "E8 ?? ?? ?? ?? 84 C0 75 10 38 43 3C";

	private const string InputEnabled2Signature = "E8 ?? ?? ?? ?? 84 C0 75 03 88 47 3F";

	private readonly Hook<RMIWalkDelegate>? rmiWalkHook;

	private readonly Hook<RMIWalkIsInputEnabledDelegate>? inputEnabled1Hook;

	private readonly Hook<RMIWalkIsInputEnabledDelegate>? inputEnabled2Hook;

	public bool Available { get; }

	public string UnavailableReason { get; } = string.Empty;

	public bool Enabled { get; set; }

	public long LastPlayerInputTick { get; private set; }

	public Vector2 Direction { get; set; }

	public unsafe MovementOverride(IGameInteropProvider interop, ISigScanner sigScanner)
	{
		try
		{
			nint rmiWalk = sigScanner.ScanText("E8 ?? ?? ?? ?? 80 7B 3E 00 48 8D 3D");
			nint inputEnabled1 = sigScanner.ScanText("E8 ?? ?? ?? ?? 84 C0 75 10 38 43 3C");
			nint inputEnabled2 = sigScanner.ScanText("E8 ?? ?? ?? ?? 84 C0 75 03 88 47 3F");
			rmiWalkHook = interop.HookFromAddress<RMIWalkDelegate>((IntPtr)rmiWalk, (RMIWalkDelegate)RMIWalkDetour, (HookBackend)0);
			inputEnabled1Hook = interop.HookFromAddress<RMIWalkIsInputEnabledDelegate>((IntPtr)inputEnabled1, (RMIWalkIsInputEnabledDelegate)InputEnabled1Detour, (HookBackend)0);
			inputEnabled2Hook = interop.HookFromAddress<RMIWalkIsInputEnabledDelegate>((IntPtr)inputEnabled2, (RMIWalkIsInputEnabledDelegate)InputEnabled2Detour, (HookBackend)0);
			rmiWalkHook.Enable();
			inputEnabled1Hook.Enable();
			inputEnabled2Hook.Enable();
			Available = true;
		}
		catch (Exception ex)
		{
			Available = false;
			UnavailableReason = ex.Message;
			Plugin.Log.Warning(ex, "[EchoNav] Movement hook unavailable - falling back to key input", Array.Empty<object>());
		}
	}

	private unsafe void RMIWalkDetour(void* self, float* sumLeft, float* sumForward, float* sumTurnLeft, byte* haveBackwardOrStrafe, byte* a6, byte bAdditiveUnk)
	{
		rmiWalkHook.Original(self, sumLeft, sumForward, sumTurnLeft, haveBackwardOrStrafe, a6, bAdditiveUnk);
		if (Enabled)
		{
			if (*sumLeft != 0f || *sumForward != 0f)
			{
				LastPlayerInputTick = Environment.TickCount64;
				return;
			}
			*sumLeft = Direction.X;
			*sumForward = Direction.Y;
		}
	}

	private unsafe bool InputEnabled1Detour(void* self)
	{
		if (!Enabled)
		{
			return inputEnabled1Hook.Original(self);
		}
		return true;
	}

	private unsafe bool InputEnabled2Detour(void* self)
	{
		if (!Enabled)
		{
			return inputEnabled2Hook.Original(self);
		}
		return true;
	}

	public void Dispose()
	{
		Enabled = false;
		rmiWalkHook?.Dispose();
		inputEnabled1Hook?.Dispose();
		inputEnabled2Hook?.Dispose();
	}
}
