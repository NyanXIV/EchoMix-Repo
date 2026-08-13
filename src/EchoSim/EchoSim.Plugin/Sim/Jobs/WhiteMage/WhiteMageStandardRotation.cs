using System;
using System.Collections.Generic;
using System.Linq;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.WhiteMage;

public sealed class WhiteMageStandardRotation(IReadOnlyList<double>? potionTimes = null) : IRotation
{
	private readonly record struct PlannedWeave(int AfterGcd, string Action);

	private readonly List<double> potionTimes = (potionTimes ?? Array.Empty<double>()).ToList();

	private int openerIndex;

	private int openerWeaveIndex;

	private int potionIndex;

	public static readonly (string Timing, string Action, string Why)[] PrePullSteps = new(string, string, string)[1] { ("-1.5s", "Glare III", "The only pre-pull cast. Lands as the fight starts, so Dia goes up on the first global cooldown rather than a hard cast being spent getting there.") };

	public static readonly string[] OpenerSteps = new string[13]
	{
		"Glare III", "Gemdraught", "Dia", "Glare III", "Glare III", "Presence of Mind", "Afflatus Misery", "Assize", "Glare IV", "Glare IV",
		"Glare IV", "Glare III", "Glare III"
	};

	private static readonly string[] Opener = new string[7] { "Dia", "Glare III", "Glare III", "Afflatus Misery", "Glare IV", "Glare IV", "Glare IV" };

	private static readonly PlannedWeave[] OpenerWeaves = new PlannedWeave[2]
	{
		new PlannedWeave(2, "Presence of Mind"),
		new PlannedWeave(3, "Assize")
	};

	private bool areaChain;

	public string Name => "7.55 Rotation";

	public void Reset(SimState state, PlayerStats stats)
	{
		areaChain = state.UseAreaRotation;
		openerIndex = 0;
		openerWeaveIndex = 0;
		potionIndex = 0;
		WhiteMageState obj = (WhiteMageState)state;
		obj.Lilies = 3;
		obj.BloodLily = 3;
	}

	public ActionDef? NextAction(SimState state, IJobSim job, PlayerStats stats)
	{
		WhiteMageState whm = (WhiteMageState)state;
		ActionDef ability = Weave(whm, job, stats);
		if (ability != null)
		{
			return ability;
		}
		if (whm.Time + 1E-09 < whm.NextGcdAt)
		{
			return null;
		}
		if (openerIndex < Opener.Length)
		{
			ActionDef planned = WhiteMageData.Get(Opener[openerIndex]);
			openerIndex++;
			if (job.CanUse(planned, whm))
			{
				return planned;
			}
			whm.Count("opener.skipped");
			whm.Count("opener.skipped:" + planned.Name);
		}
		return NextGcd(whm, job);
	}

	private ActionDef NextGcd(WhiteMageState whm, IJobSim job)
	{
		ActionDef misery = First(whm, job, "Afflatus Misery");
		if (misery != null)
		{
			return misery;
		}
		ActionDef glare4 = First(whm, job, "Glare IV");
		if (glare4 != null)
		{
			return glare4;
		}
		if (whm.DotExpiresAt <= whm.Time + 2.5)
		{
			ActionDef dia = First(whm, job, "Dia");
			if (dia != null)
			{
				return dia;
			}
		}
		if (whm.Lilies >= 3)
		{
			ActionDef rapture = First(whm, job, "Afflatus Rapture");
			if (rapture != null)
			{
				return rapture;
			}
		}
		return WhiteMageData.Get(areaChain ? "Holy III" : "Glare III");
	}

	private ActionDef? Weave(WhiteMageState whm, IJobSim job, PlayerStats stats)
	{
		if (openerIndex == 0 && potionIndex < potionTimes.Count && whm.Time + 1E-09 >= potionTimes[potionIndex] && whm.Cooldown("Gemdraught").ChargesAt(whm.Time) > 0)
		{
			potionIndex++;
			return WhiteMageData.Get("Gemdraught");
		}
		if (!WeavePlanner.CanWeave(whm, stats))
		{
			return null;
		}
		if (potionIndex < potionTimes.Count && whm.Time + 1E-09 >= potionTimes[potionIndex] && whm.Cooldown("Gemdraught").ChargesAt(whm.Time) > 0)
		{
			potionIndex++;
			return WhiteMageData.Get("Gemdraught");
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
				if (openerIndex > planned.AfterGcd && Ready(whm, job, planned.Action))
				{
					openerWeaveIndex++;
					return WhiteMageData.Get(planned.Action);
				}
				if (openerIndex <= planned.AfterGcd)
				{
					return null;
				}
			}
		}
		if (Ready(whm, job, "Presence of Mind"))
		{
			return WhiteMageData.Get("Presence of Mind");
		}
		if (Ready(whm, job, "Assize"))
		{
			return WhiteMageData.Get("Assize");
		}
		return null;
	}

	private static ActionDef? First(WhiteMageState whm, IJobSim job, params string[] names)
	{
		for (int i = 0; i < names.Length; i++)
		{
			ActionDef action = WhiteMageData.Get(names[i]);
			if (job.CanUse(action, whm))
			{
				return action;
			}
		}
		return null;
	}

	private static bool Ready(WhiteMageState whm, IJobSim job, string name)
	{
		ActionDef action = WhiteMageData.Get(name);
		double at = Math.Max(whm.Time, whm.AnimationLockUntil);
		if (!whm.HasCooldown(name) || whm.Cooldown(name).ChargesAt(at) > 0)
		{
			return job.CanUse(action, whm);
		}
		return false;
	}
}
