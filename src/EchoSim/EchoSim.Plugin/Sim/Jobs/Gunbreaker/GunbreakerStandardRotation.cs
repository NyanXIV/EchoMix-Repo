using System;
using System.Collections.Generic;
using System.Linq;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Gunbreaker;

public sealed class GunbreakerStandardRotation(IReadOnlyList<double>? potionTimes = null) : IRotation
{
	private readonly record struct PlannedWeave(int AfterGcd, string Action);

	private readonly List<double> potionTimes = (potionTimes ?? Array.Empty<double>()).ToList();

	private int openerIndex;

	private int openerWeaveIndex;

	private int potionIndex;

	private const double CartridgeHold = 10.0;

	private const double GnashingChainSeconds = 5.0;

	public static readonly (string Timing, string Action, string Why)[] PrePullSteps = new(string, string, string)[1] { ("-0.7s", "Lightning Shot", "The pull, and what the Bloodfest behind it weaves under. Both guides open on it and so does the reference parse; the Balance calls it \"heavily suggested for MT threat generation and buff alignment\". The simulation starts its clock on Keen Edge, because a global cooldown spent before the timer is free to a player and is not free to a fixed-length model.") };

	public static readonly string[] OpenerSteps = new string[21]
	{
		"Bloodfest", "Keen Edge", "Brutal Shell", "No Mercy", "Gemdraught", "Gnashing Fang", "Jugular Rip", "Bow Shock", "Double Down", "Blasting Zone",
		"Sonic Break", "Savage Claw", "Abdomen Tear", "Wicked Talon", "Eye Gouge", "Reign of Beasts", "Noble Blood", "Lion Heart", "Solid Barrel", "Gnashing Fang",
		"Jugular Rip"
	};

	private static readonly string[] Opener = new string[12]
	{
		"Keen Edge", "Brutal Shell", "Gnashing Fang", "Double Down", "Sonic Break", "Savage Claw", "Wicked Talon", "Reign of Beasts", "Noble Blood", "Lion Heart",
		"Solid Barrel", "Gnashing Fang"
	};

	private static readonly PlannedWeave[] OpenerWeaves = new PlannedWeave[5]
	{
		new PlannedWeave(-1, "Bloodfest"),
		new PlannedWeave(1, "No Mercy"),
		new PlannedWeave(1, "Gemdraught"),
		new PlannedWeave(2, "Bow Shock"),
		new PlannedWeave(3, "Blasting Zone")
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
		GunbreakerState gnb = (GunbreakerState)state;
		ActionDef ability = Weave(gnb, job, stats);
		if (ability != null)
		{
			return ability;
		}
		if (gnb.Time + 1E-09 < gnb.NextGcdAt)
		{
			return null;
		}
		if (openerIndex < Opener.Length)
		{
			ActionDef planned = GunbreakerData.Get(Opener[openerIndex]);
			openerIndex++;
			if (job.CanUse(planned, gnb))
			{
				return planned;
			}
			gnb.Count("opener.skipped");
			gnb.Count("opener.skipped:" + planned.Name);
		}
		return NextGcd(gnb, job);
	}

