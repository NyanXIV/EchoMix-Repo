using System;
using System.Collections.Generic;
using System.Linq;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Dancer;

public sealed class DancerStandardRotation(IReadOnlyList<double>? potionTimes = null) : IRotation
{
	private readonly List<double> potionTimes = (potionTimes ?? Array.Empty<double>()).ToList();

	private int openerIndex;

	private int potionIndex;

	public static readonly (string Timing, string Action, string Why)[] PrePullSteps = new(string, string, string)[1] { ("-15s", "Standard Step", "Dance the two steps before the pull so the finish lands at zero, putting Standard Finish and Last Dance Ready up for free.") };

	public static readonly string[] OpenerSteps = new string[20]
	{
		"Double Standard Finish", "Gemdraught", "Technical Step", "Entrechat", "Emboite", "Pirouette", "Jete", "Quadruple Technical Finish", "Devilment", "Tillana",
		"Flourish", "Fan Dance IV", "Dance of the Dawn", "Fan Dance III", "Last Dance", "Finishing Move", "Saber Dance", "Starfall Dance", "Last Dance", "Saber Dance"
	};

	private static readonly string[] Opener = new string[1] { "Technical Step" };

	private bool areaChain;

	private static readonly string[] GcdPriority = new string[8] { "Finishing Move", "Tillana", "Dance of the Dawn", "Last Dance", "Starfall Dance", "Fountainfall", "Reverse Cascade", "Saber Dance" };

	public string Name => "7.55 Rotation";

	public void Reset(SimState state, PlayerStats stats)
	{
		openerIndex = 0;
		potionIndex = 0;
		areaChain = state.UseAreaRotation;
		DancerState obj = (DancerState)state;
		obj.StepsRemaining = 0;
		obj.DancingTechnical = false;
		obj.FinishReady = true;
		obj.Cooldown("Standard Step").Use(-15.0);
	}

	public ActionDef? NextAction(SimState state, IJobSim job, PlayerStats stats)
	{
		DancerState dnc = (DancerState)state;
		ActionDef ability = Weave(dnc, job, stats);
		if (ability != null)
		{
			return ability;
		}
		if (dnc.Time + 1E-09 < dnc.NextGcdAt)
		{
			return null;
		}
		if (dnc.StepsRemaining > 0)
		{
			return DancerData.Get("Dance Step");
		}
		if (dnc.FinishReady)
		{
			return DancerData.Get(dnc.DancingTechnical ? "Quadruple Technical Finish" : "Double Standard Finish");
		}
		if (openerIndex < Opener.Length)
		{
			ActionDef planned = DancerData.Get(Opener[openerIndex]);
			openerIndex++;
			if (job.CanUse(planned, dnc))
			{
				return planned;
			}
			dnc.Count("opener.skipped");
			dnc.Count("opener.skipped:" + planned.Name);
		}
		return NextGcd(dnc, job);
	}

	private ActionDef NextGcd(DancerState dnc, IJobSim job)
	{
		if (Ready(dnc, "Technical Step"))
		{
			return DancerData.Get("Technical Step");
		}
		if (!dnc.HasStatus("Finishing Move Ready") && Ready(dnc, "Standard Step"))
		{
			return DancerData.Get("Standard Step");
		}
		if (dnc.Esprit >= 80 && !dnc.HasStatus("Dance of the Dawn Ready") && job.CanUse(DancerData.Get("Saber Dance"), dnc))
		{
			return DancerData.Get("Saber Dance");
		}
		string[] gcdPriority = GcdPriority;
		foreach (string name in gcdPriority)
		{
			ActionDef action = DancerData.Get(name);
			if ((!(action.Cooldown > 0.0) || Ready(dnc, name)) && (!(name == "Saber Dance") || !dnc.HasStatus("Dance of the Dawn Ready")) && job.CanUse(action, dnc))
			{
				if (!(name == "Reverse Cascade"))
				{
					if (name == "Fountainfall")
					{
						return TargetChoice.Best(job, dnc, action, DancerData.Get("Bloodshower"));
					}
					return action;
				}
				return TargetChoice.Best(job, dnc, action, DancerData.Get("Rising Windmill"));
			}
		}
		if (areaChain)
		{
			ActionDef bladeshower = DancerData.Get("Bladeshower");
			if (!job.CanUse(bladeshower, dnc))
			{
				return DancerData.Get("Windmill");
			}
			return bladeshower;
		}
		ActionDef fountain = DancerData.Get("Fountain");
		if (!job.CanUse(fountain, dnc))
		{
			return DancerData.Get("Cascade");
		}
		return fountain;
	}

	private ActionDef? Weave(DancerState dnc, IJobSim job, PlayerStats stats)
	{
		if (!WeavePlanner.CanWeave(dnc, stats))
		{
			return null;
		}
		if (potionIndex < potionTimes.Count && dnc.Time + 1E-09 >= potionTimes[potionIndex] && dnc.Cooldown("Gemdraught").ChargesAt(dnc.Time) > 0)
		{
			potionIndex++;
			return DancerData.Get("Gemdraught");
		}
		if (Ready(dnc, "Devilment") && dnc.HasStatus("Technical Finish"))
		{
			return DancerData.Get("Devilment");
		}
		string[] array = new string[2] { "Fan Dance IV", "Fan Dance III" };
		foreach (string name in array)
		{
			if (job.CanUse(DancerData.Get(name), dnc))
			{
				return DancerData.Get(name);
			}
		}
		if (Ready(dnc, "Flourish") && FlourishIsDue(dnc))
		{
			return DancerData.Get("Flourish");
		}
		if (dnc.Feathers > 0 && (dnc.Feathers >= 3 || dnc.HasStatus("Technical Finish")))
		{
			return TargetChoice.Best(job, dnc, DancerData.Get("Fan Dance"), DancerData.Get("Fan Dance II"));
		}
		return null;
	}

	private static bool FlourishIsDue(DancerState dnc)
	{
		if (dnc.HasStatus("Threefold Fan Dance") || dnc.HasStatus("Fourfold Fan Dance"))
		{
			return false;
		}
		if (dnc.HasStatus("Technical Finish"))
		{
			return true;
		}
		if (dnc.DancingTechnical && (dnc.StepsRemaining > 0 || dnc.FinishReady))
		{
			return false;
		}
		if (dnc.Cooldown("Technical Step").ReadyAt(dnc.Time) - dnc.Time <= 15.0)
		{
			return false;
		}
		if (!dnc.HasStatus("Silken Symmetry") && !dnc.HasStatus("Silken Flow") && !dnc.HasStatus("Flourishing Symmetry"))
		{
			return !dnc.HasStatus("Flourishing Flow");
		}
		return false;
	}

	private static bool Ready(DancerState dnc, string name)
	{
		ActionDef action = DancerData.Get(name);
		double at = Math.Max(dnc.Time, dnc.AnimationLockUntil);
		if (dnc.HasCooldown(name) && dnc.Cooldown(name).ChargesAt(at) <= 0)
		{
			return false;
		}
		string[] sharesCooldownWith = action.SharesCooldownWith;
		foreach (string shared in sharesCooldownWith)
		{
			if (dnc.HasCooldown(shared) && dnc.Cooldown(shared).ChargesAt(at) <= 0)
			{
				return false;
			}
		}
		return true;
	}
}
