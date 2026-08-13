using System;
using System.Collections.Generic;
using System.Linq;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.DarkKnight;

public sealed class DarkKnightStandardRotation(IReadOnlyList<double>? potionTimes = null) : IRotation
{
	private readonly record struct PlannedWeave(int AfterGcd, string Action);

	private readonly List<double> potionTimes = (potionTimes ?? Array.Empty<double>()).ToList();

	private int openerIndex;

	private int openerWeaveIndex;

	private int potionIndex;

	private const int MpReserve = 3000;

	private const int MpSpendFreelyAbove = 7000;

	private const double DarksideFloor = 10.0;

	public static readonly (string Timing, string Action, string Why)[] PrePullSteps = new(string, string, string)[2]
	{
		("-1.0s", "Unmend", "The pull. The Balance: \"Unmend is used to delay the opener slightly to account for raid buff application time, as well as to start our GCD rolling as early as possible.\" The simulation starts its clock on Hard Slash, because a global cooldown spent before the timer is free to a player and is not free to a fixed-length model."),
		("-0.5s", "Gemdraught", "Behind Unmend, which is where both guides put it - Icy Veins: use the Gemdraught \"shortly before your Hard Slash\". A player pays nothing for it there. THE MODEL PRESSES IT AT 1.20s INSTEAD, in the first weave slot after Hard Slash, and that is deliberate: the pull slot already belongs to Edge of Shadow, so taking it for the potion as well would push Hard Slash and the entire fight back six tenths of a second to buy 1.2 seconds of a thirty-second buff over the weakest weaponskill in the job. The slot it does take is empty either way, so the model pays nothing for it.")
	};

	public static readonly string[] OpenerSteps = new string[20]
	{
		"Edge of Shadow", "Hard Slash", "Gemdraught", "Living Shadow", "Syphon Strike", "Souleater", "Delirium", "Disesteem", "Salted Earth", "Edge of Shadow",
		"Scarlet Delirium", "Shadowbringer", "Edge of Shadow", "Comeuppance", "Carve and Spit", "Edge of Shadow", "Torcleaver", "Shadowbringer", "Bloodspiller", "Salt and Darkness"
	};

	private static readonly string[] Opener = new string[8] { "Hard Slash", "Syphon Strike", "Souleater", "Disesteem", "Scarlet Delirium", "Comeuppance", "Torcleaver", "Bloodspiller" };

	private static readonly PlannedWeave[] OpenerWeaves = new PlannedWeave[11]
	{
		new PlannedWeave(-1, "Edge of Shadow"),
		new PlannedWeave(0, "Living Shadow"),
		new PlannedWeave(2, "Delirium"),
		new PlannedWeave(3, "Salted Earth"),
		new PlannedWeave(3, "Edge of Shadow"),
		new PlannedWeave(4, "Shadowbringer"),
		new PlannedWeave(4, "Edge of Shadow"),
		new PlannedWeave(5, "Carve and Spit"),
		new PlannedWeave(5, "Edge of Shadow"),
		new PlannedWeave(6, "Shadowbringer"),
		new PlannedWeave(7, "Salt and Darkness")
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
		DarkKnightState drk = (DarkKnightState)state;
		ActionDef ability = Weave(drk, job, stats);
		if (ability != null)
		{
			return ability;
		}
		if (drk.Time + 1E-09 < drk.NextGcdAt)
		{
			return null;
		}
		if (openerIndex < Opener.Length)
		{
			ActionDef planned = DarkKnightData.Get(Opener[openerIndex]);
			openerIndex++;
			if (job.CanUse(planned, drk))
			{
				return planned;
			}
			drk.Count("opener.skipped");
			drk.Count("opener.skipped:" + planned.Name);
		}
		return NextGcd(drk, job);
	}

