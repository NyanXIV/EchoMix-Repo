using System;
using System.Collections.Generic;
using System.Linq;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Summoner;

public sealed class SummonerStandardRotation(IReadOnlyList<double>? potionTimes = null) : IRotation
{
	private readonly record struct PlannedWeave(int AfterGcd, string Action);

	private readonly List<double> potionTimes = (potionTimes ?? Array.Empty<double>()).ToList();

	private int openerIndex;

	private int openerWeaveIndex;

	private int potionIndex;

	public static readonly (string Timing, string Action, string Why)[] PrePullSteps = new(string, string, string)[1] { ("-1.5s", "Ruin III", "The only hard cast in the opening. Lands as the fight starts so the first Solar Bahamut goes off on the pull rather than a global cooldown into it.") };

	public static readonly string[] OpenerSteps = new string[27]
	{
		"Ruin III", "Summon Solar Bahamut", "Gemdraught", "Umbral Impulse", "Searing Light", "Umbral Impulse", "Umbral Impulse", "Energy Drain", "Umbral Impulse", "Enkindle Solar Bahamut",
		"Necrotize", "Umbral Impulse", "Sunflare", "Necrotize", "Umbral Impulse", "Searing Flash", "Summon Titan II", "Topaz Rite", "Mountain Buster", "Topaz Rite",
		"Mountain Buster", "Topaz Rite", "Mountain Buster", "Topaz Rite", "Mountain Buster", "Summon Garuda II", "Slipstream"
	};

	private static readonly string[] Opener = new string[8] { "Summon Solar Bahamut", "Umbral Impulse", "Umbral Impulse", "Umbral Impulse", "Umbral Impulse", "Umbral Impulse", "Umbral Impulse", "Summon Titan II" };

	private static readonly PlannedWeave[] OpenerWeaves = new PlannedWeave[7]
	{
		new PlannedWeave(1, "Searing Light"),
		new PlannedWeave(3, "Energy Drain"),
		new PlannedWeave(4, "Enkindle Solar Bahamut"),
		new PlannedWeave(4, "Necrotize"),
		new PlannedWeave(5, "Sunflare"),
		new PlannedWeave(5, "Necrotize"),
		new PlannedWeave(6, "Searing Flash")
	};

	private const int OpenerPotionAfterGcd = 0;

