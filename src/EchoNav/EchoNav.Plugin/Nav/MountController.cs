using System;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace EchoNav.Nav;

public sealed class MountController(ICondition condition, Configuration configuration)
{
	private const uint MountRouletteActionId = 9u;

	public const long MountTimeoutMs = 4000L;

	private const long RetryIntervalMs = 700L;

	private long lastAttemptTick;

	private const uint DismountActionId = 23u;

	public uint LastStatus { get; private set; }

	public bool IsMounted
	{
		get
		{
			if (!condition[(ConditionFlag)4])
			{
				return condition[(ConditionFlag)10];
			}
			return true;
		}
	}

	public bool CanTryMount
	{
		get
		{
			if (!IsMounted && !condition[(ConditionFlag)26] && !condition[(ConditionFlag)27] && !condition[(ConditionFlag)45] && !condition[(ConditionFlag)64])
			{
				return !condition[(ConditionFlag)2];
			}
			return false;
		}
	}

	public unsafe bool TryMount()
	{
		long now = Environment.TickCount64;
		if (now - lastAttemptTick < 700)
		{
			return false;
		}
		lastAttemptTick = now;
		try
		{
			ActionManager* manager = ActionManager.Instance();
			if (manager == null)
			{
				return false;
			}
			uint chosen = configuration.MountId;
			if (chosen != 0)
			{
				LastStatus = ((ActionManager)manager).GetActionStatus((ActionType)13, chosen, 3758096384uL, true, true, (uint*)null);
				if (LastStatus == 0)
				{
					return ((ActionManager)manager).UseAction((ActionType)13, chosen, 3758096384uL, 0u, (UseActionMode)0, 0u, (bool*)null);
				}
			}
			LastStatus = ((ActionManager)manager).GetActionStatus((ActionType)5, 9u, 3758096384uL, true, true, (uint*)null);
			if (LastStatus != 0)
			{
				return false;
			}
			return ((ActionManager)manager).UseAction((ActionType)5, 9u, 3758096384uL, 0u, (UseActionMode)0, 0u, (bool*)null);
		}
		catch (Exception ex)
		{
			Plugin.Log.Warning(ex, "[EchoNav] Mount attempt failed", Array.Empty<object>());
			return false;
		}
	}

	public unsafe bool TryDismount()
	{
		if (!IsMounted)
		{
			return true;
		}
		long now = Environment.TickCount64;
		if (now - lastAttemptTick < 700)
		{
			return false;
		}
		lastAttemptTick = now;
		try
		{
			ActionManager* manager = ActionManager.Instance();
			if (manager == null)
			{
				return false;
			}
			LastStatus = ((ActionManager)manager).GetActionStatus((ActionType)5, 23u, 3758096384uL, true, true, (uint*)null);
			return LastStatus == 0 && ((ActionManager)manager).UseAction((ActionType)5, 23u, 3758096384uL, 0u, (UseActionMode)0, 0u, (bool*)null);
		}
		catch (Exception ex)
		{
			Plugin.Log.Warning(ex, "[EchoNav] Dismount attempt failed", Array.Empty<object>());
			return false;
		}
	}

	public void Reset()
	{
		lastAttemptTick = 0L;
	}
}
