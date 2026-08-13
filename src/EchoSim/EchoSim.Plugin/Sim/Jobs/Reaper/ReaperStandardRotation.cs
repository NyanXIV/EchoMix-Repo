using System;
using System.Collections.Generic;
using System.Linq;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Reaper;

public sealed class ReaperStandardRotation(IReadOnlyList<double>? potionTimes = null) : IRotation
{
	private readonly record struct PlannedWeave(int AfterGcd, string Action);

	private readonly List<double> potionTimes = (potionTimes ?? Array.Empty<double>()).ToList();

	private int openerIndex;

	private int openerWeaveIndex;

	private int potionIndex;

	private bool burstShroudPending;

	private const double DesignRefreshWindow = 4.0;

	private const double ArcaneCircleWeaveDelay = 0.6;

	public static readonly (string Timing, string Action, string Why)[] PrePullSteps = new(string, string, string)[2]
	{
		("∞", "Soulsow", "Instant outside combat and free. It becomes Harvest Moon, which is 800 potency banked for whenever the fight next forces you out of melee range."),
		("-1.7s", "Harpe", "A ranged 300-potency spell used purely to be already casting when the timer hits zero, so no time is lost walking in.")
	};

	public static readonly string[] OpenerSteps = new string[26]
	{
		"Shadow of Death", "Gemdraught", "Soul Slice", "Arcane Circle", "Gluttony", "Executioner's Gibbet", "Executioner's Gallows", "Soul Slice", "Plentiful Harvest", "Enshroud",
		"Sacrificium", "Void Reaping", "Cross Reaping", "Lemure's Slice", "Void Reaping", "Cross Reaping", "Lemure's Slice", "Communio", "Unveiled Gibbet", "Perfectio",
		"Gibbet", "Shadow of Death", "Slice", "Soul Slice", "Unveiled Gallows", "Gallows"
	};

	private static readonly PlannedWeave[] OpenerWeaves = new PlannedWeave[2]
	{
		new PlannedWeave(1, "Arcane Circle"),
		new PlannedWeave(1, "Gluttony")
	};

	private static readonly string[] Opener = new string[17]
	{
		"Shadow of Death", "Soul Slice", "Executioner's Gibbet", "Executioner's Gallows", "Soul Slice", "Plentiful Harvest", "Void Reaping", "Cross Reaping", "Void Reaping", "Cross Reaping",
		"Communio", "Perfectio", "Gibbet", "Shadow of Death", "Slice", "Soul Slice", "Gallows"
	};

	private bool areaChain;

	private const double EnshroudLeadIn = 4.0;

	private const double EnshroudBankWindow = 30.0;

	private const double GluttonyClearWindow = 10.0;

	private const double BurstBridgeWindow = 24.0;

	private static readonly string[] WeaveOrder = new string[7] { "Arcane Circle", "Sacrificium", "Lemure's Slice", "Enshroud", "Gluttony", "Unveiled Gibbet", "Unveiled Gallows" };

	public string Name => "7.55 Rotation";

	public void Reset(SimState state, PlayerStats stats)
	{
		openerIndex = 0;
		openerWeaveIndex = 0;
		potionIndex = 0;
		burstShroudPending = false;
		areaChain = state.UseAreaRotation;
	}

	public ActionDef? NextAction(SimState state, IJobSim job, PlayerStats stats)
	{
		ReaperState rpr = (ReaperState)state;
		ActionDef ability = Weave(rpr, job, stats);
		if (ability != null)
		{
			return ability;
		}
		if (rpr.Time + 1E-09 < rpr.NextGcdAt)
		{
			return null;
		}
		if (openerIndex < Opener.Length)
		{
			ActionDef planned = ReaperData.Get(Opener[openerIndex]);
			openerIndex++;
			if (job.CanUse(planned, rpr))
			{
				return planned;
			}
			rpr.Count("opener.skipped");
			rpr.Count($"opener.skipped:{planned.Name}@{openerIndex}");
		}
		return NextGcd(rpr, job);
	}

	private ActionDef NextGcd(ReaperState rpr, IJobSim job)
	{
		if (rpr.HasStatus("Enshrouded"))
		{
			if (rpr.LemureShroud <= 1)
			{
				return ReaperData.Get("Communio");
			}
			if (burstShroudPending && rpr.LemureShroud == 4)
			{
				burstShroudPending = false;
				if (rpr.StatusRemaining("Death's Design") < 24.0)
				{
					return TargetChoice.Best(job, rpr, ReaperData.Get("Shadow of Death"), ReaperData.Get("Whorl of Death"));
				}
			}
			if (rpr.StatusRemaining("Death's Design") < 4.0)
			{
				return TargetChoice.Best(job, rpr, ReaperData.Get("Shadow of Death"), ReaperData.Get("Whorl of Death"));
			}
			ActionDef reaping = ReaperData.Get(rpr.HasStatus("Enhanced Cross Reaping") ? "Cross Reaping" : "Void Reaping");
			return TargetChoice.Best(job, rpr, reaping, ReaperData.Get("Grim Reaping"));
		}
		ActionDef perfectio = ReaperData.Get("Perfectio");
		if (job.CanUse(perfectio, rpr))
		{
			return perfectio;
		}
		ActionDef harvest = ReaperData.Get("Plentiful Harvest");
		if (job.CanUse(harvest, rpr))
		{
			return harvest;
		}
		ActionDef executioner = ReaperData.Get(rpr.HasStatus("Enhanced Gallows") ? "Executioner's Gallows" : "Executioner's Gibbet");
		if (job.CanUse(executioner, rpr))
		{
			return TargetChoice.Best(job, rpr, executioner, ReaperData.Get("Executioner's Guillotine"));
		}
		ActionDef reaver = ReaperData.Get(rpr.HasStatus("Enhanced Gallows") ? "Gallows" : "Gibbet");
		if (job.CanUse(reaver, rpr))
		{
			return TargetChoice.Best(job, rpr, reaver, ReaperData.Get("Guillotine"));
		}
		if (rpr.StatusRemaining("Death's Design") < 4.0)
		{
			return TargetChoice.Best(job, rpr, ReaperData.Get("Shadow of Death"), ReaperData.Get("Whorl of Death"));
		}
		if (rpr.Soul <= 50 && rpr.Cooldown("Soul Slice").ChargesAt(rpr.Time) > 0)
		{
			return TargetChoice.Best(job, rpr, ReaperData.Get("Soul Slice"), ReaperData.Get("Soul Scythe"));
		}
		if (areaChain)
		{
			if (!rpr.IsComboReady(ReaperData.Get("Nightmare Scythe")))
			{
				return ReaperData.Get("Spinning Scythe");
			}
			return ReaperData.Get("Nightmare Scythe");
		}
		string[] array = new string[2] { "Waxing Slice", "Infernal Slice" };
		for (int i = 0; i < array.Length; i++)
		{
			ActionDef action = ReaperData.Get(array[i]);
			if (rpr.IsComboReady(action))
			{
				return action;
			}
		}
		return ReaperData.Get("Slice");
	}

