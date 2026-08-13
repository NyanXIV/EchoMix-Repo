using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game.Control;
using FFXIVClientStructs.FFXIV.Client.Game.Object;

namespace EchoNav.Nav;

public sealed class CofferCollector(Configuration configuration, ICondition condition, IObjectTable objectTable, MovementDriver driver)
{
	private const float DetourBudget = 25f;

	private const float InteractReach = 3f;

	private const long ApproachTimeoutMs = 15000L;

	private const long OpenTimeoutMs = 8000L;

	private const long InteractRetryMs = 600L;

	private const long GiveUpForMs = 120000L;

	private readonly Dictionary<ulong, long> giveUpUntil = new Dictionary<ulong, long>();

	private ulong targetId;

	private uint targetDataId;

	private Vector3 targetPosition;

	private long stageDeadline;

	private long nextInteractTick;

	public CofferStage Stage { get; private set; }

	public string Detail { get; private set; } = string.Empty;

	public int Collected { get; private set; }

	public bool IsRunning
	{
		get
		{
			CofferStage stage = Stage;
			if ((uint)(stage - 1) <= 1u)
			{
				return true;
			}
			return false;
		}
	}

	public bool TryStartNow(Vector3 playerPosition)
	{
		if (!configuration.CollectCoffers || IsRunning || !CanAct())
		{
			return false;
		}
		IGameObject coffer = Nearest(playerPosition);
		if (coffer == null)
		{
			return false;
		}
		targetId = coffer.GameObjectId;
		targetDataId = coffer.BaseId;
		targetPosition = coffer.Position;
		Stage = CofferStage.Approaching;
		Detail = "Grabbing a coffer...";
		stageDeadline = Environment.TickCount64 + 15000;
		driver.SuppressMount = true;
		driver.Start([coffer.Position], 1.8000001f, "a coffer");
		return true;
	}

	public void Tick(Vector3 playerPosition)
	{
		if (!IsRunning)
		{
			return;
		}
		if (!configuration.CollectCoffers || condition[(ConditionFlag)26])
		{
			Abandon("Left it.");
			return;
		}
		switch (Stage)
		{
		case CofferStage.Approaching:
			TickApproaching(playerPosition);
			break;
		case CofferStage.Opening:
			TickOpening();
			break;
		}
	}

	private void TickApproaching(Vector3 playerPosition)
	{
		if (Find(targetId) == null)
		{
			Finish(collected: false);
		}
		else if (Vector3.Distance(targetPosition, playerPosition) <= 3f)
		{
			driver.Stop();
			driver.SuppressMount = false;
			Stage = CofferStage.Opening;
			stageDeadline = Environment.TickCount64 + 8000;
			nextInteractTick = 0L;
		}
		else if (Environment.TickCount64 > stageDeadline || driver.Status == MovementStatus.Blocked)
		{
			Abandon("Couldn't reach it.");
		}
	}

	private void TickOpening()
	{
		IGameObject coffer = Find(targetId);
		if (coffer == null)
		{
			Plugin.Log.Information($"[EchoNav] Opened a coffer, data id {targetDataId}", Array.Empty<object>());
			Finish(collected: true);
		}
		else if (Environment.TickCount64 > stageDeadline)
		{
			Abandon("Wouldn't open.");
		}
		else if (condition[(ConditionFlag)4])
		{
			Detail = "Getting off to open it...";
			driver.Dismount();
		}
		else if (Environment.TickCount64 >= nextInteractTick)
		{
			nextInteractTick = Environment.TickCount64 + 600;
			Interact(coffer);
		}
	}

	private unsafe static void Interact(IGameObject coffer)
	{
		try
		{
			GameObject* native = (GameObject*)coffer.Address;
			if (native != null)
			{
				((TargetSystem)TargetSystem.Instance()).InteractWithObject(native, true);
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.Warning(ex, "[EchoNav] Could not interact with a coffer", Array.Empty<object>());
		}
	}

	private IGameObject? Nearest(Vector3 playerPosition)
	{
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Invalid comparison between Unknown and I4
		IGameObject best = null;
		float bestDistance = 25f;
		long now = Environment.TickCount64;
		foreach (IGameObject obj in (IEnumerable<IGameObject>)objectTable)
		{
			if ((int)obj.ObjectKind == 4 && (!giveUpUntil.TryGetValue(obj.GameObjectId, out var until) || now >= until))
			{
				float distance = Vector3.Distance(obj.Position, playerPosition);
				if (!(distance >= bestDistance))
				{
					bestDistance = distance;
					best = obj;
				}
			}
		}
		return best;
	}

	private IGameObject? Find(ulong id)
	{
		foreach (IGameObject obj in (IEnumerable<IGameObject>)objectTable)
		{
			if (obj.GameObjectId == id)
			{
				return obj;
			}
		}
		return null;
	}

	private void Finish(bool collected)
	{
		if (collected)
		{
			Collected++;
		}
		driver.Stop();
		driver.SuppressMount = false;
		Stage = CofferStage.Done;
		Detail = string.Empty;
	}

	private void Abandon(string reason)
	{
		driver.Stop();
		driver.SuppressMount = false;
		giveUpUntil[targetId] = Environment.TickCount64 + 120000;
		Stage = CofferStage.Failed;
		Detail = reason;
	}

	private bool CanAct()
	{
		if (!condition[(ConditionFlag)26] && !condition[(ConditionFlag)45] && !condition[(ConditionFlag)25])
		{
			return !condition[(ConditionFlag)2];
		}
		return false;
	}
}