	private ActionDef NextGcd(GunbreakerState gnb, IJobSim job)
	{
		ActionDef fang = First(gnb, job, "Wicked Talon", "Savage Claw");
		if (fang != null)
		{
			return fang;
		}
		ActionDef reign = First(gnb, job, "Lion Heart", "Noble Blood");
		if (reign != null)
		{
			return reign;
		}
		ActionDef pending = First(gnb, job, "Solid Barrel", "Brutal Shell");
		if (pending != null)
		{
			return pending;
		}
		if (gnb.HasStatus("No Mercy"))
		{
			ActionDef sonic = First(gnb, job, "Sonic Break");
			if (sonic != null)
			{
				return sonic;
			}
		}
		if (Ready(gnb, job, "Double Down"))
		{
			return GunbreakerData.Get("Double Down");
		}
		ActionDef reignStart = First(gnb, job, "Reign of Beasts");
		if (reignStart != null)
		{
			return reignStart;
		}
		if (!(gnb.Cooldown("Double Down").ReadyAt(gnb.Time) - gnb.Time < 5.0) && Ready(gnb, job, "Gnashing Fang"))
		{
			return GunbreakerData.Get("Gnashing Fang");
		}
		ActionDef lateSonic = First(gnb, job, "Sonic Break");
		if (lateSonic != null)
		{
			return lateSonic;
		}
		int reserve = ((gnb.Cooldown("Double Down").ReadyAt(gnb.Time) - gnb.Time < 10.0) ? 2 : 0);
		if (gnb.Cartridges >= gnb.CartridgeCap || gnb.Cartridges > reserve)
		{
			ActionDef burst = First(gnb, job, "Burst Strike");
			if (burst != null)
			{
				return TargetChoice.Best(job, gnb, burst, GunbreakerData.Get("Fated Circle"));
			}
		}
		if (areaChain)
		{
			return GunbreakerData.Get(gnb.IsComboReady(GunbreakerData.Get("Demon Slaughter")) ? "Demon Slaughter" : "Demon Slice");
		}
		return GunbreakerData.Get("Keen Edge");
	}

	private ActionDef? Weave(GunbreakerState gnb, IJobSim job, PlayerStats stats)
	{
		if (openerWeaveIndex < OpenerWeaves.Length)
		{
			PlannedWeave pull = OpenerWeaves[openerWeaveIndex];
			if (pull.AfterGcd < 0 && openerIndex == 0)
			{
				openerWeaveIndex++;
				if (Ready(gnb, job, pull.Action))
				{
					return GunbreakerData.Get(pull.Action);
				}
			}
		}
		if (!WeavePlanner.CanWeave(gnb, stats))
		{
			return null;
		}
		ActionDef continuation = First(gnb, job, "Eye Gouge", "Abdomen Tear", "Jugular Rip", "Hypervelocity", "Fated Brand");
		if (continuation != null)
		{
			return continuation;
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
				if (openerIndex > planned.AfterGcd && Ready(gnb, job, planned.Action) && (planned.Action != "Gemdraught" || PotionDue(gnb)))
				{
					openerWeaveIndex++;
					if (planned.Action == "Gemdraught")
					{
						potionIndex++;
					}
					return GunbreakerData.Get(planned.Action);
				}
				if (openerIndex <= planned.AfterGcd)
				{
					return null;
				}
			}
		}
		if (PotionDue(gnb))
		{
			potionIndex++;
			return GunbreakerData.Get("Gemdraught");
		}
		if (Ready(gnb, job, "No Mercy"))
		{
			return GunbreakerData.Get("No Mercy");
		}
		if (Ready(gnb, job, "Bloodfest"))
		{
			return GunbreakerData.Get("Bloodfest");
		}
		if (Ready(gnb, job, "Blasting Zone"))
		{
			return GunbreakerData.Get("Blasting Zone");
		}
		if (Ready(gnb, job, "Bow Shock"))
		{
			return GunbreakerData.Get("Bow Shock");
		}
		return null;
	}

	private static ActionDef? First(GunbreakerState gnb, IJobSim job, params string[] names)
	{
		foreach (string name in names)
		{
			ActionDef action = GunbreakerData.Get(name);
			if (job.CanUse(action, gnb) && (!gnb.HasCooldown(name) || gnb.Cooldown(name).ChargesAt(gnb.Time) > 0))
			{
				return action;
			}
		}
		return null;
	}

	private bool PotionDue(GunbreakerState gnb)
	{
		if (potionIndex < potionTimes.Count && gnb.Time + 1E-09 >= potionTimes[potionIndex])
		{
			return gnb.Cooldown("Gemdraught").ChargesAt(gnb.Time) > 0;
		}
		return false;
	}

	private static bool Ready(GunbreakerState gnb, IJobSim job, string name)
	{
		ActionDef action = GunbreakerData.Get(name);
		double earliest = Math.Max(gnb.Time, gnb.AnimationLockUntil);
		if (!gnb.HasCooldown(name) || gnb.Cooldown(name).ChargesAt(earliest) > 0)
		{
			return job.CanUse(action, gnb);
		}
		return false;
	}
}
