using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game.Control;
using FFXIVClientStructs.FFXIV.Client.Game.Object;

namespace EchoNav.Nav;

public sealed class JourneyController(IObjectTable objectTable, MovementDriver driver, AethernetMenu menu, ReturnAction returnAction, PhantomBuffer buffer, CofferCollector coffers)
{
	private const long BuffTimeoutMs = 90000L;

	private JourneyStage resumeStage;

	private readonly HashSet<JourneyStage> buffOpportunitiesUsed = new HashSet<JourneyStage>();

	private const float ShardReachDistance = 4f;

	private const int InteractsBeforeClosingIn = 3;

	private int interactAttempts;

	private float reachTarget = 4f;

	private const float ArrivedAtShardDistance = 30f;

	private const float ReturnLandingDistance = 150f;

	private const long ReturnMinWaitMs = 4000L;

	private long returnFiredTick;

	private const long LandingSettleMs = 2000L;

	private long landedTick;

	private long startedTick;

	private const long DoneLingerMs = 5000L;

	private long finishedTick;

	private const long InteractRetryMs = 1200L;

	private const long OpenTimeoutMs = 12000L;

	private const long TeleportTimeoutMs = 20000L;

	private const long ReturnTimeoutMs = 25000L;

	private bool returnFired;

	private Vector3 finalDestination;

	private float arriveWithin;

	private KnownAetheryte? departureShard;

	private KnownAetheryte? arrivalShard;

	private long stageDeadline;

	private long nextInteractTick;

	private const int MaxShardApproachAttempts = 3;

	private int shardApproachAttempts;

	private TravelPlan? pendingPlan;

	private Func<Vector3, IReadOnlyList<Vector3>>? pendingReplanner;

	private const long CollectTimeoutMs = 30000L;

	public bool IsBuffing => Stage == JourneyStage.Buffing;

	public bool IsCollecting => Stage == JourneyStage.Collecting;

	public bool AnnouncesArrival { get; private set; } = true;

	public JourneyStage Stage { get; private set; }

	public string Detail { get; private set; } = string.Empty;

	public string TargetLabel { get; private set; } = string.Empty;

	public bool IsRunning
	{
		get
		{
			JourneyStage stage = Stage;
			bool flag = ((stage == JourneyStage.Idle || (uint)(stage - 10) <= 1u) ? true : false);
			return !flag;
		}
	}

	private bool TopUpBuffs(Vector3 playerPosition, JourneyStage resumeInto)
	{
		if (!buffOpportunitiesUsed.Add(resumeInto))
		{
			return false;
		}
		if (!buffer.TryStartNow(playerPosition))
		{
			return false;
		}
		resumeStage = resumeInto;
		Stage = JourneyStage.Buffing;
		Detail = "Topping up phantom buffs...";
		stageDeadline = Environment.TickCount64 + 90000;
		return true;
	}

	private void TickBuffing()
	{
		if (!buffer.IsRunning || Environment.TickCount64 > stageDeadline)
		{
			Stage = resumeStage;
		}
	}

	public void Start(TravelPlan plan, float arriveWithinYalms, string label, Func<Vector3, IReadOnlyList<Vector3>> replanner, bool announceArrival = true)
	{
		Stop();
		AnnouncesArrival = announceArrival;
		startedTick = Environment.TickCount64;
		buffOpportunitiesUsed.Clear();
		TargetLabel = label;
		Vector3 vector;
		if (plan.Route.Count <= 0)
		{
			vector = default(Vector3);
		}
		else
		{
			IReadOnlyList<Vector3> route = plan.Route;
			vector = route[route.Count - 1];
		}
		finalDestination = vector;
		arriveWithin = arriveWithinYalms;
		pendingPlan = plan;
		pendingReplanner = replanner;
		departureShard = plan.FromShard;
		arrivalShard = plan.ToShard;
		shardApproachAttempts = 0;
		interactAttempts = 0;
		reachTarget = 4f;
		if (plan.UsesTeleport)
		{
			finalDestination = plan.FinalDestination;
		}
		IPlayerCharacter localPlayer = objectTable.LocalPlayer;
		Vector3 here = ((localPlayer != null) ? ((IGameObject)localPlayer).Position : default(Vector3));
		if (!TopUpBuffs(here, JourneyStage.Starting))
		{
			BeginFirstLeg();
		}
	}

