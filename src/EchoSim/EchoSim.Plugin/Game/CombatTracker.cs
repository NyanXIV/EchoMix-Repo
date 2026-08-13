using System;
using System.Collections.Generic;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.ClientState.Statuses;
using Dalamud.Hooking;
using Dalamud.Plugin.Services;
using EchoSim.Sim.Analysis;
using FFXIVClientStructs.FFXIV.Client.Game.Character;

namespace EchoSim.Game;

public sealed class CombatTracker : IDisposable
{
	private unsafe delegate void ActionEffectDelegate(uint casterEntityId, nint caster, nint targetPos, Header* header, nint effects, nint targets);

	private readonly Hook<ActionEffectDelegate>? effectHook;

	private readonly List<TimelineCast> casts = new List<TimelineCast>();

	private readonly object gate = new object();

	private readonly HashSet<string> seenGlobals = new HashSet<string>();

	private DateTime? combatStartedAt;

	private DateTime lastTick;

	private double activeSeconds;

	private bool targetableNow;

	private double elapsedSeconds;

	private bool partial;

	private bool observedOutOfCombat;

	private readonly List<DowntimeWindow> downtime = new List<DowntimeWindow>();

	private double? downtimeStartedAt;

	private const double MinimumDowntimeSeconds = 1.0;

	private static readonly HashSet<uint> PhaseMarkers = new HashSet<uint>
	{
		625u, 774u, 783u, 896u, 1762u, 1785u, 1950u, 1953u, 1963u, 2408u,
		2910u, 2961u, 3165u, 3501u, 3730u, 3908u, 3983u, 4132u, 4350u
	};

	private bool markerPresent;

	private bool phaseMarker;

	private uint bossEntityId;

	private uint bossMaxHp;

	private bool bossDied;

	private const byte PlayerActionType = 1;

	private static readonly HashSet<uint> AutoAttacks = new HashSet<uint> { 7u, 8u };

	public bool Available { get; }

	public bool InCombat
	{
		get
		{
			DateTime? dateTime = combatStartedAt;
			return dateTime.HasValue;
		}
	}

	public double Elapsed => elapsedSeconds;

	public bool Partial => partial;

	public double ActiveSeconds => activeSeconds;

	public bool TargetAvailable => targetableNow;

	public IReadOnlyList<DowntimeWindow> Downtime
	{
		get
		{
			lock (gate)
			{
				return [.. downtime.ToArray()];
			}
		}
	}

	public double? DowntimeOpenedAt => downtimeStartedAt;

	public IReadOnlyList<TimelineCast> Casts
	{
		get
		{
			lock (gate)
			{
				return [.. casts.ToArray()];
			}
		}
	}

	public unsafe CombatTracker()
	{
		try
		{
			effectHook = Plugin.GameInterop.HookFromAddress<ActionEffectDelegate>((IntPtr)(nint)MemberFunctionPointers.Receive, (ActionEffectDelegate)OnActionEffect, (HookBackend)0);
			effectHook.Enable();
			Available = true;
		}
		catch (Exception ex)
		{
			Plugin.Log.Warning(ex, "EchoSim: could not watch action use, so the live score is unavailable", Array.Empty<object>());
			Available = false;
		}
	}

	public void Update()
	{
		DateTime now = DateTime.UtcNow;
		bool inCombat = Plugin.Condition[(ConditionFlag)26];
		DateTime? dateTime;
		if (inCombat)
		{
			dateTime = combatStartedAt;
			if (!dateTime.HasValue)
			{
				lock (gate)
				{
					casts.Clear();
				}
				partial = !observedOutOfCombat;
				combatStartedAt = now;
				activeSeconds = 0.0;
				elapsedSeconds = 0.0;
				lastTick = now;
				lock (gate)
				{
					downtime.Clear();
				}
				downtimeStartedAt = null;
				bossEntityId = 0u;
				bossMaxHp = 0u;
				bossDied = false;
				markerPresent = false;
				phaseMarker = false;
				Plugin.Log.Information(partial ? "EchoSim: combat started, already under way - this pull cannot be scored." : "EchoSim: combat started.", Array.Empty<object>());
				goto IL_01fa;
			}
		}
		if (!inCombat)
		{
			dateTime = combatStartedAt;
			if (dateTime.HasValue)
			{
				combatStartedAt = null;
				int recorded;
				lock (gate)
				{
					recorded = casts.Count;
				}
				Plugin.Log.Information($"EchoSim: combat ended after {elapsedSeconds:F0}s ({activeSeconds:F0}s active, {recorded} casts).", Array.Empty<object>());
			}
		}
		goto IL_01fa;
		IL_01fa:
		if (!inCombat)
		{
			observedOutOfCombat = true;
		}
		targetableNow = ScanEnemies();
		ScanPhaseMarker();
		dateTime = combatStartedAt;
		if (dateTime.HasValue)
		{
			DateTime startedAt = dateTime.GetValueOrDefault();
			double step = Math.Clamp((now - lastTick).TotalSeconds, 0.0, 1.0);
			elapsedSeconds += step;
			if (targetableNow)
			{
				activeSeconds += step;
			}
			TrackDowntime(targetableNow, (now - startedAt).TotalSeconds);
		}
		lastTick = now;
	}

	private void TrackDowntime(bool targetable, double at)
	{
		if (!targetable)
		{
			double valueOrDefault = downtimeStartedAt.GetValueOrDefault();
			if (!downtimeStartedAt.HasValue)
			{
				valueOrDefault = at;
				downtimeStartedAt = valueOrDefault;
			}
			return;
		}
		double? num = downtimeStartedAt;
		if (!num.HasValue)
		{
			return;
		}
		double from = num.GetValueOrDefault();
		downtimeStartedAt = null;
		if (at - from < 1.0)
		{
			return;
		}
		lock (gate)
		{
			downtime.Add(new DowntimeWindow(from, at));
		}
	}

