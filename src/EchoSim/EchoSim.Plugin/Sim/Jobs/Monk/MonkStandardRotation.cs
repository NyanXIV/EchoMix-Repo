using System;
using System.Collections.Generic;
using System.Linq;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Monk;

public sealed class MonkStandardRotation(IReadOnlyList<double>? potionTimes = null) : IRotation
{
	private readonly record struct PlannedWeave(int AfterGcd, string Action);

	private readonly List<double> potionTimes = (potionTimes ?? Array.Empty<double>()).ToList();

	private int openerIndex;

	private int openerWeaveIndex;

	private int potionIndex;

	private int blitzCount;

	private int lunarWindowsSinceSolar;

	public static readonly (string Timing, string Action, string Why)[] PrePullSteps = new(string, string, string)[1] { ("-1.0s", "Meditation", "Meditated to five chakra before the pull, so the opener can spend the Forbidden Chakra on the second global rather than the sixth. It deals nothing and costs no global cooldown a player has to pay for.") };

	public static readonly string[] OpenerSteps = new string[21]
	{
		"Dragon Kick", "Perfect Balance", "Gemdraught", "Leaping Opo", "Dragon Kick", "Brotherhood", "Riddle of Fire", "Leaping Opo", "Riddle of Wind", "Elixir Burst",
		"Dragon Kick", "The Forbidden Chakra", "Wind's Reply", "Fire's Reply", "Leaping Opo", "Perfect Balance", "Dragon Kick", "Leaping Opo", "Dragon Kick", "Elixir Burst",
		"Leaping Opo"
	};

	private static readonly string[] Opener = new string[14]
	{
		"Dragon Kick", "Leaping Opo", "Dragon Kick", "Leaping Opo", "Elixir Burst", "Dragon Kick", "Wind's Reply", "Fire's Reply", "Leaping Opo", "Dragon Kick",
		"Leaping Opo", "Dragon Kick", "Elixir Burst", "Leaping Opo"
	};

	private static readonly PlannedWeave[] OpenerWeaves = new PlannedWeave[7]
	{
		new PlannedWeave(0, "Perfect Balance"),
		new PlannedWeave(0, "Gemdraught"),
		new PlannedWeave(1, "The Forbidden Chakra"),
		new PlannedWeave(2, "Brotherhood"),
		new PlannedWeave(2, "Riddle of Fire"),
		new PlannedWeave(3, "Riddle of Wind"),
		new PlannedWeave(8, "Perfect Balance")
	};

	private bool areaChain;

	private static readonly string[] BurstOrder = new string[4] { "Perfect Balance", "Brotherhood", "Riddle of Fire", "Riddle of Wind" };

	public string Name => "7.55 Rotation";

	public void Reset(SimState state, PlayerStats stats)
	{
		openerIndex = 0;
		openerWeaveIndex = 0;
		potionIndex = 0;
		areaChain = state.UseAreaRotation;
		blitzCount = 0;
		((MonkState)state).Chakra = 5;
	}

	public ActionDef? NextAction(SimState state, IJobSim job, PlayerStats stats)
	{
		MonkState mnk = (MonkState)state;
		ActionDef ability = Weave(mnk, job, stats);
		if (ability != null)
		{
			return ability;
		}
		if (mnk.Time + 1E-09 < mnk.NextGcdAt)
		{
			return null;
		}
		if (openerIndex < Opener.Length)
		{
			ActionDef planned = MonkData.Get(Opener[openerIndex]);
			if (job.CanUse(planned, mnk))
			{
				openerIndex++;
				return planned;
			}
			openerIndex++;
			mnk.Count("opener.skipped");
		}
		return NextGcd(mnk, job);
	}

	private ActionDef? NextGcd(MonkState mnk, IJobSim job)
	{
		if (mnk.Beast.Count == 3)
		{
			ActionDef blitz = MonkData.Get(MonkSim.BlitzFor(mnk));
			if (job.CanUse(blitz, mnk))
			{
				blitzCount++;
				if (blitz.Name == "Rising Phoenix")
				{
					lunarWindowsSinceSolar = 0;
				}
				else
				{
					lunarWindowsSinceSolar++;
				}
				return blitz;
			}
		}
		ActionDef fire = MonkData.Get("Fire's Reply");
		if (job.CanUse(fire, mnk) && (mnk.StatusRemaining("Fire's Rumination") < 6.0 || (mnk.HasStatus("Raptor Form") && !WastesFormless(mnk))))
		{
			return fire;
		}
		ActionDef wind = MonkData.Get("Wind's Reply");
		if (job.CanUse(wind, mnk))
		{
			return wind;
		}
		return FormAction(mnk, job);
	}

	private static bool WastesFormless(MonkState mnk)
	{
		if (!mnk.HasStatus("Formless Fist"))
		{
			return mnk.HasStatus("Perfect Balance");
		}
		return true;
	}

