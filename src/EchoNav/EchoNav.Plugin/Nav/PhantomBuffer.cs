using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.ClientState.Statuses;
using Dalamud.Plugin.Services;
using EchoNav.Game;
using FFXIVClientStructs.FFXIV.Client.Game;

namespace EchoNav.Nav;

public sealed class PhantomBuffer(Configuration configuration, ICondition condition, IObjectTable objectTable, MovementDriver driver, MountController mount)
{
	private const float RefreshBelowSeconds = 300f;

	private const uint KnowledgeCrystalDataId = 2007457u;

	private const float CrystalReach = 4f;

	private const float ApproachRange = 40f;

	private const long ApproachTimeoutMs = 20000L;

	private const long DismountTimeoutMs = 6000L;

	private const long JobChangeTimeoutMs = 8000L;

	private const long AbilityTimeoutMs = 8000L;

	private const long VerifyTimeoutMs = 6000L;

	private const long RetryIntervalMs = 700L;

	private const long CooldownMs = 60000L;

	private readonly List<PhantomBuff> queue = new List<PhantomBuff>();

	private int step;

	private byte restoreJob;

	private long stageDeadline;

	private long nextAttemptTick;

	private long idleUntilTick;

	private bool viaInquiringMind;

	private Vector3 crystalTarget;

	public uint LastActionStatus { get; private set; }

	public PhantomBuffStage Stage { get; private set; }

	public string Detail { get; private set; } = string.Empty;

	public bool IsRunning
	{
		get
		{
			PhantomBuffStage stage = Stage;
			if ((uint)(stage - 1) <= 5u)
			{
				return true;
			}
			return false;
		}
	}

	public void Tick(Vector3 playerPosition, bool busy)
	{
		if (!configuration.PhantomBuffAtCrystals)
		{
			if (IsRunning)
			{
				Abort("Turned off mid-run.");
			}
		}
		else if (IsRunning)
		{
			Advance(playerPosition, busy);
		}
	}

	public bool TryStartNow(Vector3 playerPosition)
	{
		if (!configuration.PhantomBuffAtCrystals || IsRunning)
		{
			return false;
		}
		if (Environment.TickCount64 < idleUntilTick)
		{
			return false;
		}
		return Consider(playerPosition, allowApproach: true);
	}

	private bool Consider(Vector3 playerPosition, bool allowApproach = false)
	{
		if (!CanAct())
		{
			return false;
		}
		Vector3? crystal = NearestCrystal(playerPosition);
		if (crystal.HasValue)
		{
			Vector3 target = crystal.GetValueOrDefault();
			float distance = Vector3.Distance(target, playerPosition);
			if (distance > 4f && (!allowApproach || !(distance <= 40f)))
			{
				return false;
			}
			PhantomSnapshot state = PhantomReader.Read();
			if (!state.Available)
			{
				return false;
			}
			List<PhantomBuff> missing = Missing(state);
			if (missing.Count == 0)
			{
				return false;
			}
			restoreJob = state.CurrentJob;
			queue.Clear();
			step = 0;
			viaInquiringMind = state.LevelOf(0) >= 15;
			if (viaInquiringMind)
			{
				queue.Add(new PhantomBuff("everything", 0, "Freelancer", 15, 46606u, "Inquiring Mind", 0u));
			}
			else
			{
				queue.AddRange(missing);
			}
			Detail = (viaInquiringMind ? "Topping up buffs with Inquiring Mind..." : $"Topping up {missing.Count} buff{((missing.Count == 1) ? string.Empty : "s")}...");
			if (distance > 4f)
			{
				crystalTarget = target;
				Stage = PhantomBuffStage.Approaching;
				Detail = "Stepping over to the crystal...";
				stageDeadline = Environment.TickCount64 + 20000;
				driver.SuppressMount = true;
				driver.Start([target], 2f, "the knowledge crystal");
				return true;
			}
			BeginBuffing();
			return true;
		}
		return false;
	}

	private void TickApproaching(Vector3 playerPosition)
	{
		if (Vector3.Distance(crystalTarget, playerPosition) <= 4f)
		{
			driver.Stop();
			driver.SuppressMount = false;
			BeginBuffing();
		}
		else if (Environment.TickCount64 > stageDeadline || driver.Status == MovementStatus.Blocked)
		{
			Abort("Couldn't get to the crystal.");
		}
	}