	private ActionDef NextGcd(DarkKnightState drk, IJobSim job)
	{
		ActionDef pending = First(drk, job, "Souleater", "Syphon Strike");
		if (pending != null)
		{
			return pending;
		}
		ActionDef delirium = First(drk, job, "Torcleaver", "Comeuppance", "Scarlet Delirium");
		if (delirium != null)
		{
			return TargetChoice.Best(job, drk, delirium, DarkKnightData.Get("Impalement"));
		}
		ActionDef disesteem = First(drk, job, "Disesteem");
		if (disesteem != null)
		{
			return disesteem;
		}
		if (drk.Blood >= 50)
		{
			ActionDef spiller = First(drk, job, "Bloodspiller");
			if (spiller != null)
			{
				return TargetChoice.Best(job, drk, spiller, DarkKnightData.Get("Quietus"));
			}
		}
		if (areaChain)
		{
			return DarkKnightData.Get(drk.IsComboReady(DarkKnightData.Get("Stalwart Soul")) ? "Stalwart Soul" : "Unleash");
		}
		return DarkKnightData.Get("Hard Slash");
	}

	private ActionDef? Weave(DarkKnightState drk, IJobSim job, PlayerStats stats)
	{
		if (openerWeaveIndex < OpenerWeaves.Length)
		{
			PlannedWeave pull = OpenerWeaves[openerWeaveIndex];
			if (pull.AfterGcd < 0 && openerIndex == 0)
			{
				openerWeaveIndex++;
				if (Ready(drk, job, pull.Action))
				{
					return DarkKnightData.Get(pull.Action);
				}
			}
		}
		if (!WeavePlanner.CanWeave(drk, stats))
		{
			return null;
		}
		if (potionIndex < potionTimes.Count && drk.Time + 1E-09 >= potionTimes[potionIndex] && drk.Cooldown("Gemdraught").ChargesAt(drk.Time) > 0)
		{
			potionIndex++;
			return DarkKnightData.Get("Gemdraught");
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
				if (openerIndex > planned.AfterGcd && Ready(drk, job, planned.Action))
				{
					openerWeaveIndex++;
					return DarkKnightData.Get(planned.Action);
				}
				if (openerIndex <= planned.AfterGcd)
				{
					return null;
				}
			}
		}
		if (drk.HasStatus("Darkside") && drk.StatusRemaining("Darkside") < 10.0 && Ready(drk, job, "Edge of Shadow"))
		{
			return EdgeOrFlood(drk, job);
		}
		if (Ready(drk, job, "Living Shadow"))
		{
			return DarkKnightData.Get("Living Shadow");
		}
		if (Ready(drk, job, "Delirium"))
		{
			return DarkKnightData.Get("Delirium");
		}
		if (Ready(drk, job, "Shadowbringer"))
		{
			return DarkKnightData.Get("Shadowbringer");
		}
		if (Ready(drk, job, "Carve and Spit"))
		{
			return TargetChoice.Best(job, drk, DarkKnightData.Get("Carve and Spit"), DarkKnightData.Get("Abyssal Drain"));
		}
		if (Ready(drk, job, "Salt and Darkness"))
		{
			return DarkKnightData.Get("Salt and Darkness");
		}
		if (Ready(drk, job, "Salted Earth"))
		{
			return DarkKnightData.Get("Salted Earth");
		}
		double mp = drk.MpAt(drk.Time);
		if (Ready(drk, job, "Edge of Shadow") && (mp >= 7000.0 || mp >= 6000.0))
		{
			return EdgeOrFlood(drk, job);
		}
		return null;
	}

	private static ActionDef EdgeOrFlood(DarkKnightState drk, IJobSim job)
	{
		return TargetChoice.Best(job, drk, DarkKnightData.Get("Edge of Shadow"), DarkKnightData.Get("Flood of Shadow"));
	}

	private static ActionDef? First(DarkKnightState drk, IJobSim job, params string[] names)
	{
		for (int i = 0; i < names.Length; i++)
		{
			ActionDef action = DarkKnightData.Get(names[i]);
			if (job.CanUse(action, drk))
			{
				return action;
			}
		}
		return null;
	}

	private static bool Ready(DarkKnightState drk, IJobSim job, string name)
	{
		ActionDef action = DarkKnightData.Get(name);
		double earliest = Math.Max(drk.Time, drk.AnimationLockUntil);
		if (!drk.HasCooldown(name) || drk.Cooldown(name).ChargesAt(earliest) > 0)
		{
			return job.CanUse(action, drk);
		}
		return false;
	}
}
