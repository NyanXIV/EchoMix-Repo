using System;
using System.Collections.Generic;
using System.Linq;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Viper;

public sealed class ViperStandardRotation(IReadOnlyList<double>? potionTimes = null) : IRotation
{
	private readonly List<double> potionTimes = (potionTimes ?? Array.Empty<double>()).ToList();

	private int openerIndex;

	private int potionIndex;

	private bool burstComboPending;

	public static readonly (string Timing, string Action, string Why)[] PrePullSteps = new(string, string, string)[1] { ("-0.5s", "Slither", "Closes to melee range so the first weaponskill lands the instant the timer hits zero. Deals nothing and costs no global cooldown.") };

	public static readonly string[] OpenerSteps = new string[29]
	{
		"Reaving Fangs", "Serpent's Ire", "Swiftskin's Sting", "Vicewinder", "Gemdraught", "Hunter's Coil", "Twinfang Bite", "Twinblood Bite", "Swiftskin's Coil", "Twinblood Bite",
		"Twinfang Bite", "Reawaken", "First Generation", "First Legacy", "Second Generation", "Second Legacy", "Third Generation", "Third Legacy", "Fourth Generation", "Fourth Legacy",
		"Ouroboros", "Uncoiled Fury", "Uncoiled Twinfang", "Uncoiled Twinblood", "Uncoiled Fury", "Uncoiled Twinfang", "Uncoiled Twinblood", "Hindsbane Fang", "Death Rattle"
	};

	private static readonly string[] Opener = new string[14]
	{
		"Reaving Fangs", "Swiftskin's Sting", "Vicewinder", "Hunter's Coil", "Swiftskin's Coil", "Reawaken", "First Generation", "Second Generation", "Third Generation", "Fourth Generation",
		"Ouroboros", "Uncoiled Fury", "Uncoiled Fury", "Hindsbane Fang"
	};

	private static readonly (string Sting, string Finisher)[] FinisherCycle = new(string, string)[4]
	{
		("Hunter's Sting", "Flanksting Strike"),
		("Hunter's Sting", "Hindsting Strike"),
		("Swiftskin's Sting", "Flanksbane Fang"),
		("Swiftskin's Sting", "Hindsbane Fang")
	};

	private bool areaChain;

	private const double ReawakenBankWindow = 30.0;

	private const int OpenerPotionAfterGcd = 2;

	public string Name => "7.55 Rotation";

	public void Reset(SimState state, PlayerStats stats)
	{
		openerIndex = 0;
		potionIndex = 0;
		burstComboPending = false;
		areaChain = state.UseAreaRotation;
		((ViperState)state).FinisherCycle = 3;
	}

	public ActionDef? NextAction(SimState state, IJobSim job, PlayerStats stats)
	{
		ViperState vpr = (ViperState)state;
		ActionDef ability = Weave(vpr, job, stats);
		if (ability != null)
		{
			return ability;
		}
		if (vpr.Time + 1E-09 < vpr.NextGcdAt)
		{
			return null;
		}
		if (openerIndex < Opener.Length)
		{
			ActionDef planned = ViperData.Get(Opener[openerIndex]);
			openerIndex++;
			if (job.CanUse(planned, vpr))
			{
				return planned;
			}
			vpr.Count("opener.skipped");
			vpr.Count($"opener.skipped:{planned.Name}@{openerIndex}");
		}
		return NextGcd(vpr, job);
	}