	private void BeginFirstLeg()
	{
		TravelPlan plan = pendingPlan;
		if ((object)plan != null)
		{
			Func<Vector3, IReadOnlyList<Vector3>> replanner = pendingReplanner;
			if (replanner != null)
			{
				if (plan.UsesReturn)
				{
					Stage = JourneyStage.Returning;
					Detail = "Returning to base camp...";
					stageDeadline = Environment.TickCount64 + 25000;
					returnFired = false;
				}
				else if (!plan.UsesTeleport)
				{
					driver.Start(plan.Route, arriveWithin, TargetLabel, replanner);
					Stage = JourneyStage.WalkingToTarget;
					Detail = "Walking the whole way.";
				}
				else
				{
					driver.Start(plan.Route, 4f, TargetLabel + " (via " + plan.FromShard.AethernetName + ")", replanner);
					Stage = JourneyStage.WalkingToShard;
					Detail = "Walking to " + plan.FromShard.AethernetName + ".";
				}
				return;
			}
		}
		Fail("Lost the travel plan.");
	}

	public void Stop()
	{
		driver.Stop();
		menu.CancelSelection();
		Stage = JourneyStage.Idle;
		Detail = string.Empty;
		departureShard = null;
		arrivalShard = null;
		landedTick = 0L;
	}

	public void Tick(Vector3 playerPosition, Func<Vector3, IReadOnlyList<Vector3>> replanner)
	{
		if (Stage != JourneyStage.Idle && driver.LastCancelledTick > startedTick)
		{
			Stop();
			Stage = JourneyStage.Idle;
			Detail = "Cancelled - you took the controls.";
			return;
		}
		if (Stage == JourneyStage.Done && Environment.TickCount64 - finishedTick >= 5000)
		{
			Stop();
			return;
		}
		switch (Stage)
		{
		case JourneyStage.Returning:
			TickReturning(playerPosition, replanner);
			break;
		case JourneyStage.WalkingToShard:
			TickWalkingToShard(playerPosition);
			break;
		case JourneyStage.OpeningShard:
			TickOpeningShard(playerPosition);
			break;
		case JourneyStage.Teleporting:
			TickTeleporting();
			break;
		case JourneyStage.WaitingForArrival:
			TickWaitingForArrival(playerPosition, replanner);
			break;
		case JourneyStage.Buffing:
			TickBuffing();
			break;
		case JourneyStage.Collecting:
			TickCollecting(replanner);
			break;
		case JourneyStage.Starting:
			BeginFirstLeg();
			break;
		case JourneyStage.WalkingToTarget:
			TickWalkingToTarget(playerPosition);
			break;
		}
	}

	private void TickReturning(Vector3 playerPosition, Func<Vector3, IReadOnlyList<Vector3>> replanner)
	{
		if (departureShard == null)
		{
			Fail("Lost track of base camp.");
			return;
		}
		float flat = new Vector2(departureShard.Position.X - playerPosition.X, departureShard.Position.Z - playerPosition.Z).Length();
		if (returnFired && Environment.TickCount64 - returnFiredTick >= 4000 && flat <= 150f)
		{
			if (!TopUpBuffs(playerPosition, JourneyStage.Returning))
			{
				if (arrivalShard == null)
				{
					driver.Start(replanner(finalDestination), arriveWithin, TargetLabel, replanner);
					Stage = JourneyStage.WalkingToTarget;
					Detail = "Walking from base camp.";
				}
				else
				{
					Stage = JourneyStage.WalkingToShard;
					Detail = "Heading to the base camp aetheryte for " + arrivalShard.AethernetName + ".";
					driver.Start([departureShard.Position], 2f, departureShard.AethernetName);
				}
			}
		}
		else if (Environment.TickCount64 > stageDeadline)
		{
			Fail("Occult Return didn't land us at base camp.");
		}
		else if (!returnFired)
		{
			returnFired = true;
			returnFiredTick = Environment.TickCount64;
			if (!returnAction.Use())
			{
				Fail($"Occult Return was refused (status {returnAction.LastStatus}).");
			}
		}
	}

