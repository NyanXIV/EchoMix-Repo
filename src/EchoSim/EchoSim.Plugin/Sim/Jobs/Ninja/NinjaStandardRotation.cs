using System;
using System.Collections.Generic;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Ninja;

public sealed class NinjaStandardRotation(bool includeOpener = true, IReadOnlyList<double>? potionTimes = null) : IRotation
{
	private readonly record struct PlannedWeave(int AfterGcd, string Action);

	private const int MaxWeavesPerGcd = 2;

	private const double SuitonLead = 18.0;

	public static readonly (string Timing, string Action, string Why)[] PrePullSteps = new(string, string, string)[1] { ("-6.5s", "Ten, Chi, Jin", "The three mudra presses, held rather than cast. They deal no damage and do not engage the boss, so they are the only part of the opener that happens before the pull. Suiton itself is the pull - it is an attack, and casting it starts the fight.") };

	private static readonly string[] Opener = new string[10] { "Suiton", "Spinning Edge", "Gust Slash", "Phantom Kamaitachi", "Armor Crush", "Raiton", "Fleeting Raiju", "Fleeting Raiju", "Raiton", "Fleeting Raiju" };

	private static readonly PlannedWeave[] OpenerWeaves = new PlannedWeave[6]
	{
		new PlannedWeave(0, "Kassatsu"),
		new PlannedWeave(2, "Dokumori"),
		new PlannedWeave(2, "Bunshin"),
		new PlannedWeave(4, "Kunai's Bane"),
		new PlannedWeave(4, "Dream Within a Dream"),
		new PlannedWeave(5, "Ten Chi Jin")
	};

	private int openerIndex = ((!includeOpener) ? int.MaxValue : 0);

	private int openerWeaveIndex;

	private int potionIndex;

	private int weavesSinceGcd;

	private double weaveWindowMark = double.NegativeInfinity;

	private bool areaCombo;

	public string Name => "7.55 Rotation (rebuilt)";

	public static IReadOnlyList<string> OpenerSteps => ["Suiton", "Kassatsu", "Gemdraught", "Spinning Edge", "Gust Slash", "Dokumori", "Bunshin", "Phantom Kamaitachi", "Armor Crush", "Kunai's Bane",
		"Dream Within a Dream", "Hyosho Ranryu", "Raiton", "Ten Chi Jin", "Fuma Shuriken (TCJ)", "Raiton (TCJ)", "Suiton (TCJ)", "Meisui", "Fleeting Raiju", "Zesho Meppo",
		"Tenri Jindo", "Fleeting Raiju", "Bhavacakra"];

	public void Reset(SimState state, PlayerStats stats)
	{
		openerIndex = ((!includeOpener) ? int.MaxValue : 0);
		openerWeaveIndex = ((!includeOpener) ? int.MaxValue : 0);
		potionIndex = 0;
		weavesSinceGcd = 0;
		weaveWindowMark = double.NegativeInfinity;
		areaCombo = state.UseAreaRotation;
		state.AnimationLockUntil = -1.5;
	}

	public ActionDef? NextAction(SimState state, IJobSim job, PlayerStats stats)
	{
		NinjaState nin = (NinjaState)state;
		if (nin.NextGcdAt > weaveWindowMark + 1E-09)
		{
			weaveWindowMark = nin.NextGcdAt;
			weavesSinceGcd = 0;
		}
		if (nin.HasStatus("Ten Chi Jin"))
		{
			return nin.TcjStep switch
			{
				0 => NinjaData.Get("Fuma Shuriken (TCJ)"), 
				1 => NinjaData.Get("Raiton (TCJ)"), 
				_ => NinjaData.Get("Suiton (TCJ)"), 
			};
		}
		ActionDef ability = NextWeave(nin, job, stats);
		if (ability != null)
		{
			weavesSinceGcd++;
			if (ability.Name == "Gemdraught")
			{
				potionIndex++;
			}
			return ability;
		}
		if (nin.Time + 1E-09 < nin.NextGcdAt)
		{
			return null;
		}
		if (nin.HasStatus("Kassatsu") && nin.HasStatus("Kunai's Bane"))
		{
			return KassatsuNinjutsu(nin, job);
		}
		if (openerIndex < Opener.Length)
		{
			ActionDef planned = NinjaData.Get(Opener[openerIndex]);
			openerIndex++;
			if (job.CanUse(planned, nin))
			{
				return planned;
			}
			nin.Count("opener.skipped");
			nin.Count($"opener.skipped:{planned.Name}@{openerIndex}");
		}
		return NextGcd(nin, job);
	}

	private static string Spender(NinjaState s, IJobSim job, string single, string area)
	{
		return TargetChoice.Best(job, s, NinjaData.Get(single), NinjaData.Get(area)).Name;
	}

