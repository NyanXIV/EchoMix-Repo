using System;
using System.Collections.Generic;
using System.Linq;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Machinist;

public sealed class MachinistStandardRotation(IReadOnlyList<double>? potionTimes = null, bool prePullReassemble = true) : IRotation
{
	private readonly record struct PlannedWeave(int AfterGcd, string Action);

	private readonly List<double> potionTimes = (potionTimes ?? Array.Empty<double>()).ToList();

	private int openerIndex;

	private int openerWeaveIndex;

	private int potionIndex;

	public static readonly (string Timing, string Action, string Why)[] PrePullSteps = new(string, string, string)[1] { ("-1.5s", "Reassemble", "Puts a guaranteed critical direct hit on the Air Anchor that opens the fight. Worth almost nothing measured - 0.00% on a dummy, +0.03% in a raid - because it starts the recast early rather than creating an extra use. Free, so it may as well be pressed.") };

	public static readonly string[] OpenerSteps = new string[27]
	{
		"Air Anchor", "Gemdraught", "Double Check", "Checkmate", "Drill", "Barrel Stabilizer", "Double Check", "Checkmate", "Chain Saw", "Excavator",
		"Automaton Queen", "Wildfire", "Full Metal Field", "Hypercharge", "Double Check", "Blazing Shot", "Checkmate", "Blazing Shot", "Double Check", "Blazing Shot",
		"Checkmate", "Blazing Shot", "Double Check", "Blazing Shot", "Checkmate", "Reassemble", "Drill"
	};

	private static readonly string[] Opener = new string[5] { "Air Anchor", "Drill", "Chain Saw", "Excavator", "Full Metal Field" };

	private static readonly PlannedWeave[] OpenerWeaves = new PlannedWeave[9]
	{
		new PlannedWeave(0, "Double Check"),
		new PlannedWeave(0, "Checkmate"),
		new PlannedWeave(1, "Barrel Stabilizer"),
		new PlannedWeave(1, "Double Check"),
		new PlannedWeave(1, "Checkmate"),
		new PlannedWeave(3, "Automaton Queen"),
		new PlannedWeave(3, "Wildfire"),
		new PlannedWeave(4, "Hypercharge"),
		new PlannedWeave(4, "Double Check")
	};

	private bool areaChain;

	private const double PrePullLead = 1.5;

	private static readonly string[] GcdPriority = new string[5] { "Full Metal Field", "Excavator", "Chain Saw", "Air Anchor", "Drill" };

	public string Name => "7.55 Rotation";

	public void Reset(SimState state, PlayerStats stats)
	{
		openerIndex = 0;
		potionIndex = 0;
		openerWeaveIndex = 0;
		areaChain = state.UseAreaRotation;
		if (prePullReassemble)
		{
			state.Cooldown("Reassemble").Use(-1.5);
			state.ApplyStatus("Reassembled", 3.5);
		}
	}

	public ActionDef? NextAction(SimState state, IJobSim job, PlayerStats stats)
	{
		MachinistState mch = (MachinistState)state;
		ActionDef ability = Weave(mch, job, stats);
		if (ability != null)
		{
			return ability;
		}
		if (mch.Time + 1E-09 < mch.NextGcdAt)
		{
			return null;
		}
		if (openerIndex < Opener.Length)
		{
			ActionDef planned = MachinistData.Get(Opener[openerIndex]);
			openerIndex++;
			if (job.CanUse(planned, mch))
			{
				return planned;
			}
			mch.Count("opener.skipped");
			mch.Count("opener.skipped:" + planned.Name);
		}
		return NextGcd(mch, job);
	}

	private ActionDef PlannedNextGcd(MachinistState mch, IJobSim job)
	{
		if (openerIndex >= Opener.Length)
		{
			return NextGcd(mch, job, Math.Max(mch.Time, mch.NextGcdAt));
		}
		return MachinistData.Get(Opener[openerIndex]);
	}

	private ActionDef NextGcd(MachinistState mch, IJobSim job)
	{
		return NextGcd(mch, job, mch.Time);
	}