	private const double NecrotizeClearWindow = 6.0;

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
		SummonerState smn = (SummonerState)state;
		ActionDef ability = Weave(smn, job, stats);
		if (ability != null)
		{
			return ability;
		}
		if (smn.Time + 1E-09 < smn.NextGcdAt)
		{
			return null;
		}
		if (openerIndex < Opener.Length)
		{
			ActionDef planned = SummonerData.Get(Opener[openerIndex]);
			openerIndex++;
			if (job.CanUse(planned, smn))
			{
				return planned;
			}
			smn.Count("opener.skipped");
			smn.Count("opener.skipped:" + planned.Name);
		}
		return NextGcd(smn, job);
	}

	private ActionDef NextGcd(SummonerState smn, IJobSim job)
	{
		if (areaChain)
		{
			ActionDef areaTrance = First(smn, job, "Umbral Flare", "Astral Flare", "Brand of Purgatory");
			if (areaTrance != null)
			{
				return areaTrance;
			}
		}
		ActionDef trance = First(smn, job, "Umbral Impulse", "Astral Impulse", "Fountain of Fire");
		if (trance != null)
		{
			return trance;
		}
		ActionDef ifrit = First(smn, job, "Crimson Cyclone", "Crimson Strike");
		if (ifrit != null)
		{
			return ifrit;
		}
		ActionDef garuda = First(smn, job, "Slipstream");
		if (garuda != null)
		{
			return garuda;
		}
		if (areaChain)
		{
			ActionDef areaRuin4 = First(smn, job, "Ruin IV");
			if (areaRuin4 != null)
			{
				return areaRuin4;
			}
		}
		if (areaChain)
		{
			ActionDef areaGemshine = First(smn, job, "Ruby Catastrophe", "Topaz Catastrophe", "Emerald Catastrophe");
			if (areaGemshine != null)
			{
				return areaGemshine;
			}
		}
		ActionDef gemshine = First(smn, job, "Ruby Rite", "Topaz Rite", "Emerald Rite");
		if (gemshine != null)
		{
			return gemshine;
		}
		ActionDef demi = First(smn, job, "Summon Solar Bahamut", "Summon Bahamut", "Summon Phoenix");
		if (demi != null && smn.Cooldown(demi.Name).ChargesAt(smn.Time) > 0)
		{
			return demi;
		}
		ActionDef egi = First(smn, job, "Summon Ifrit II", "Summon Titan II", "Summon Garuda II");
		if (egi != null)
		{
			return egi;
		}
		if (smn.ActiveDemi == null)
		{
			ActionDef ruin4 = First(smn, job, "Ruin IV");
			if (ruin4 != null)
			{
				return ruin4;
			}
		}
		return SummonerData.Get("Ruin III");
	}

	private ActionDef? Weave(SummonerState smn, IJobSim job, PlayerStats stats)
	{
		if (!WeavePlanner.CanWeave(smn, stats))
		{
			return null;
		}
		if (openerIndex > 0 && potionIndex < potionTimes.Count && smn.Time + 1E-09 >= potionTimes[potionIndex] && smn.Cooldown("Gemdraught").ChargesAt(smn.Time) > 0)
		{
			potionIndex++;
			return SummonerData.Get("Gemdraught");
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
				if (openerIndex > planned.AfterGcd && Ready(smn, job, planned.Action))
				{
					openerWeaveIndex++;
					return SummonerData.Get(planned.Action);
				}
				if (openerIndex <= planned.AfterGcd)
				{
					return null;
				}
			}
		}
		if (Ready(smn, job, "Searing Light"))
		{
			return SummonerData.Get("Searing Light");
		}
		ActionDef enkindle = First(smn, job, "Enkindle Solar Bahamut", "Enkindle Bahamut", "Enkindle Phoenix");
		if (enkindle != null && Ready(smn, job, enkindle.Name))
		{
			return enkindle;
		}
		ActionDef flow = First(smn, job, "Sunflare", "Deathflare", "Rekindle");
		if (flow != null)
		{
			return flow;
		}
		ActionDef flash = First(smn, job, "Searing Flash");
		if (flash != null)
		{
			return flash;
		}
		ActionDef buster = First(smn, job, "Mountain Buster");
		if (buster != null)
		{
			return buster;
		}
		if (!HoldNecrotizeForBurst(smn))
		{
			ActionDef necrotize = First(smn, job, "Necrotize");
			if (necrotize != null)
			{
				return necrotize;
			}
		}
		if (smn.Aetherflow == 0 && Ready(smn, job, "Energy Drain"))
		{
			return SummonerData.Get("Energy Drain");
		}
		return null;
	}

	private static bool HoldNecrotizeForBurst(SummonerState smn)
	{
		if (smn.Aetherflow <= 0)
		{
			return false;
		}
		if (smn.HasStatus("Searing Light"))
		{
			return false;
		}
		double untilDrain = smn.Cooldown("Energy Drain").ReadyAt(smn.Time) - smn.Time;
		if (untilDrain <= 6.0)
		{
			return false;
		}
		return smn.Cooldown("Searing Light").ReadyAt(smn.Time) - smn.Time < untilDrain;
	}

	private static ActionDef? First(SummonerState smn, IJobSim job, params string[] names)
	{
		for (int i = 0; i < names.Length; i++)
		{
			ActionDef action = SummonerData.Get(names[i]);
			if (job.CanUse(action, smn))
			{
				return action;
			}
		}
		return null;
	}

	private static bool Ready(SummonerState smn, IJobSim job, string name)
	{
		ActionDef action = SummonerData.Get(name);
		double at = Math.Max(smn.Time, smn.AnimationLockUntil);
		if (!smn.HasCooldown(name) || smn.Cooldown(name).ChargesAt(at) > 0)
		{
			return job.CanUse(action, smn);
		}
		return false;
	}
}