	private void BeginBuffing()
	{
		if (mount.IsMounted)
		{
			Stage = PhantomBuffStage.Dismounting;
			Detail = "Dismounting...";
			stageDeadline = Environment.TickCount64 + 6000;
			nextAttemptTick = 0L;
		}
		else
		{
			Stage = PhantomBuffStage.SwitchingJob;
			Detail = (viaInquiringMind ? "Topping up buffs with Inquiring Mind..." : "Topping up buffs...");
			stageDeadline = Environment.TickCount64 + 8000;
			nextAttemptTick = 0L;
		}
	}

	private void TickDismounting()
	{
		if (!mount.IsMounted)
		{
			BeginBuffing();
		}
		else if (Environment.TickCount64 > stageDeadline)
		{
			Abort("Couldn't dismount.");
		}
		else
		{
			mount.TryDismount();
		}
	}

	private List<PhantomBuff> Missing(PhantomSnapshot state)
	{
		Dictionary<uint, float> statuses = Statuses();
		List<PhantomBuff> missing = new List<PhantomBuff>();
		PhantomBuff[] buffs = PhantomJobs.Buffs;
		foreach (PhantomBuff buff in buffs)
		{
			if (state.LevelOf(buff.JobId) >= buff.JobLevel && (!statuses.TryGetValue(buff.StatusId, out var remaining) || remaining < 300f))
			{
				missing.Add(buff);
			}
		}
		return missing;
	}

	private void Advance(Vector3 playerPosition, bool busy)
	{
		if (busy)
		{
			Abort("Something else needed the character.");
			return;
		}
		if (Stage != PhantomBuffStage.Approaching)
		{
			Vector3? near = NearestCrystal(playerPosition);
			if (!near.HasValue || Vector3.Distance(near.Value, playerPosition) > 4f)
			{
				Abort("Moved away from the crystal.");
				return;
			}
		}
		if (condition[(ConditionFlag)26])
		{
			Abort("Combat started.");
			return;
		}
		switch (Stage)
		{
		case PhantomBuffStage.Approaching:
			TickApproaching(playerPosition);
			break;
		case PhantomBuffStage.Dismounting:
			TickDismounting();
			break;
		case PhantomBuffStage.SwitchingJob:
			TickSwitching();
			break;
		case PhantomBuffStage.UsingAbility:
			TickUsing();
			break;
		case PhantomBuffStage.Verifying:
			TickVerifying();
			break;
		case PhantomBuffStage.Restoring:
			TickRestoring();
			break;
		}
	}

	private void TickSwitching()
	{
		byte wanted = queue[step].JobId;
		PhantomSnapshot state = PhantomReader.Read();
		if (state.Available && state.CurrentJob == wanted)
		{
			Stage = PhantomBuffStage.UsingAbility;
			Detail = "Using " + queue[step].ActionName + "...";
			stageDeadline = Environment.TickCount64 + 8000;
			nextAttemptTick = 0L;
		}
		else if (Environment.TickCount64 > stageDeadline)
		{
			Abort("Couldn't switch to Phantom " + PhantomJobs.NameOf(wanted) + ".");
		}
		else if (Environment.TickCount64 >= nextAttemptTick)
		{
			nextAttemptTick = Environment.TickCount64 + 700;
			PhantomReader.ChangeJob(wanted);
		}
	}

	private unsafe void TickUsing()
	{
		if (Environment.TickCount64 > stageDeadline)
		{
			Abort($"{queue[step].ActionName} was never usable (status {LastActionStatus}).");
		}
		else
		{
			if (Environment.TickCount64 < nextAttemptTick)
			{
				return;
			}
			nextAttemptTick = Environment.TickCount64 + 700;
			ActionManager* manager = ActionManager.Instance();
			if (manager != null)
			{
				LastActionStatus = ((ActionManager)manager).GetActionStatus((ActionType)1, queue[step].ActionId, 3758096384uL, true, true, (uint*)null);
				if (LastActionStatus == 0 && ((ActionManager)manager).UseAction((ActionType)1, queue[step].ActionId, 3758096384uL, 0u, (UseActionMode)0, 0u, (bool*)null))
				{
					Stage = PhantomBuffStage.Verifying;
					Detail = "Waiting for " + queue[step].Name + "...";
					stageDeadline = Environment.TickCount64 + 6000;
				}
			}
		}
	}

