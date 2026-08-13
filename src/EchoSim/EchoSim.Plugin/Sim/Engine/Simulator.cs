using System;
using System.Collections.Generic;
using EchoSim.Sim.Analysis;

namespace EchoSim.Sim.Engine;

public sealed class Simulator
{
	public const double StandardAnimationLock = 0.6;

	public const double CasterTax = 0.1;

	private const int MaxIterations = 200000;

	private const int MaximumDowntimeWindows = 64;

	public const double StandardRecast = 2.5;

	public SimResult Run(IJobSim job, IRotation rotation, PlayerStats stats, double duration, IReadOnlyList<ScheduledBuff>? partyBuffs = null, int targets = 1, int? positionalsLostFrom = null, bool useAreaRotation = false, IReadOnlyList<DowntimeWindow>? downtime = null)
	{
		SimState state = job.CreateState();
		state.Targets = Math.Max(1, targets);
		state.UseAreaRotation = useAreaRotation;
		if (positionalsLostFrom.HasValue)
		{
			int lostFrom = positionalsLostFrom.GetValueOrDefault();
			state.PositionalsLostFrom = lostFrom;
		}
		rotation.Reset(state, stats);
		SimResult result = new SimResult
		{
			JobName = job.JobName,
			Duration = duration,
			Stats = stats
		};
		RunLoop(job, rotation, stats, state, result, 0.0, duration, recordTimeline: true, partyBuffs, downtime);
		result.FinalState = state;
		return result;
	}

	public SimResult RunBest(IJobSim job, Func<IRotation> rotation, PlayerStats stats, double duration, IReadOnlyList<ScheduledBuff>? partyBuffs = null, int targets = 1, int? positionalsLostFrom = null)
	{
		SimResult single = Run(job, rotation(), stats, duration, partyBuffs, targets, positionalsLostFrom);
		if (targets <= 1)
		{
			return single;
		}
		SimResult area = Run(job, rotation(), stats, duration, partyBuffs, targets, positionalsLostFrom, useAreaRotation: true);
		if (!(area.Dps > single.Dps))
		{
			return single;
		}
		return area;
	}

	public static double Rollout(IJobSim job, IRotation rotation, PlayerStats stats, SimState state, double horizon)
	{
		double end = state.Time + horizon;
		SimResult result = new SimResult
		{
			JobName = job.JobName,
			Duration = horizon,
			Stats = stats
		};
		RunLoop(job, rotation, stats, state, result, state.Time, end, recordTimeline: false);
		return result.TotalDamage;
	}

	private static void RunLoop(IJobSim job, IRotation rotation, PlayerStats stats, SimState state, SimResult result, double autoAttacksFrom, double endTime, bool recordTimeline, IReadOnlyList<ScheduledBuff>? partyBuffs = null, IReadOnlyList<DowntimeWindow>? downtime = null)
	{
		double nextAutoAt = ((stats.AutoAttackPotency > 0) ? autoAttacksFrom : double.PositiveInfinity);
		int iterations = 0;
		int nextBuff = 0;
		while (state.Time < endTime && iterations++ < 200000)
		{
			ApplyDueBuffs(state.Time);
			ActionDef action = rotation.NextAction(state, job, stats);
			if (action == null)
			{
				double skipTo = Math.Max(state.NextGcdAt, state.AnimationLockUntil);
				state.Time = ((skipTo > state.Time) ? skipTo : (state.Time + 0.01));
				continue;
			}
			double execTime = PastDowntime(EarliestUsable(action, state));
			if (!action.IsGcd && state.WeaveDelay > 0.0)
			{
				double latest = state.NextGcdAt - action.AnimationLock;
				if (latest > execTime)
				{
					execTime = Math.Min(execTime + state.WeaveDelay, latest);
				}
			}
			state.WeaveDelay = 0.0;
			if (execTime >= endTime)
			{
				break;
			}
			for (; nextAutoAt <= execTime && nextAutoAt < endTime; nextAutoAt += job.AutoAttackInterval(state, stats))
			{
				state.Time = nextAutoAt;
				if (PastDowntime(nextAutoAt) == nextAutoAt)
				{
					RecordHit(result, state, stats, "Auto-attack", stats.AutoAttackPotency, isAutoAttack: true);
				}
			}
			double gcdDelay = (action.IsGcd ? Math.Max(0.0, execTime - state.NextGcdAt) : 0.0);
			state.Time = execTime;
			ApplyDueBuffs(execTime);
			if (!job.CanUse(action, state))
			{
				result.Warnings.Add($"{execTime:F2}s: {action.Name} requested but not usable - skipped.");
				state.Time += 0.01;
				continue;
			}
			int haste = job.TransientHastePercent(state);
			double castTime = CastLength(action, job, state, stats, haste);
			ConsumeResources(action, state, stats, result, haste, castTime);
			if (castTime > 0.0)
			{
				state.Time = execTime + castTime;
				ApplyDueBuffs(state.Time);
			}
			double potency = action.WithoutMissedPositional(job.EffectivePotency(action, state), state.Targets, state.PositionalsLostFrom) * action.TargetMultiplier(state.Targets);
			double damage = ((potency > 0.0) ? RecordHit(result, state, stats, action.Name, potency, isAutoAttack: false, job.IsAutoCrit(action, state), job.IsAutoDirectHit(action, state)) : 0.0);
			if (recordTimeline)
			{
				result.Timeline.Add(new TimelineEntry(execTime, action.Name, action.Kind, damage, gcdDelay));
			}
			if (action.Name == "Gemdraught")
			{
				state.ApplyStatus("Potion", 30.0);
			}
			job.OnExecuted(action, state, delegate(string source, double p, bool autoCrit, bool autoDh)
			{
				RecordHit(result, state, stats, source, p, isAutoAttack: false, autoCrit, autoDh);
			});
		}
		for (; nextAutoAt < endTime; nextAutoAt += job.AutoAttackInterval(state, stats))
		{
			state.Time = nextAutoAt;
			RecordHit(result, state, stats, "Auto-attack", stats.AutoAttackPotency, isAutoAttack: true);
		}
		void ApplyDueBuffs(double upTo)
		{
			while (partyBuffs != null && nextBuff < partyBuffs.Count && partyBuffs[nextBuff].Time <= upTo)
			{
				ScheduledBuff scheduled = partyBuffs[nextBuff++];
				double saved = state.Time;
				state.Time = scheduled.Time;
				state.ApplyStatus(scheduled.Buff.Name, scheduled.Buff.Duration, 1, scheduled.Buff.DamageMulti, scheduled.Buff.CritBonus, scheduled.Buff.DirectHitBonus);
				state.Time = saved;
			}
		}
		double PastDowntime(double at)
		{
			if (downtime == null)
			{
				return at;
			}
			for (int pass = 0; pass < 64; pass++)
			{
				bool moved = false;
				foreach (DowntimeWindow window in downtime)
				{
					if (at >= window.Start && at < window.End)
					{
						at = window.End;
						moved = true;
					}
				}
				if (!moved)
				{
					break;
				}
			}
			return at;
		}
	}

