using System;
using System.Collections.Generic;
using System.Linq;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Warrior;

public sealed class WarriorStandardRotation(IReadOnlyList<double>? potionTimes = null) : IRotation
{
	private readonly record struct PlannedWeave(int AfterGcd, string Action);

	private readonly List<double> potionTimes = (potionTimes ?? Array.Empty<double>()).ToList();

	private int openerIndex;

	private int openerWeaveIndex;

	private int potionIndex;

	public static readonly (string Timing, string Action, string Why)[] PrePullSteps = new(string, string, string)[1] { ("-0.7s", "Tomahawk", "The pull, and what the Infuriate behind it weaves under. Both guides open on it and so does the reference parse. It is a ranged 150 rather than a damage decision - the simulation starts its clock on Heavy Swing, because a global cooldown spent before the timer is free to a player and is not free to a fixed-length model.") };

	public static readonly string[] OpenerSteps = new string[19]
	{
		"Infuriate", "Heavy Swing", "Maim", "Storm's Eye", "Inner Release", "Gemdraught", "Inner Chaos", "Upheaval", "Onslaught", "Fell Cleave",
		"Onslaught", "Fell Cleave", "Onslaught", "Fell Cleave", "Primal Wrath", "Infuriate", "Primal Rend", "Primal Ruination", "Inner Chaos"
	};

	private static readonly string[] Opener = new string[10] { "Heavy Swing", "Maim", "Storm's Eye", "Inner Chaos", "Fell Cleave", "Fell Cleave", "Fell Cleave", "Primal Rend", "Primal Ruination", "Inner Chaos" };

	private static readonly PlannedWeave[] OpenerWeaves = new PlannedWeave[9]
	{
		new PlannedWeave(-1, "Infuriate"),
		new PlannedWeave(2, "Inner Release"),
		new PlannedWeave(2, "Gemdraught"),
		new PlannedWeave(3, "Upheaval"),
		new PlannedWeave(3, "Onslaught"),
		new PlannedWeave(4, "Onslaught"),
		new PlannedWeave(5, "Onslaught"),
		new PlannedWeave(6, "Primal Wrath"),
		new PlannedWeave(6, "Infuriate")
	};

	private bool areaChain;

	public string Name => "7.55 Rotation";

	public void Reset(SimState state, PlayerStats stats)
	{
		areaChain = state.UseAreaRotation;
		openerIndex = 0;
		openerWeaveIndex = 0;
		potionIndex = 0;
	}

	public ActionDef? NextAction(SimState state, IJobSim job, PlayerStats stats)
	{
		WarriorState war = (WarriorState)state;
		ActionDef ability = Weave(war, job, stats);
		if (ability != null)
		{
			return ability;
		}
		if (war.Time + 1E-09 < war.NextGcdAt)
		{
			return null;
		}
		if (openerIndex < Opener.Length)
		{
			ActionDef planned = WarriorData.Get(Opener[openerIndex]);
			openerIndex++;
			if (job.CanUse(planned, war))
			{
				return planned;
			}
			war.Count("opener.skipped");
			war.Count("opener.skipped:" + planned.Name);
		}
		return NextGcd(war, job);
	}

