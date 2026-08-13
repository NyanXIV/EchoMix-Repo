using System;
using System.Collections.Generic;
using System.Linq;
using EchoSim.Sim.Engine;
using EchoSim.Sim.Jobs.Ninja;

namespace EchoSim.Sim.Analysis;

public static class RotationAnalysis
{
	public const double MinAuditedRecast = 30.0;

	private const int Tolerance = 1;

	private const double WeaknessDuration = 100.0;

	private const double WeakenedMainStat = 0.75;

	private const double BrinkMainStat = 0.5;

	public static IEnumerable<ActionDef> AuditedCooldowns(IJobSim job)
	{
		return job.Actions.Values.Where((ActionDef a) => a.Kind == ActionKind.OffGcd && a.Cooldown >= 30.0 && a.Name != "Gemdraught");
	}

	public static List<AnalysisFinding> Analyse(CombatTimeline fight, double gcdRecast, IJobSim? job = null, SimResult? reference = null, PlayerStats? stats = null)
	{
		List<AnalysisFinding> findings = new List<AnalysisFinding>();
		if (job != null && reference != null)
		{
			CheckCooldownPacing(fight, job, reference, findings);
		}
		CheckDeaths(fight, gcdRecast, job, stats, findings);
		if (job is NinjaSim)
		{
			CheckUnspentProcs(fight, findings);
			CheckTenChiJin(fight, findings);
		}
		CheckDroppedGcds(fight, gcdRecast, job, findings);
		return (from f in findings
			orderby f.IsPriced descending, f.PotencyLost descending, f.UsesMissed descending
			select f).ToList();
	}

	private static void CheckCooldownPacing(CombatTimeline fight, IJobSim job, SimResult reference, List<AnalysisFinding> findings)
	{
		if (reference.Duration <= 0.0 || fight.UptimeSeconds <= 0.0)
		{
			return;
		}
		double scale = fight.UptimeSeconds / reference.Duration;
		Dictionary<string, int> modelled = (from t in reference.Timeline
			group t by t.Action).ToDictionary((IGrouping<string, TimelineEntry> g) => g.Key, (IGrouping<string, TimelineEntry> g) => g.Count());
		foreach (ActionDef action in from a in AuditedCooldowns(job)
			orderby a.Name
			select a)
		{
			if (modelled.TryGetValue(action.Name, out var count))
			{
				string name = action.Name;
				int expected = (int)Math.Floor((double)count * scale);
				int used = fight.CastCount(action);
				int missed = expected - used - 1;
				if (missed > 0)
				{
					bool priced = action.Potency > 0;
					string damage = (priced ? $"That is about {missed * action.Potency:N0} potency of its own damage, before whatever it enables." : "It does no damage itself, so this is not in the potency total above - but a cooldown the rotation paces is paced for a reason, and it is usually a buff or a resource that pays out elsewhere.");
					string title = $"{name} used {used} {((used == 1) ? "time" : "times")}, the rotation gets {expected}";
					string explanation = $"The modelled rotation presses {name} {expected} times over a fight this long and you got {used}. {damage} Press it on cooldown unless you are holding it for a burst window - holding it past " + "that is the same as losing it.";
					double potencyLost = (priced ? (missed * action.Potency) : 0);
					int usesMissed = missed;
					findings.Add(new AnalysisFinding(title, explanation, potencyLost, null, usesMissed));
				}
			}
		}
	}

	public static List<(double Start, double End, double MainStat)> PenaltyWindows(IEnumerable<DeathWindow> deaths)
	{
		List<(double, double, double)> windows = new List<(double, double, double)>();
		double active = 1.0;
		double activeUntil = double.NegativeInfinity;
		foreach (DeathWindow death in deaths.OrderBy((DeathWindow d) => d.Time))
		{
			double carried = ((death.Time < activeUntil) ? active : 1.0);
			double remaining = (death.ByLimitBreak ? carried : ((carried >= 1.0) ? 0.75 : 0.5));
			double start = death.PenaltyStartsAt;
			active = remaining;
			activeUntil = ((remaining >= 1.0) ? double.NegativeInfinity : (start + 100.0));
			if (remaining < 1.0)
			{
				windows.Add((start, start + 100.0, remaining));
			}
		}
		return windows;
	}