	public bool ConsumePhaseBoundary()
	{
		if (!bossDied && !phaseMarker)
		{
			return false;
		}
		bossDied = false;
		phaseMarker = false;
		return true;
	}

	public (IReadOnlyList<TimelineCast> Casts, double Active, double Elapsed, IReadOnlyList<DowntimeWindow> Downtime) Split()
	{
		DateTime now = DateTime.UtcNow;
		double elapsed = elapsedSeconds;
		DateTime? dateTime = combatStartedAt;
		double num;
		if (dateTime.HasValue)
		{
			DateTime startedAt = dateTime.GetValueOrDefault();
			num = (now - startedAt).TotalSeconds;
		}
		else
		{
			num = elapsed;
		}
		double endedAt = num;
		TrackDowntime(targetable: true, endedAt);
		TimelineCast[] taken;
		DowntimeWindow[] gaps;
		lock (gate)
		{
			taken = casts.ToArray();
			casts.Clear();
			gaps = downtime.ToArray();
			downtime.Clear();
		}
		downtimeStartedAt = null;
		double active = activeSeconds;
		activeSeconds = 0.0;
		elapsedSeconds = 0.0;
		partial = false;
		dateTime = combatStartedAt;
		if (dateTime.HasValue)
		{
			combatStartedAt = now;
		}
		bossEntityId = 0u;
		bossMaxHp = 0u;
		bossDied = false;
		return (Casts: taken, Active: active, Elapsed: elapsed, Downtime: gaps);
	}

	private void ScanPhaseMarker()
	{
		try
		{
			bool present = false;
			IPlayerCharacter player = Plugin.ObjectTable.LocalPlayer;
			if (player != null)
			{
				foreach (IStatus status in ((IBattleChara)player).StatusList)
				{
					if (status != null && PhaseMarkers.Contains(status.StatusId))
					{
						present = true;
						if (!markerPresent)
						{
							phaseMarker = true;
							Plugin.Log.Information($"EchoSim: phase boundary - \"Down for the Count\" ({status.StatusId}) applied", Array.Empty<object>());
						}
						break;
					}
				}
			}
			markerPresent = present;
		}
		catch (Exception ex)
		{
			Plugin.Log.Error(ex, "EchoSim: could not read the player's statuses", Array.Empty<object>());
		}
	}

	private bool ScanEnemies()
	{
		//IL_001a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Invalid comparison between Unknown and I4
		bool targetable = false;
		try
		{
			foreach (IGameObject obj in (IEnumerable<IGameObject>)Plugin.ObjectTable)
			{
				if ((int)obj.ObjectKind != 2)
				{
					continue;
				}
				IBattleChara chara = (IBattleChara)(object)((obj is IBattleChara) ? obj : null);
				if (chara != null)
				{
					if (obj.IsTargetable && ((ICharacter)chara).CurrentHp != 0)
					{
						targetable = true;
					}
					DateTime? dateTime = combatStartedAt;
					if (dateTime.HasValue && ((ICharacter)chara).CurrentHp != 0 && ((ICharacter)chara).MaxHp > bossMaxHp)
					{
						bool replacing = bossEntityId != 0;
						bossEntityId = obj.EntityId;
						bossMaxHp = ((ICharacter)chara).MaxHp;
						Plugin.Log.Information($"EchoSim: {(replacing ? "boss now" : "boss")} \"{obj.Name.TextValue}\" ({((ICharacter)chara).MaxHp:N0} HP)", Array.Empty<object>());
					}
					else if (obj.EntityId == bossEntityId && bossEntityId != 0 && ((ICharacter)chara).CurrentHp == 0 && !bossDied)
					{
						bossDied = true;
						Plugin.Log.Information("EchoSim: boss \"" + obj.Name.TextValue + "\" died", Array.Empty<object>());
					}
				}
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.Error(ex, "EchoSim: could not read the object table for downtime", Array.Empty<object>());
		}
		return targetable;
	}

	private unsafe void OnActionEffect(uint casterEntityId, nint caster, nint targetPos, Header* header, nint effects, nint targets)
	{
		effectHook.Original(casterEntityId, caster, targetPos, header, effects, targets);
		try
		{
			if (header == null)
			{
				return;
			}
			DateTime? dateTime = combatStartedAt;
			if (dateTime.HasValue)
			{
				DateTime start = dateTime.GetValueOrDefault();
				IPlayerCharacter localPlayer = Plugin.ObjectTable.LocalPlayer;
				if (casterEntityId == ((localPlayer != null) ? new uint?(((IGameObject)localPlayer).EntityId) : ((uint?)null)) && ((Header)header).ActionType == 1)
				{
					Record(((Header)header).ActionId, (DateTime.UtcNow - start).TotalSeconds);
				}
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.Error(ex, "EchoSim: failed to record an action effect", Array.Empty<object>());
		}
	}

	private void Record(uint actionId, double at)
	{
		if (AutoAttacks.Contains(actionId))
		{
			return;
		}
		string name = GameData.ActionName(actionId);
		if (string.IsNullOrEmpty(name))
		{
			return;
		}
		bool isGcd = GameData.IsGcdAction(actionId);
		if (seenGlobals.Add(name))
		{
			Plugin.Log.Information($"EchoSim: recorded \"{name}\" ({(isGcd ? "global" : "off-global")}, id {actionId})", Array.Empty<object>());
		}
		lock (gate)
		{
			casts.Add(new TimelineCast(at, name, isGcd, 0.0));
		}
	}

	public void Dispose()
	{
		effectHook?.Disable();
		effectHook?.Dispose();
	}
}