	private ActionDef NextGcd(WarriorState war, IJobSim job)
	{
		if (war.IsComboReady(WarriorData.Get("Storm's Eye")))
		{
			return WarriorData.Get((war.StatusRemaining("Surging Tempest") <= 30.0) ? "Storm's Eye" : "Storm's Path");
		}
		ActionDef maim = First(war, job, "Maim");
		if (maim != null)
		{
			return maim;
		}
		ActionDef chaos = First(war, job, "Inner Chaos");
		if (chaos != null)
		{
			return TargetChoice.Best(job, war, chaos, WarriorData.Get("Chaotic Cyclone"));
		}
		if (war.HasStatus("Inner Release"))
		{
			ActionDef free = First(war, job, "Fell Cleave");
			if (free != null)
			{
				return TargetChoice.Best(job, war, free, WarriorData.Get("Decimate"));
			}
		}
		ActionDef primal = First(war, job, "Primal Ruination", "Primal Rend");
		if (primal != null)
		{
			return primal;
		}
		if (war.Beast >= 50)
		{
			ActionDef cleave = First(war, job, "Fell Cleave");
			if (cleave != null)
			{
				return TargetChoice.Best(job, war, cleave, WarriorData.Get("Decimate"));
			}
		}
		if (areaChain)
		{
			return WarriorData.Get(war.IsComboReady(WarriorData.Get("Mythril Tempest")) ? "Mythril Tempest" : "Overpower");
		}
		return WarriorData.Get("Heavy Swing");
	}

	private ActionDef? Weave(WarriorState war, IJobSim job, PlayerStats stats)
	{
		if (openerWeaveIndex < OpenerWeaves.Length)
		{
			PlannedWeave pull = OpenerWeaves[openerWeaveIndex];
			if (pull.AfterGcd < 0 && openerIndex == 0)
			{
				if (Ready(war, job, pull.Action))
				{
					openerWeaveIndex++;
					return WarriorData.Get(pull.Action);
				}
				openerWeaveIndex++;
			}
		}
		if (!WeavePlanner.CanWeave(war, stats))
		{
			return null;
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
				if (openerIndex > planned.AfterGcd && Ready(war, job, planned.Action) && (planned.Action != "Gemdraught" || PotionDue(war)))
				{
					openerWeaveIndex++;
					if (planned.Action == "Gemdraught")
					{
						potionIndex++;
					}
					return WarriorData.Get(planned.Action);
				}
				if (openerIndex <= planned.AfterGcd)
				{
					return null;
				}
			}
		}
		if (PotionDue(war))
		{
			potionIndex++;
			return WarriorData.Get("Gemdraught");
		}
		if (war.HasStatus("Surging Tempest") && Ready(war, job, "Inner Release"))
		{
			return WarriorData.Get("Inner Release");
		}
		if (Ready(war, job, "Primal Wrath"))
		{
			return WarriorData.Get("Primal Wrath");
		}
		if (Ready(war, job, "Upheaval"))
		{
			return TargetChoice.Best(job, war, WarriorData.Get("Upheaval"), WarriorData.Get("Orogeny"));
		}
		if (!war.HasStatus("Nascent Chaos") && war.Beast <= 50 && Ready(war, job, "Infuriate"))
		{
			return WarriorData.Get("Infuriate");
		}
		if (war.HasStatus("Inner Release") && Ready(war, job, "Onslaught"))
		{
			return WarriorData.Get("Onslaught");
		}
		if (war.Cooldown("Onslaught").ChargesAt(war.Time) >= WarriorData.Get("Onslaught").MaxCharges && Ready(war, job, "Onslaught"))
		{
			return WarriorData.Get("Onslaught");
		}
		return null;
	}

	private static ActionDef? First(WarriorState war, IJobSim job, params string[] names)
	{
		for (int i = 0; i < names.Length; i++)
		{
			ActionDef action = WarriorData.Get(names[i]);
			if (job.CanUse(action, war))
			{
				return action;
			}
		}
		return null;
	}

	private bool PotionDue(WarriorState war)
	{
		if (potionIndex < potionTimes.Count && war.Time + 1E-09 >= potionTimes[potionIndex])
		{
			return war.Cooldown("Gemdraught").ChargesAt(war.Time) > 0;
		}
		return false;
	}

	private static bool Ready(WarriorState war, IJobSim job, string name)
	{
		ActionDef action = WarriorData.Get(name);
		double earliest = Math.Max(war.Time, war.AnimationLockUntil);
		if (!war.HasCooldown(name) || war.Cooldown(name).ChargesAt(earliest) > 0)
		{
			return job.CanUse(action, war);
		}
		return false;
	}
}