	private ActionDef? NextWeave(NinjaState s, IJobSim job, PlayerStats stats)
	{
		if (weavesSinceGcd >= 2)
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
				if (openerIndex > planned.AfterGcd && s.Cooldown(planned.Action).ChargesAt(Math.Max(s.Time, s.AnimationLockUntil)) > 0 && job.CanUse(NinjaData.Get(planned.Action), s))
				{
					openerWeaveIndex++;
					return NinjaData.Get(planned.Action);
				}
				if (openerIndex <= planned.AfterGcd)
				{
					if (openerIndex <= 0 || !PotionDue(s))
					{
						return null;
					}
					return NinjaData.Get("Gemdraught");
				}
			}
		}
		bool inBurst = s.HasStatus("Kunai's Bane");
		double kunaiIn = ReadyIn(s, "Kunai's Bane");
		bool kunaiSoon = kunaiIn <= 4.0;
		(string, bool)[] array = new(string, bool)[11]
		{
			("Gemdraught", PotionDue(s)),
			("Dokumori", true),
			("Kassatsu", !s.HasStatus("Kassatsu") && kunaiIn <= 6.0),
			("Kunai's Bane", s.HasStatus("Shadow Walker")),
			("Bunshin", s.Ninki >= 50),
			("Ten Chi Jin", inBurst),
			("Dream Within a Dream", inBurst || !kunaiSoon),
			("Meisui", s.HasStatus("Shadow Walker") && inBurst),
			("Tenri Jindo", s.HasStatus("Tenri Jindo Ready")),
			(Spender(s, job, "Zesho Meppo", "Deathfrog Medium"), s.HasStatus("Higi") && (inBurst || s.StatusRemaining("Higi") < 6.0)),
			(Spender(s, job, "Bhavacakra", "Hellfrog Medium"), inBurst || s.Ninki >= 90 || kunaiIn > 12.0)
		};
		for (int i = 0; i < array.Length; i++)
		{
			(string, bool) tuple = array[i];
			var (name, _) = tuple;
			if (tuple.Item2)
			{
				ActionDef action = NinjaData.Get(name);
				if (job.CanUse(action, s) && WeaveAllowed(s, action, stats))
				{
					return action;
				}
			}
		}
		return null;
	}

	private static bool WeaveAllowed(SimState s, ActionDef action, PlayerStats stats)
	{
		if (s.HasCooldown(action.Name) && s.Cooldown(action.Name).ReadyAt(s.Time) > s.Time + 1E-09)
		{
			return false;
		}
		return WeavePlanner.CanWeave(s, stats, action.AnimationLock);
	}

	private bool PotionDue(SimState s)
	{
		if (potionTimes != null && potionIndex < potionTimes.Count)
		{
			return s.Time >= potionTimes[potionIndex] - 0.5;
		}
		return false;
	}

	private static ActionDef KassatsuNinjutsu(NinjaState s, IJobSim job)
	{
		return TargetChoice.Best(job, s, NinjaData.Get("Hyosho Ranryu"), NinjaData.Get("Goka Mekkyaku"));
	}

	private ActionDef NextGcd(NinjaState s, IJobSim job)
	{
		bool inBurst = s.HasStatus("Kunai's Bane");
		double kunaiIn = ReadyIn(s, "Kunai's Bane");
		int mudraCharges = s.Cooldown("Mudra").ChargesAt(s.Time);
		if (s.HasStatus("Kassatsu") && (inBurst || s.StatusRemaining("Kassatsu") < 4.0))
		{
			return KassatsuNinjutsu(s, job);
		}
		if (s.HasStatus("Phantom Kamaitachi Ready"))
		{
			return NinjaData.Get("Phantom Kamaitachi");
		}
		bool bankForBurst = !inBurst && kunaiIn <= 12.0;
		if (s.StatusStacks("Raiju Ready") > 0 && (inBurst || s.StatusStacks("Raiju Ready") >= 3 || s.StatusRemaining("Raiju Ready") < 8.0 || !bankForBurst))
		{
			return NinjaData.Get("Fleeting Raiju");
		}
		if (!s.HasStatus("Shadow Walker") && kunaiIn <= 18.0 && mudraCharges > 0)
		{
			return NinjaData.Get("Suiton");
		}
		if (mudraCharges >= 2 || (mudraCharges > 0 && (inBurst || !bankForBurst)))
		{
			return TargetChoice.Best(job, s, NinjaData.Get("Raiton"), NinjaData.Get("Katon"));
		}
		bool comboAlive = s.ComboExpiresAt > s.Time;
		if (areaCombo)
		{
			if (!comboAlive || !(s.LastComboAction == "Death Blossom"))
			{
				return NinjaData.Get("Death Blossom");
			}
			return NinjaData.Get("Hakke Mujinsatsu");
		}
		if (comboAlive && s.LastComboAction == "Gust Slash")
		{
			if (s.Kazematoi > 1)
			{
				return NinjaData.Get("Aeolian Edge");
			}
			return NinjaData.Get("Armor Crush");
		}
		if (comboAlive && s.LastComboAction == "Spinning Edge")
		{
			return NinjaData.Get("Gust Slash");
		}
		return NinjaData.Get("Spinning Edge");
	}

	private static double ReadyIn(SimState s, string action)
	{
		if (!s.HasCooldown(action))
		{
			return 0.0;
		}
		return Math.Max(0.0, s.Cooldown(action).ReadyAt(s.Time) - s.Time);
	}
}