	private static void CheckDeaths(CombatTimeline fight, double gcdRecast, IJobSim? job, PlayerStats? stats, List<AnalysisFinding> findings)
	{
		if (fight.Deaths.Count == 0 || gcdRecast <= 0.0)
		{
			return;
		}
		double filler = FillerPotency(fight, job);
		double onTheFloor = fight.Deaths.Sum((DeathWindow d) => d.Duration);
		double lostGcds = onTheFloor / gcdRecast;
		List<(double, double, double)> penalties = PenaltyWindows(fight.Deaths);
		double weakenedPotency = 0.0;
		bool brink = penalties.Any<(double, double, double)>(((double Start, double End, double MainStat) p) => p.MainStat == 0.5);
		if (stats != null)
		{
			foreach (var item in penalties)
			{
				double start = item.Item1;
				double end = item.Item2;
				double remaining = item.Item3;
				double kept = XivMath.MainStatMulti(stats.Level, (int)((double)stats.MainStat * remaining)) / stats.MainStatMulti;
				double pressed = fight.Casts.Where((TimelineCast c) => c.IsGcd && c.Time >= start && c.Time < end).Sum(delegate(TimelineCast c)
				{
					ActionDef actionDef = Lookup(job, c.Action);
					return (actionDef == null || actionDef.Potency <= 0) ? filler : ((double)actionDef.Potency);
				});
				weakenedPotency += pressed * (1.0 - kept);
			}
		}
		string penalty = (brink ? "Weakness, then Brink of Death for dying again while still weakened - half your main stat" : "Weakness - a quarter off your main stat");
		string weakened = ((penalties.Count == 0) ? " A healer's limit break picked you up, which raises outright with no Weakness at all." : ((weakenedPotency > 0.0) ? $" The {100.0:F0}s after each raise ran under {penalty}, costing about {weakenedPotency:N0} potency on top." : $" Each raise is followed by {100.0:F0}s of {penalty}."));
		findings.Add(new AnalysisFinding($"Died {fight.Deaths.Count} time{((fight.Deaths.Count == 1) ? string.Empty : "s")}, {onTheFloor:F0}s spent down", $"About {lostGcds:F1} GCDs you couldn't press, counted here rather than as dropped globals so the two don't get confused.{weakened} Up to five seconds of each gap may be a deliberate " + "Transcendent hold rather than a loss.", lostGcds * filler + weakenedPotency, fight.Deaths[0].Time));
	}

	private static void CheckUnspentProcs(CombatTimeline fight, List<AnalysisFinding> findings)
	{
		int num = fight.CastCount("Raiton") + fight.CastCount("Raiton (TCJ)");
		int raijus = fight.CastCount("Fleeting Raiju");
		int unspentRaiju = num - raijus;
		if (unspentRaiju > 1)
		{
			findings.Add(new AnalysisFinding($"{unspentRaiju} Raiju charges expired unused", "Every Raiton gives you a Fleeting Raiju worth 700 potency, and it's stronger than any filler you'd otherwise press. They cap at three and fall off after 30 seconds, so spend them rather than banking them.", unspentRaiju * 700));
		}
		int num2 = fight.CastCount("Bunshin");
		int phantom = fight.CastCount("Phantom Kamaitachi");
		int unspentPhantom = num2 - phantom;
		if (unspentPhantom > 0)
		{
			findings.Add(new AnalysisFinding($"{unspentPhantom} Phantom Kamaitachi went unused", "Bunshin grants a free Phantom Kamaitachi worth 700 potency. It lasts 45 seconds and doesn't break your combo, so there's no reason to let it expire.", unspentPhantom * 700));
		}
		int kassatsu = fight.CastCount("Kassatsu");
		int hyosho = fight.CastCount("Hyosho Ranryu");
		if (kassatsu > hyosho)
		{
			findings.Add(new AnalysisFinding($"{kassatsu - hyosho} Kassatsu expired without a Hyosho Ranryu", "Kassatsu's only job is to make Hyosho Ranryu available. Letting it fall off wastes the whole cooldown - press Hyosho while it's up, even if the burst window has already passed.", (kassatsu - hyosho) * 1690));
		}
	}

	private static void CheckTenChiJin(CombatTimeline fight, List<AnalysisFinding> findings)
	{
		int tcj = fight.CastCount("Ten Chi Jin");
		if (tcj != 0)
		{
			int steps = fight.CastCount("Fuma Shuriken (TCJ)") + fight.CastCount("Raiton (TCJ)") + fight.CastCount("Suiton (TCJ)");
			int missing = tcj * 3 - steps;
			if (missing > 0)
			{
				findings.Add(new AnalysisFinding($"Ten Chi Jin cut short {missing} time(s)", "Ten Chi Jin gives three free ninjutsu, but the window is only six seconds and moving cancels it. If a mechanic keeps interrupting it, use it slightly earlier or later rather than losing the casts.", missing * 600));
			}
			int tenri = fight.CastCount("Tenri Jindo");
			if (tenri < tcj)
			{
				findings.Add(new AnalysisFinding($"{tcj - tenri} Tenri Jindo went unused", "Ten Chi Jin leaves you a Tenri Jindo worth 1100 potency for 30 seconds. It's easy to forget because it isn't part of the ninjutsu sequence itself.", (tcj - tenri) * 1100));
			}
		}
	}