	private ActionDef NextGcd(MachinistState mch, IJobSim job, double at)
	{
		ActionDef blazing = MachinistData.Get("Blazing Shot");
		if (job.CanUse(blazing, mch))
		{
			return TargetChoice.Best(job, mch, blazing, MachinistData.Get("Auto Crossbow"));
		}
		string[] gcdPriority = GcdPriority;
		foreach (string name in gcdPriority)
		{
			ActionDef action = MachinistData.Get(name);
			if ((!(action.Cooldown > 0.0) || mch.Cooldown(name).ChargesAt(at) > 0) && (!(name == "Full Metal Field") || FullMetalFieldIsDue(mch)) && job.CanUse(action, mch))
			{
				if (name == "Drill" && BioblasterWins(job, mch))
				{
					return MachinistData.Get("Bioblaster");
				}
				return action;
			}
		}
		if (areaChain)
		{
			return MachinistData.Get("Scattergun");
		}
		gcdPriority = new string[2] { "Heated Clean Shot", "Heated Slug Shot" };
		for (int i = 0; i < gcdPriority.Length; i++)
		{
			ActionDef action2 = MachinistData.Get(gcdPriority[i]);
			if (job.CanUse(action2, mch))
			{
				return action2;
			}
		}
		return MachinistData.Get("Heated Split Shot");
	}

	private static bool BioblasterWins(IJobSim job, MachinistState mch)
	{
		ActionDef bioblaster = MachinistData.Get("Bioblaster");
		return ((double)bioblaster.Potency + 250.0) * bioblaster.TargetMultiplier(mch.Targets) > TargetChoice.Value(job, mch, MachinistData.Get("Drill"));
	}

	private static bool WildfireIsDue(MachinistState mch, IJobSim job)
	{
		if (!mch.HasStatus("Full Metal Machinist"))
		{
			return job.CanUse(MachinistData.Get("Hypercharge"), mch);
		}
		if (mch.StatusRemaining("Full Metal Machinist") <= 6.0)
		{
			return true;
		}
		string[] array = new string[2] { "Excavator", "Chain Saw" };
		foreach (string name in array)
		{
			ActionDef tool = MachinistData.Get(name);
			if ((tool.Cooldown <= 0.0 || mch.Cooldown(name).ChargesAt(mch.Time) > 0) && job.CanUse(tool, mch))
			{
				return false;
			}
		}
		return true;
	}

	private static bool FullMetalFieldIsDue(MachinistState mch)
	{
		if (!mch.HasStatus("Wildfire"))
		{
			return mch.StatusRemaining("Full Metal Machinist") <= 5.0;
		}
		return true;
	}

	private ActionDef? Weave(MachinistState mch, IJobSim job, PlayerStats stats)
	{
		if (!WeavePlanner.CanWeave(mch, stats))
		{
			return null;
		}
		if (potionIndex < potionTimes.Count && mch.Time + 1E-09 >= potionTimes[potionIndex] && Ready(mch, "Gemdraught"))
		{
			potionIndex++;
			return MachinistData.Get("Gemdraught");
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
				if (openerIndex > planned.AfterGcd && Ready(mch, planned.Action) && job.CanUse(MachinistData.Get(planned.Action), mch))
				{
					openerWeaveIndex++;
					return MachinistData.Get(planned.Action);
				}
				if (openerIndex <= planned.AfterGcd)
				{
					return null;
				}
			}
		}
		if (Ready(mch, "Barrel Stabilizer") && job.CanUse(MachinistData.Get("Barrel Stabilizer"), mch))
		{
			return MachinistData.Get("Barrel Stabilizer");
		}
		ActionDef nextGcd = PlannedNextGcd(mch, job);
		if (Ready(mch, "Wildfire") && WildfireIsDue(mch, job))
		{
			return MachinistData.Get("Wildfire");
		}
		if (!mch.HasStatus("Full Metal Machinist") && !mch.HasStatus("Overheated") && Ready(mch, "Hypercharge") && job.CanUse(MachinistData.Get("Hypercharge"), mch))
		{
			return MachinistData.Get("Hypercharge");
		}
		bool inBurst = mch.HasStatus("Full Metal Machinist") || mch.HasStatus("Wildfire");
		if (Ready(mch, "Automaton Queen") && (mch.Battery >= 90 || (inBurst && mch.Battery >= 50)))
		{
			return MachinistData.Get("Automaton Queen");
		}
		if (nextGcd.Name == "Drill" && !mch.HasStatus("Reassembled") && Ready(mch, "Reassemble"))
		{
			return MachinistData.Get("Reassemble");
		}
		string[] array = new string[2] { "Double Check", "Checkmate" };
		foreach (string name in array)
		{
			if (Ready(mch, name) && (mch.Cooldown(name).ChargesAt(mch.Time) >= MachinistData.Get(name).MaxCharges || WeavePlanner.FitsWithoutClipping(mch)))
			{
				return MachinistData.Get(name);
			}
		}
		return null;
	}

	private static bool Ready(MachinistState mch, string name)
	{
		return mch.Cooldown(name).ChargesAt(Math.Max(mch.Time, mch.AnimationLockUntil)) > 0;
	}
}