	public static double EarliestUsable(ActionDef action, SimState state)
	{
		double time = state.Time;
		double earliest = Math.Max(time, state.AnimationLockUntil);
		if (action.IsGcd)
		{
			earliest = Math.Max(earliest, state.NextGcdAt);
		}
		double leadIn = (double)action.MudraCost * 0.5;
		if (leadIn > 0.0)
		{
			earliest = Math.Max(earliest, state.AnimationLockUntil + leadIn);
		}
		foreach (string key in CooldownKeys(action))
		{
			if (state.HasCooldown(key))
			{
				earliest = Math.Max(earliest, state.Cooldown(key).ReadyAt(time) + leadIn);
			}
		}
		return earliest;
	}

	private static IEnumerable<string> CooldownKeys(ActionDef action)
	{
		yield return action.Name;
		string[] sharesCooldownWith = action.SharesCooldownWith;
		for (int i = 0; i < sharesCooldownWith.Length; i++)
		{
			yield return sharesCooldownWith[i];
		}
	}

	public static double GcdLength(ActionDef action, PlayerStats stats, int extraHastePercent = 0)
	{
		if (!(action.FixedRecast > 0.0))
		{
			if (extraHastePercent <= 0 && !(action.BaseRecast > 0.0))
			{
				return stats.Gcd;
			}
			return stats.RecastFor((action.BaseRecast > 0.0) ? action.BaseRecast : 2.5, extraHastePercent);
		}
		return action.FixedRecast;
	}

	public static double CastLength(ActionDef action, IJobSim job, SimState state, PlayerStats stats, int extraHastePercent)
	{
		double tooltip = job.CastTimeOf(action, state);
		if (tooltip <= 0.0)
		{
			return 0.0;
		}
		if (!(action.FixedRecast > 0.0))
		{
			return stats.RecastFor(tooltip, extraHastePercent);
		}
		return tooltip;
	}

	private static void ConsumeResources(ActionDef action, SimState state, PlayerStats stats, SimResult result, int extraHastePercent, double castTime = 0.0)
	{
		foreach (string key in CooldownKeys(action))
		{
			if (state.HasCooldown(key))
			{
				state.Cooldown(key).Use(state.Time);
			}
		}
		state.AnimationLockUntil = ((castTime > 0.0) ? (state.Time + castTime + 0.1) : (state.Time + action.AnimationLock));
		if (action.IsGcd)
		{
			double length = GcdLength(action, stats, extraHastePercent);
			state.NextGcdAt = state.Time + length;
			state.CurrentGcdLength = length;
			result.GcdTimeConsumed += length;
		}
	}

	private static double RecordHit(SimResult result, SimState state, PlayerStats stats, string source, double potency, bool isAutoAttack = false, bool autoCrit = false, bool autoDirectHit = false)
	{
		double buffMulti = state.DamageMultiplier();
		double damage = stats.ExpectedDamage(potency, buffMulti, state.CritBonus(), state.DirectHitBonus(), isAutoAttack, autoCrit, autoDirectHit, state.HasStatus("Potion"));
		result.Damage.Add(new DamageEvent(state.Time, source, potency, buffMulti, damage, isAutoAttack, autoCrit, autoDirectHit));
		return damage;
	}
}