	private void TickVerifying()
	{
		Dictionary<uint, float> statuses = Statuses();
		if (viaInquiringMind ? PhantomJobs.Buffs.Any((PhantomBuff b) => Fresh(statuses, b.StatusId)) : Fresh(statuses, queue[step].StatusId))
		{
			if (++step < queue.Count)
			{
				Stage = PhantomBuffStage.SwitchingJob;
				Detail = "Switching to Phantom " + PhantomJobs.NameOf(queue[step].JobId) + "...";
				stageDeadline = Environment.TickCount64 + 8000;
				nextAttemptTick = 0L;
			}
			else
			{
				BeginRestore("Buffed.");
			}
		}
		else if (Environment.TickCount64 > stageDeadline)
		{
			Abort(queue[step].Name + " never appeared - was that a knowledge crystal?");
		}
	}

	private void TickRestoring()
	{
		PhantomSnapshot state = PhantomReader.Read();
		if (state.Available && state.CurrentJob == restoreJob)
		{
			Stage = PhantomBuffStage.Done;
			idleUntilTick = Environment.TickCount64 + 60000;
		}
		else if (Environment.TickCount64 > stageDeadline)
		{
			Stage = PhantomBuffStage.Failed;
			Detail = "Buffed, but couldn't switch back to Phantom " + PhantomJobs.NameOf(restoreJob) + ".";
			idleUntilTick = Environment.TickCount64 + 60000;
		}
		else if (Environment.TickCount64 >= nextAttemptTick)
		{
			nextAttemptTick = Environment.TickCount64 + 700;
			PhantomReader.ChangeJob(restoreJob);
		}
	}

	private void BeginRestore(string detail)
	{
		Detail = detail;
		Stage = PhantomBuffStage.Restoring;
		stageDeadline = Environment.TickCount64 + 8000;
		nextAttemptTick = 0L;
	}

	private void Abort(string reason)
	{
		Detail = reason;
		if (Stage == PhantomBuffStage.Approaching)
		{
			driver.Stop();
			driver.SuppressMount = false;
		}
		PhantomSnapshot state = PhantomReader.Read();
		if (state.Available && state.CurrentJob != restoreJob && !condition[(ConditionFlag)26])
		{
			BeginRestore(reason);
			return;
		}
		Stage = PhantomBuffStage.Failed;
		idleUntilTick = Environment.TickCount64 + 60000;
	}

	private static bool Fresh(IReadOnlyDictionary<uint, float> statuses, uint statusId)
	{
		if (statuses.TryGetValue(statusId, out var remaining))
		{
			return remaining > 300f;
		}
		return false;
	}

	private Dictionary<uint, float> Statuses()
	{
		Dictionary<uint, float> result = new Dictionary<uint, float>();
		IPlayerCharacter player = objectTable.LocalPlayer;
		if (player == null)
		{
			return result;
		}
		foreach (IStatus status in ((IBattleChara)player).StatusList)
		{
			if (status != null && status.StatusId != 0)
			{
				result[status.StatusId] = status.RemainingTime;
			}
		}
		return result;
	}

	private Vector3? NearestCrystal(Vector3 playerPosition)
	{
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_002a: Invalid comparison between Unknown and I4
		Vector3? best = null;
		float bestDistance = float.MaxValue;
		foreach (IGameObject obj in (IEnumerable<IGameObject>)objectTable)
		{
			if ((int)obj.ObjectKind == 7 && obj.BaseId == 2007457)
			{
				float distance = Vector3.Distance(obj.Position, playerPosition);
				if (!(distance >= bestDistance))
				{
					bestDistance = distance;
					best = obj.Position;
				}
			}
		}
		return best;
	}

	private bool CanAct()
	{
		if (!condition[(ConditionFlag)26] && !condition[(ConditionFlag)27] && !condition[(ConditionFlag)45] && !condition[(ConditionFlag)25])
		{
			return !condition[(ConditionFlag)2];
		}
		return false;
	}
}