	private void TickWalkingToShard(Vector3 playerPosition)
	{
		if (departureShard == null)
		{
			Fail("Lost track of the departure shard.");
			return;
		}
		float flat = new Vector2(departureShard.Position.X - playerPosition.X, departureShard.Position.Z - playerPosition.Z).Length();
		if (flat <= reachTarget)
		{
			driver.Stop();
			interactAttempts = 0;
			Stage = JourneyStage.OpeningShard;
			Detail = "Opening the aethernet menu...";
			stageDeadline = Environment.TickCount64 + 12000;
			nextInteractTick = 0L;
		}
		else
		{
			if (driver.IsRunning && GrabCoffer(playerPosition, JourneyStage.WalkingToShard))
			{
				return;
			}
			if (driver.Status == MovementStatus.Blocked)
			{
				Fail("Couldn't reach " + departureShard.AethernetName + ": " + driver.StatusDetail);
			}
			else if (!driver.IsRunning)
			{
				if (++shardApproachAttempts > 3)
				{
					Fail($"Stopped {flat:F0}y short of {departureShard.AethernetName}.");
				}
				else
				{
					Detail = $"Closing the last {flat:F0}y to the shard...";
					driver.Start([departureShard.Position], 2f, departureShard.AethernetName);
				}
			}
		}
	}

	private void TickOpeningShard(Vector3 playerPosition)
	{
		if (menu.IsOpen)
		{
			Stage = JourneyStage.Teleporting;
			Detail = "Selecting " + arrivalShard?.AethernetName + "...";
			stageDeadline = Environment.TickCount64 + 20000;
		}
		else if (Environment.TickCount64 > stageDeadline)
		{
			Fail("The aethernet menu didn't open.");
		}
		else
		{
			if (Environment.TickCount64 < nextInteractTick)
			{
				return;
			}
			nextInteractTick = Environment.TickCount64 + 1200;
			if (++interactAttempts > 3 && departureShard != null)
			{
				if (++shardApproachAttempts > 3)
				{
					Fail("Couldn't get close enough to the aetheryte to use it.");
					return;
				}
				float tighter = (reachTarget = MathF.Max(1.5f, 4f - (float)shardApproachAttempts));
				Detail = $"Too far to interact - closing to {tighter:F0}y...";
				interactAttempts = 0;
				Stage = JourneyStage.WalkingToShard;
				driver.Start([departureShard.Position], tighter, departureShard.AethernetName);
			}
			else
			{
				InteractWithNearestShard(playerPosition);
			}
		}
	}

	private void TickTeleporting()
	{
		if (arrivalShard == null)
		{
			Fail("Lost track of the arrival shard.");
		}
		else if (Environment.TickCount64 > stageDeadline)
		{
			Fail($"\"{arrivalShard.AethernetName}\" never appeared in the list. Saw: [{string.Join(" | ", menu.Destinations)}]");
		}
		else if (!menu.IsSelecting)
		{
			int index = IndexOfDestination(arrivalShard.AethernetName);
			if (index < 0)
			{
				Detail = $"Waiting for the destination list ({menu.Destinations.Count} so far)...";
			}
			else if (!menu.Select(index))
			{
				Fail("Couldn't select the destination.");
			}
			else
			{
				Stage = JourneyStage.WaitingForArrival;
				Detail = "Teleporting to " + arrivalShard.AethernetName + "...";
				stageDeadline = Environment.TickCount64 + 20000;
			}
		}
	}