	private ActionDef? FormAction(MonkState mnk, IJobSim job)
	{
		if (mnk.HasStatus("Perfect Balance"))
		{
			return MonkData.Get(PerfectBalanceChoice(mnk));
		}
		if (mnk.HasStatus("Opo-opo Form") || mnk.HasStatus("Formless Fist"))
		{
			return Choose(job, mnk, mnk.HasStatus("Opo-opo's Fury") ? "Leaping Opo" : "Dragon Kick", "Shadow of the Destroyer");
		}
		if (mnk.HasStatus("Raptor Form"))
		{
			return Choose(job, mnk, mnk.HasStatus("Raptor's Fury") ? "Rising Raptor" : "Twin Snakes", "Four-point Fury");
		}
		if (mnk.HasStatus("Coeurl Form"))
		{
			return Choose(job, mnk, mnk.HasStatus("Coeurl's Fury") ? "Pouncing Coeurl" : "Demolish", "Rockbreaker");
		}
		mnk.Count("form.missing");
		return MonkData.Get("Dragon Kick");
	}

	private ActionDef Choose(IJobSim job, MonkState mnk, string single, string area)
	{
		return MonkData.Get(areaChain ? area : single);
	}

	private string PerfectBalanceChoice(MonkState mnk)
	{
		if (!mnk.LunarNadi || mnk.SolarNadi)
		{
			if (!mnk.HasStatus("Opo-opo's Fury"))
			{
				return "Dragon Kick";
			}
			return "Leaping Opo";
		}
		if (!mnk.Beast.Contains(BeastChakra.OpoOpo))
		{
			if (!mnk.HasStatus("Opo-opo's Fury"))
			{
				return "Dragon Kick";
			}
			return "Leaping Opo";
		}
		if (!mnk.Beast.Contains(BeastChakra.Raptor))
		{
			if (!mnk.HasStatus("Raptor's Fury"))
			{
				return "Twin Snakes";
			}
			return "Rising Raptor";
		}
		if (!mnk.HasStatus("Coeurl's Fury"))
		{
			return "Demolish";
		}
		return "Pouncing Coeurl";
	}

	private ActionDef? Weave(MonkState mnk, IJobSim job, PlayerStats stats)
	{
		if (!WeaveFits(mnk, stats))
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
				if (openerIndex > planned.AfterGcd && Ready(mnk, job, planned.Action) && (planned.Action != "Gemdraught" || PotionDue(mnk)))
				{
					openerWeaveIndex++;
					if (planned.Action == "Gemdraught")
					{
						potionIndex++;
					}
					return MonkData.Get(planned.Action);
				}
				if (openerIndex <= planned.AfterGcd)
				{
					if (!(planned.Action == "The Forbidden Chakra"))
					{
						return ChakraDump(mnk, job);
					}
					return null;
				}
			}
		}
		if (PotionDue(mnk))
		{
			potionIndex++;
			return MonkData.Get("Gemdraught");
		}
		string[] burstOrder = BurstOrder;
		foreach (string name in burstOrder)
		{
			ActionDef action = MonkData.Get(name);
			if (Ready(mnk, job, name) && ShouldPress(mnk, name))
			{
				return action;
			}
		}
		return ChakraDump(mnk, job);
	}

	private static ActionDef? ChakraDump(MonkState mnk, IJobSim job)
	{
		if (mnk.Chakra < 5 || !Ready(mnk, job, "The Forbidden Chakra"))
		{
			return null;
		}
		return TargetChoice.Best(job, mnk, MonkData.Get("The Forbidden Chakra"), MonkData.Get("Enlightenment"));
	}

	private bool PotionDue(MonkState mnk)
	{
		if (potionIndex < potionTimes.Count && mnk.Time + 1E-09 >= potionTimes[potionIndex])
		{
			return mnk.Cooldown("Gemdraught").ChargesAt(mnk.Time) > 0;
		}
		return false;
	}

	private static bool Ready(MonkState mnk, IJobSim job, string name)
	{
		double earliest = Math.Max(mnk.Time, mnk.AnimationLockUntil);
		if (mnk.Cooldown(name).ChargesAt(earliest) > 0)
		{
			return job.CanUse(MonkData.Get(name), mnk);
		}
		return false;
	}

	private static bool ShouldPress(MonkState mnk, string name)
	{
		if (name != "Perfect Balance")
		{
			return true;
		}
		if (mnk.HasStatus("Perfect Balance") || mnk.Beast.Count > 0)
		{
			return false;
		}
		if (!mnk.HasStatus("Raptor Form"))
		{
			return false;
		}
		if (mnk.HasStatus("Formless Fist"))
		{
			return false;
		}
		double gcd = ((mnk.CurrentGcdLength > 0.0) ? mnk.CurrentGcdLength : 2.0);
		if (mnk.HasStatus("Riddle of Fire"))
		{
			return mnk.StatusRemaining("Riddle of Fire") >= 4.0 * gcd;
		}
		return mnk.Cooldown("Riddle of Fire").ReadyAt(mnk.Time) <= mnk.Time + 3.0 * gcd;
	}

	private static bool WeaveFits(MonkState mnk, PlayerStats stats)
	{
		return WeavePlanner.CanWeave(mnk, stats);
	}
}