	private static void CheckDroppedGcds(CombatTimeline fight, double gcdRecast, IJobSim? job, List<AnalysisFinding> findings)
	{
		if (gcdRecast <= 0.0)
		{
			return;
		}
		List<TimelineCast> gcds = (from c in fight.Casts
			where c.IsGcd
			orderby c.Time
			select c).ToList();
		if (gcds.Count < 2)
		{
			return;
		}
		double lostSeconds = 0.0;
		double worstGap = 0.0;
		double worstAt = 0.0;
		int i;
		for (i = 1; i < gcds.Count; i++)
		{
			double num = gcds[i].Time - gcds[i - 1].Time;
			double leadIn = ((double?)Lookup(job, gcds[i].Action)?.MudraCost * 0.5).GetValueOrDefault();
			double idle = num - ExpectedGap(Lookup(job, gcds[i - 1].Action), gcdRecast) - leadIn;
			if (idle <= 0.6)
			{
				continue;
			}
			double overlap = fight.Downtime.Select((DowntimeWindow d) => Math.Max(0.0, Math.Min(d.End, gcds[i].Time) - Math.Max(d.Start, gcds[i - 1].Time))).Sum();
			overlap += fight.Deaths.Select((DeathWindow d) => Math.Max(0.0, Math.Min(d.ResumedAt, gcds[i].Time) - Math.Max(d.Time, gcds[i - 1].Time))).Sum();
			double realIdle = idle - overlap;
			if (!(realIdle <= 0.25))
			{
				lostSeconds += realIdle;
				if (realIdle > worstGap)
				{
					worstGap = realIdle;
					worstAt = gcds[i - 1].Time;
				}
			}
		}
		if (!(lostSeconds < gcdRecast))
		{
			double lostGcds = lostSeconds / gcdRecast;
			findings.Add(new AnalysisFinding($"About {lostGcds:F1} GCDs dropped ({lostSeconds:F1}s idle)", "This is time the global cooldown was up and nothing was pressed, with downtime already excluded. " + $"The longest single gap was {worstGap:F1}s. Some of this is unavoidable movement, but it's usually " + "the largest single source of lost damage and the easiest to improve.", lostGcds * FillerPotency(fight, job), worstAt));
		}
	}

	private static ActionDef? Lookup(IJobSim? job, string action)
	{
		if (job == null || !job.Actions.TryGetValue(action, out ActionDef def))
		{
			return null;
		}
		return def;
	}

	private static double ExpectedGap(ActionDef? action, double gcdRecast)
	{
		if (action == null)
		{
			return gcdRecast;
		}
		if (action.FixedRecast > 0.0)
		{
			return Math.Max(action.FixedRecast, action.CastTime);
		}
		double scale = gcdRecast / 2.5;
		return Math.Max((action.BaseRecast > 0.0) ? (action.BaseRecast * scale) : gcdRecast, action.CastTime * scale);
	}

	private static double FillerPotency(CombatTimeline fight, IJobSim? job)
	{
		if (job == null)
		{
			return 450.0;
		}
		List<double> potencies = (from p in (from c in fight.Casts
				where c.IsGcd
				select Lookup(job, c.Action) into a
				where a != null && a.Potency > 0
				select a).Select((Func<ActionDef, double>)((ActionDef a) => a.Potency))
			orderby p
			select p).ToList();
		if (potencies.Count != 0)
		{
			return potencies[potencies.Count / 2];
		}
		return 450.0;
	}

	public static CombatTimeline FromSimulation(SimResult result)
	{
		CombatTimeline obj = new CombatTimeline
		{
			JobName = result.JobName,
			Duration = result.Duration,
			Source = "simulation"
		};
		List<TimelineCast> list = new List<TimelineCast>();
		list.AddRange(result.Timeline.Select((TimelineEntry t) => new TimelineCast(t.Time, t.Action, t.Kind != ActionKind.OffGcd, t.Damage)));
		obj.Casts = [.. list];
		return obj;
	}
}