	private void TickWaitingForArrival(Vector3 playerPosition, Func<Vector3, IReadOnlyList<Vector3>> replanner)
	{
		if (arrivalShard == null)
		{
			Fail("Lost track of the arrival shard.");
		}
		else if (Vector3.Distance(playerPosition, arrivalShard.Position) <= 30f)
		{
			if (landedTick == 0L)
			{
				landedTick = Environment.TickCount64;
				Detail = "Landed - letting things settle.";
			}
			else if (Environment.TickCount64 - landedTick >= 2000 && !TopUpBuffs(playerPosition, JourneyStage.WaitingForArrival))
			{
				driver.Start(replanner(finalDestination), arriveWithin, TargetLabel, replanner);
				Stage = JourneyStage.WalkingToTarget;
				Detail = "Walking the last leg.";
			}
		}
		else if (Environment.TickCount64 > stageDeadline)
		{
			Fail("The teleport didn't seem to happen.");
		}
	}

	private bool GrabCoffer(Vector3 playerPosition, JourneyStage resumeInto)
	{
		if (!coffers.TryStartNow(playerPosition))
		{
			return false;
		}
		resumeStage = resumeInto;
		Stage = JourneyStage.Collecting;
		Detail = "Grabbing a coffer on the way...";
		stageDeadline = Environment.TickCount64 + 30000;
		return true;
	}

	private void TickCollecting(Func<Vector3, IReadOnlyList<Vector3>> replanner)
	{
		if (!coffers.IsRunning || Environment.TickCount64 > stageDeadline)
		{
			Stage = resumeStage;
			if (resumeStage == JourneyStage.WalkingToTarget)
			{
				driver.Start(replanner(finalDestination), arriveWithin, TargetLabel, replanner);
				Detail = "Back on the way.";
			}
			else if (resumeStage == JourneyStage.WalkingToShard && departureShard != null)
			{
				driver.Start([departureShard.Position], reachTarget, departureShard.AethernetName);
				Detail = "Back on the way to " + departureShard.AethernetName + ".";
			}
		}
	}

	private void TickWalkingToTarget(Vector3 playerPosition)
	{
		if (!driver.IsRunning || !GrabCoffer(playerPosition, JourneyStage.WalkingToTarget))
		{
			if (driver.Status == MovementStatus.Arrived)
			{
				Stage = JourneyStage.Done;
				Detail = "Arrived.";
				finishedTick = Environment.TickCount64;
			}
			else if (driver.Status == MovementStatus.Blocked)
			{
				Fail(driver.StatusDetail);
			}
			else if (!driver.IsRunning)
			{
				Fail("Stopped short.");
			}
		}
	}

	private int IndexOfDestination(string name)
	{
		if (string.IsNullOrWhiteSpace(name))
		{
			return -1;
		}
		for (int i = 0; i < menu.Destinations.Count; i++)
		{
			if (string.Equals(menu.Destinations[i], name, StringComparison.OrdinalIgnoreCase))
			{
				return i;
			}
		}
		return -1;
	}

	private unsafe void InteractWithNearestShard(Vector3 playerPosition)
	{
		try
		{
			foreach (IGameObject obj in (IEnumerable<IGameObject>)objectTable)
			{
				if (!(Vector3.Distance(obj.Position, playerPosition) > 8f) && AetheryteRegistry.LooksLikeAetheryte(obj))
				{
					GameObject* native = (GameObject*)obj.Address;
					if (native != null)
					{
						((TargetSystem)TargetSystem.Instance()).InteractWithObject(native, true);
						return;
					}
				}
			}
			Detail = "No shard within reach to interact with.";
		}
		catch (Exception ex)
		{
			Plugin.Log.Warning(ex, "[EchoNav] Could not interact with the shard", Array.Empty<object>());
		}
	}

	private void Fail(string reason)
	{
		driver.Stop();
		menu.CancelSelection();
		Stage = JourneyStage.Failed;
		Detail = reason;
	}
}