	private ActionDef? Weave(ReaperState rpr, IJobSim job, PlayerStats stats)
	{
		if (!WeaveFits(rpr, stats))
		{
			return null;
		}
		if (potionIndex < potionTimes.Count && rpr.Time + 1E-09 >= potionTimes[potionIndex] && Ready(rpr, job, "Gemdraught"))
		{
			potionIndex++;
			return ReaperData.Get("Gemdraught");
		}
		if (openerWeaveIndex < OpenerWeaves.Length)
		{
			PlannedWeave planned = OpenerWeaves[openerWeaveIndex];
			if (openerIndex > planned.AfterGcd + 1)
			{
				openerWeaveIndex++;
			}
			else
			{
				if (openerIndex > planned.AfterGcd && Ready(rpr, job, planned.Action))
				{
					openerWeaveIndex++;
					if (planned.Action == "Arcane Circle")
					{
						rpr.WeaveDelay = 0.6;
					}
					return ReaperData.Get(planned.Action);
				}
				if (openerIndex <= planned.AfterGcd)
				{
					return null;
				}
			}
		}
		string[] weaveOrder = WeaveOrder;
		foreach (string name in weaveOrder)
		{
			if ((name == "Enshroud" && (rpr.HasStatus("Soul Reaver") || rpr.HasStatus("Executioner"))) || (name == "Enshroud" && HoldEnshroudForBurst(rpr)) || (name == "Arcane Circle" && burstShroudPending) || (name == "Gluttony" && (rpr.HasStatus("Immortal Sacrifice") || rpr.HasStatus("Ideal Host"))) || (name == "Gluttony" && !rpr.HasStatus("Enshrouded") && UntilArcaneCircle(rpr) <= 10.0))
			{
				continue;
			}
			bool flag = ((name == "Unveiled Gibbet" || name == "Unveiled Gallows") ? true : false);
			if (flag && rpr.Cooldown("Gluttony").ChargesAt(rpr.Time) > 0 && rpr.Soul < 100)
			{
				continue;
			}
			flag = ((name == "Unveiled Gibbet" || name == "Unveiled Gallows") ? true : false);
			if (flag && (rpr.HasStatus("Ideal Host") || rpr.HasStatus("Immortal Sacrifice") || (rpr.Shroud >= 50 && !HoldEnshroudForBurst(rpr))))
			{
				continue;
			}
			ActionDef action = ReaperData.Get(name);
			if (Ready(rpr, job, name))
			{
				if (name == "Enshroud" && !rpr.HasStatus("Ideal Host") && IsBurstEnshroud(rpr))
				{
					burstShroudPending = true;
				}
				if ((!(name == "Unveiled Gibbet") && !(name == "Unveiled Gallows")) || 1 == 0)
				{
					return action;
				}
				return TargetChoice.Best(job, rpr, action, ReaperData.Get("Grim Swathe"));
			}
		}
		return null;
	}

	private static bool HoldEnshroudForBurst(ReaperState rpr)
	{
		if (rpr.HasStatus("Ideal Host"))
		{
			return false;
		}
		double untilCircle = UntilArcaneCircle(rpr);
		if (untilCircle > 4.0)
		{
			return untilCircle <= 30.0;
		}
		return false;
	}

	private static bool IsBurstEnshroud(ReaperState rpr)
	{
		return UntilArcaneCircle(rpr) <= 4.0;
	}

	private static double UntilArcaneCircle(ReaperState rpr)
	{
		return rpr.Cooldown("Arcane Circle").ReadyAt(rpr.Time) - rpr.Time;
	}

	private static bool WeaveFits(ReaperState rpr, PlayerStats stats)
	{
		return WeavePlanner.CanWeave(rpr, stats);
	}

	private static bool Ready(ReaperState rpr, IJobSim job, string name)
	{
		double earliest = Math.Max(rpr.Time, rpr.AnimationLockUntil);
		if (rpr.Cooldown(name).ChargesAt(earliest) > 0)
		{
			return job.CanUse(ReaperData.Get(name), rpr);
		}
		return false;
	}
}