	private ActionDef NextGcd(ViperState vpr, IJobSim job)
	{
		if (vpr.HasStatus("Reawakened"))
		{
			return ViperData.Get(vpr.AnguineTribute switch
			{
				5 => "First Generation", 
				4 => "Second Generation", 
				3 => "Third Generation", 
				2 => "Fourth Generation", 
				_ => "Ouroboros", 
			});
		}
		bool burstFiller = burstComboPending;
		burstComboPending = false;
		ActionDef reawaken = ViperData.Get("Reawaken");
		if (job.CanUse(reawaken, vpr) && !burstFiller && !HoldReawakenForBurst(vpr))
		{
			return reawaken;
		}
		(string, string)[] array = new(string, string)[2]
		{
			("Hunter's Coil", "Hunter's Den"),
			("Swiftskin's Coil", "Swiftskin's Den")
		};
		for (int i = 0; i < array.Length; i++)
		{
			(string, string) tuple = array[i];
			string coil = tuple.Item1;
			string den = tuple.Item2;
			ActionDef action = ViperData.Get(coil);
			if (job.CanUse(action, vpr))
			{
				return TargetChoice.Best(job, vpr, action, ViperData.Get(den));
			}
		}
		if (!burstFiller && vpr.Cooldown("Vicewinder").ChargesAt(vpr.Time) > 0)
		{
			return TargetChoice.Best(job, vpr, ViperData.Get("Vicewinder"), ViperData.Get("Vicepit"));
		}
		if (!burstFiller && vpr.RattlingCoil > 0)
		{
			return ViperData.Get("Uncoiled Fury");
		}
		string lastComboAction;
		if (areaChain)
		{
			string bite = ((vpr.FinisherCycle < 2) ? "Hunter's Bite" : "Swiftskin's Bite");
			if (vpr.LastComboAction == bite)
			{
				return ViperData.Get((vpr.FinisherCycle % 2 == 0) ? "Jagged Maw" : "Bloodied Maw");
			}
			lastComboAction = vpr.LastComboAction;
			if ((lastComboAction == "Steel Maw" || lastComboAction == "Reaving Maw") ? true : false)
			{
				return ViperData.Get(bite);
			}
			return ViperData.Get((vpr.FinisherCycle < 2) ? "Steel Maw" : "Reaving Maw");
		}
		var (sting, finisher) = FinisherCycle[vpr.FinisherCycle];
		if (vpr.LastComboAction == sting)
		{
			return ViperData.Get(finisher);
		}
		lastComboAction = vpr.LastComboAction;
		if ((lastComboAction == "Steel Fangs" || lastComboAction == "Reaving Fangs") ? true : false)
		{
			return ViperData.Get(sting);
		}
		return ViperData.Get((vpr.FinisherCycle < 2) ? "Steel Fangs" : "Reaving Fangs");
	}

	private ActionDef? Weave(ViperState vpr, IJobSim job, PlayerStats stats)
	{
		if (!WeaveFits(vpr, stats))
		{
			return null;
		}
		string pending = vpr.PendingLegacy;
		if (pending != null && Ready(vpr, job, pending))
		{
			return ViperData.Get(pending);
		}
		if ((openerIndex >= Opener.Length || openerIndex > 2) && potionIndex < potionTimes.Count && vpr.Time + 1E-09 >= potionTimes[potionIndex] && Ready(vpr, job, "Gemdraught"))
		{
			potionIndex++;
			return ViperData.Get("Gemdraught");
		}
		if (Ready(vpr, job, "Serpent's Ire") && !vpr.HasStatus("Ready to Reawaken"))
		{
			burstComboPending = openerIndex >= Opener.Length;
			return ViperData.Get("Serpent's Ire");
		}
		return null;
	}

	private static bool HoldReawakenForBurst(ViperState vpr)
	{
		if (vpr.HasStatus("Ready to Reawaken"))
		{
			return false;
		}
		return vpr.Cooldown("Serpent's Ire").ReadyAt(vpr.Time) - vpr.Time <= 30.0;
	}

	private static bool Ready(ViperState vpr, IJobSim job, string name)
	{
		double earliest = Math.Max(vpr.Time, vpr.AnimationLockUntil);
		if (vpr.Cooldown(name).ChargesAt(earliest) > 0)
		{
			return job.CanUse(ViperData.Get(name), vpr);
		}
		return false;
	}

	private static bool WeaveFits(ViperState vpr, PlayerStats stats)
	{
		return WeavePlanner.CanWeave(vpr, stats);
	}
}
