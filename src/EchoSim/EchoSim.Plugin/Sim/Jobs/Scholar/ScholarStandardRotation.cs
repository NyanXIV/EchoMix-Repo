using System;
using System.Collections.Generic;
using System.Linq;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Scholar;

public sealed class ScholarStandardRotation(IReadOnlyList<double>? potionTimes = null) : IRotation
{
	private readonly record struct PlannedWeave(int AfterGcd, string Action);

	private readonly List<double> potionTimes = (potionTimes ?? Array.Empty<double>()).ToList();

	private int openerIndex;

	private int openerWeaveIndex;

	private int potionIndex;

	public static readonly (string Timing, string Action, string Why)[] PrePullSteps = new(string, string, string)[1] { ("-1.5s", "Broil IV", "The only pre-pull cast. Lands as the fight starts, so Biolysis goes up on the first global cooldown rather than a hard cast being spent getting there.") };

	public static readonly string[] OpenerSteps = new string[23]
	{
		"Broil IV", "Gemdraught", "Biolysis", "Aetherflow", "Broil IV", "Chain Stratagem", "Broil IV", "Energy Drain", "Broil IV", "Energy Drain",
		"Broil IV", "Energy Drain", "Broil IV", "Dissipation", "Broil IV", "Baneful Impaction", "Broil IV", "Energy Drain", "Broil IV", "Energy Drain",
		"Broil IV", "Energy Drain", "Biolysis"
	};

	private static readonly string[] Opener = new string[11]
	{
		"Biolysis", "Broil IV", "Broil IV", "Broil IV", "Broil IV", "Broil IV", "Broil IV", "Broil IV", "Broil IV", "Broil IV",
		"Biolysis"
	};

	private static readonly PlannedWeave[] OpenerWeaves = new PlannedWeave[10]
	{
		new PlannedWeave(0, "Aetherflow"),
		new PlannedWeave(1, "Chain Stratagem"),
		new PlannedWeave(2, "Energy Drain"),
		new PlannedWeave(3, "Energy Drain"),
		new PlannedWeave(4, "Energy Drain"),
		new PlannedWeave(5, "Dissipation"),
		new PlannedWeave(6, "Baneful Impaction"),
		new PlannedWeave(7, "Energy Drain"),
		new PlannedWeave(8, "Energy Drain"),
		new PlannedWeave(9, "Energy Drain")
	};

	private bool areaChain;

	public string Name => "7.55 Rotation";

	public void Reset(SimState state, PlayerStats stats)
	{
		areaChain = state.UseAreaRotation;
		openerIndex = 0;
		potionIndex = 0;
	}

	public ActionDef? NextAction(SimState state, IJobSim job, PlayerStats stats)
	{
		ScholarState sch = (ScholarState)state;
		ActionDef ability = Weave(sch, job, stats);
		if (ability != null)
		{
			return ability;
		}
		if (sch.Time + 1E-09 < sch.NextGcdAt)
		{
			return null;
		}
		if (openerIndex < Opener.Length)
		{
			ActionDef planned = ScholarData.Get(Opener[openerIndex]);
			openerIndex++;
			if (job.CanUse(planned, sch))
			{
				return planned;
			}
			sch.Count("opener.skipped");
			sch.Count("opener.skipped:" + planned.Name);
		}
		return NextGcd(sch, job);
	}

	private ActionDef NextGcd(ScholarState sch, IJobSim job)
	{
		if (sch.DotExpiresAt <= sch.Time + 2.5)
		{
			ActionDef biolysis = First(sch, job, "Biolysis");
			if (biolysis != null)
			{
				return biolysis;
			}
		}
		return ScholarData.Get(areaChain ? "Art of War II" : "Broil IV");
	}

	private ActionDef? Weave(ScholarState sch, IJobSim job, PlayerStats stats)
	{
		if (openerIndex == 0 && potionIndex < potionTimes.Count && sch.Time + 1E-09 >= potionTimes[potionIndex] && sch.Cooldown("Gemdraught").ChargesAt(sch.Time) > 0)
		{
			potionIndex++;
			return ScholarData.Get("Gemdraught");
		}
		if (!WeavePlanner.CanWeave(sch, stats))
		{
			return null;
		}
		if (potionIndex < potionTimes.Count && sch.Time + 1E-09 >= potionTimes[potionIndex] && sch.Cooldown("Gemdraught").ChargesAt(sch.Time) > 0)
		{
			potionIndex++;
			return ScholarData.Get("Gemdraught");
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
				if (openerIndex > planned.AfterGcd && Ready(sch, job, planned.Action))
				{
					openerWeaveIndex++;
					return ScholarData.Get(planned.Action);
				}
				if (openerIndex <= planned.AfterGcd)
				{
					return null;
				}
			}
		}
		if (Ready(sch, job, "Chain Stratagem"))
		{
			return ScholarData.Get("Chain Stratagem");
		}
		if (Ready(sch, job, "Baneful Impaction"))
		{
			return ScholarData.Get("Baneful Impaction");
		}
		if (Ready(sch, job, "Aetherflow"))
		{
			return ScholarData.Get("Aetherflow");
		}
		if (Ready(sch, job, "Dissipation"))
		{
			return ScholarData.Get("Dissipation");
		}
		if (Ready(sch, job, "Energy Drain"))
		{
			return ScholarData.Get("Energy Drain");
		}
		return null;
	}

	private static ActionDef? First(ScholarState sch, IJobSim job, params string[] names)
	{
		for (int i = 0; i < names.Length; i++)
		{
			ActionDef action = ScholarData.Get(names[i]);
			if (job.CanUse(action, sch))
			{
				return action;
			}
		}
		return null;
	}

	private static bool Ready(ScholarState sch, IJobSim job, string name)
	{
		ActionDef action = ScholarData.Get(name);
		double at = Math.Max(sch.Time, sch.AnimationLockUntil);
		if (!sch.HasCooldown(name) || sch.Cooldown(name).ChargesAt(at) > 0)
		{
			return job.CanUse(action, sch);
		}
		return false;
	}
}
