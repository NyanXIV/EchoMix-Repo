using System;
using System.Collections.Generic;
using System.Linq;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Sage;

public sealed class SageStandardRotation(IReadOnlyList<double>? potionTimes = null) : IRotation
{
	private readonly record struct PlannedWeave(int AfterGcd, string Action);

	private readonly List<double> potionTimes = (potionTimes ?? Array.Empty<double>()).ToList();

	private int openerIndex;

	private int openerWeaveIndex;

	private int potionIndex;

	public static readonly (string Timing, string Action, string Why)[] PrePullSteps = new(string, string, string)[3]
	{
		("-5.0s", "Eukrasia", "Pressed before the pull so the first global of the fight is the damage-over-time rather than the button that unlocks it. It deals nothing, so a player pays no global for it and neither should the model."),
		("-2.1s", "Gemdraught", "Ahead of the first Eukrasian Dosis III, because a damage-over-time snapshots its buffs when it is applied - Icy Veins: \"all 10 subsequent DoT ticks will receive these raid buffs.\""),
		("-1.5s", "Toxikon II", "Instant, and its long travel time means the damage lands as the fight starts without delaying the DoT. Costs an Addersting, which is regenerated pre-pull by shielding the party with Eukrasian Diagnosis or Prognosis II. The Balance publishes a Pneuma variant of this slot instead; the two openers are identical after the pull.")
	};

	public static readonly string[] OpenerSteps = new string[17]
	{
		"Eukrasia", "Toxikon II", "Gemdraught", "Eukrasian Dosis III", "Dosis III", "Dosis III", "Dosis III", "Phlegma III", "Psyche", "Phlegma III",
		"Dosis III", "Dosis III", "Dosis III", "Dosis III", "Eukrasia", "Eukrasian Dosis III", "Dosis III"
	};

	private static readonly string[] Opener = new string[12]
	{
		"Eukrasian Dosis III", "Dosis III", "Dosis III", "Dosis III", "Phlegma III", "Phlegma III", "Dosis III", "Dosis III", "Dosis III", "Dosis III",
		"Eukrasia", "Eukrasian Dosis III"
	};

	private static readonly PlannedWeave[] OpenerWeaves = new PlannedWeave[1]
	{
		new PlannedWeave(4, "Psyche")
	};

	private bool areaChain;

	public string Name => "7.55 Rotation";

	public void Reset(SimState state, PlayerStats stats)
	{
		areaChain = state.UseAreaRotation;
		openerIndex = 0;
		openerWeaveIndex = 0;
		potionIndex = 0;
		((SageState)state).ApplyStatus("Eukrasia", 30.0);
	}

	public ActionDef? NextAction(SimState state, IJobSim job, PlayerStats stats)
	{
		SageState sge = (SageState)state;
		ActionDef ability = Weave(sge, job, stats);
		if (ability != null)
		{
			return ability;
		}
		if (sge.Time + 1E-09 < sge.NextGcdAt)
		{
			return null;
		}
		if (openerIndex < Opener.Length)
		{
			ActionDef planned = SageData.Get(Opener[openerIndex]);
			openerIndex++;
			if (job.CanUse(planned, sge))
			{
				return planned;
			}
			sge.Count("opener.skipped");
			sge.Count("opener.skipped:" + planned.Name);
		}
		return NextGcd(sge, job);
	}

	private ActionDef NextGcd(SageState sge, IJobSim job)
	{
		ActionDef dot = First(sge, job, "Eukrasian Dosis III");
		if (dot != null)
		{
			return dot;
		}
		if (sge.DotExpiresAt <= sge.Time + 1.0)
		{
			ActionDef eukrasia = First(sge, job, "Eukrasia");
			if (eukrasia != null)
			{
				return eukrasia;
			}
		}
		ActionDef phlegma = First(sge, job, "Phlegma III");
		if (phlegma != null && sge.Cooldown("Phlegma III").ChargesAt(sge.Time) > 0)
		{
			return phlegma;
		}
		if (Ready(sge, job, "Pneuma"))
		{
			return SageData.Get("Pneuma");
		}
		return SageData.Get(areaChain ? "Dyskrasia II" : "Dosis III");
	}

	private ActionDef? Weave(SageState sge, IJobSim job, PlayerStats stats)
	{
		if (openerIndex == 0 && potionIndex < potionTimes.Count && sge.Time + 1E-09 >= potionTimes[potionIndex] && sge.Cooldown("Gemdraught").ChargesAt(sge.Time) > 0)
		{
			potionIndex++;
			return SageData.Get("Gemdraught");
		}
		if (!WeavePlanner.CanWeave(sge, stats))
		{
			return null;
		}
		if (potionIndex < potionTimes.Count && sge.Time + 1E-09 >= potionTimes[potionIndex] && sge.Cooldown("Gemdraught").ChargesAt(sge.Time) > 0)
		{
			potionIndex++;
			return SageData.Get("Gemdraught");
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
				if (openerIndex > planned.AfterGcd && Ready(sge, job, planned.Action))
				{
					openerWeaveIndex++;
					return SageData.Get(planned.Action);
				}
				if (openerIndex <= planned.AfterGcd)
				{
					return null;
				}
			}
		}
		if (Ready(sge, job, "Psyche"))
		{
			return SageData.Get("Psyche");
		}
		return null;
	}

	private static ActionDef? First(SageState sge, IJobSim job, params string[] names)
	{
		for (int i = 0; i < names.Length; i++)
		{
			ActionDef action = SageData.Get(names[i]);
			if (job.CanUse(action, sge))
			{
				return action;
			}
		}
		return null;
	}

	private static bool Ready(SageState sge, IJobSim job, string name)
	{
		ActionDef action = SageData.Get(name);
		double at = Math.Max(sge.Time, sge.AnimationLockUntil);
		if (!sge.HasCooldown(name) || sge.Cooldown(name).ChargesAt(at) > 0)
		{
			return job.CanUse(action, sge);
		}
		return false;
	}
}
