using System;
using System.Collections.Generic;
using System.Linq;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.BlackMage;

public sealed class BlackMageStandardRotation(IReadOnlyList<double>? potionTimes = null) : IRotation
{
	private readonly record struct PlannedWeave(int AfterGcd, string Action);

	private readonly List<double> potionTimes = (potionTimes ?? Array.Empty<double>()).ToList();

	private int openerIndex;

	private int openerWeaveIndex;

	private int potionIndex;

	private bool areaChain;

	public static readonly (string Timing, string Action, string Why)[] PrePullSteps = new(string, string, string)[1] { ("-4.0s", "Fire III", "The only hard cast in the rotation. Puts the fight's first global cooldown in Astral Fire III with a full 10,000 MP behind it, which is six Fire IV and a Flare Star.") };

	public static readonly string[] OpenerSteps = new string[24]
	{
		"Fire III", "High Thunder", "Triplecast", "Amplifier", "Fire IV", "Gemdraught", "Ley Lines", "Fire IV", "Fire IV", "Fire IV",
		"Fire IV", "Xenoglossy", "Manafont", "Fire IV", "Flare Star", "Fire IV", "Fire IV", "Fire IV", "Fire IV", "Fire IV",
		"High Thunder", "Fire IV", "Flare Star", "Despair"
	};

	private static readonly string[] Opener = new string[18]
	{
		"High Thunder", "Fire IV", "Fire IV", "Fire IV", "Fire IV", "Fire IV", "Xenoglossy", "Fire IV", "Flare Star", "Fire IV",
		"Fire IV", "Fire IV", "Fire IV", "Fire IV", "High Thunder", "Fire IV", "Flare Star", "Despair"
	};

	private static readonly PlannedWeave[] OpenerWeaves = new PlannedWeave[5]
	{
		new PlannedWeave(0, "Triplecast"),
		new PlannedWeave(0, "Amplifier"),
		new PlannedWeave(1, "Gemdraught"),
		new PlannedWeave(1, "Ley Lines"),
		new PlannedWeave(6, "Manafont")
	};

	private const double PrePullLead = 4.0;

	private static readonly string[] AreaFillers = new string[2] { "Foul", "Paradox" };

	private static readonly string[] FirePriority = new string[4] { "Flare Star", "Paradox", "Fire IV", "Despair" };

	private static readonly string[] IceFiller = new string[2] { "Xenoglossy", "High Thunder" };

	public string Name => "7.55 Rotation";

	private bool InOpener
	{
		get
		{
			if (!areaChain)
			{
				return openerIndex < Opener.Length;
			}
			return false;
		}
	}

	public void Reset(SimState state, PlayerStats stats)
	{
		openerIndex = 0;
		openerWeaveIndex = 0;
		potionIndex = 0;
		areaChain = state.UseAreaRotation;
		BlackMageState obj = (BlackMageState)state;
		obj.EnterAstralFire(3);
		obj.Mp = 10000;
		obj.UmbralHearts = 3;
		obj.ApplyStatus("Thunderhead", 26.0);
	}

	public ActionDef? NextAction(SimState state, IJobSim job, PlayerStats stats)
	{
		BlackMageState blm = (BlackMageState)state;
		ActionDef ability = Weave(blm, job, stats);
		if (ability != null)
		{
			return ability;
		}
		if (blm.Time + 1E-09 < blm.NextGcdAt)
		{
			return null;
		}
		if (!areaChain && openerIndex < Opener.Length)
		{
			ActionDef planned = BlackMageData.Get(Opener[openerIndex]);
			openerIndex++;
			if (job.CanUse(planned, blm))
			{
				return planned;
			}
			blm.Count("opener.skipped");
			blm.Count("opener.skipped:" + planned.Name);
		}
		return NextGcd(blm, job);
	}

	private ActionDef NextGcd(BlackMageState blm, IJobSim job)
	{
		if (blm.HasStatus("Thunderhead") && blm.DotExpiresAt <= blm.Time + ((blm.CurrentGcdLength > 0.0) ? blm.CurrentGcdLength : 0.0))
		{
			return TargetChoice.Best(job, blm, BlackMageData.Get("High Thunder"), BlackMageData.Get("High Thunder II"));
		}
		if (blm.Polyglot >= 2)
		{
			return TargetChoice.Best(job, blm, BlackMageData.Get("Xenoglossy"), BlackMageData.Get("Foul"));
		}
		if (blm.InAstralFire)
		{
			if (!areaChain)
			{
				return FirePhase(blm, job);
			}
			return AreaFirePhase(blm, job);
		}
		if (blm.InUmbralIce)
		{
			if (!areaChain)
			{
				return IcePhase(blm, job);
			}
			return AreaIcePhase(blm, job);
		}
		return BlackMageData.Get("Fire III");
	}

	private static ActionDef FirePhase(BlackMageState blm, IJobSim job)
	{
		if (blm.AstralFire < 3)
		{
			ActionDef opener = BlackMageData.Get("Paradox");
			if (job.CanUse(opener, blm))
			{
				return opener;
			}
			ActionDef climb = BlackMageData.Get("Fire III");
			if (job.CanUse(climb, blm))
			{
				return climb;
			}
		}
		string[] firePriority = FirePriority;
		for (int i = 0; i < firePriority.Length; i++)
		{
			ActionDef action = BlackMageData.Get(firePriority[i]);
			if (job.CanUse(action, blm))
			{
				return action;
			}
		}
		ActionDef xeno = BlackMageData.Get("Xenoglossy");
		if (!job.CanUse(xeno, blm))
		{
			return BlackMageData.Get("Blizzard III");
		}
		return TargetChoice.Best(job, blm, xeno, BlackMageData.Get("Foul"));
	}

	private static ActionDef IcePhase(BlackMageState blm, IJobSim job)
	{
		if (blm.UmbralIce < 3)
		{
			return BlackMageData.Get("Blizzard III");
		}
		ActionDef blizzard4 = BlackMageData.Get("Blizzard IV");
		if (blm.UmbralHearts < 3 && job.CanUse(blizzard4, blm))
		{
			return blizzard4;
		}
		ActionDef paradox = BlackMageData.Get("Paradox");
		if (job.CanUse(paradox, blm))
		{
			return paradox;
		}
		if (blm.Mp >= 10000)
		{
			return BlackMageData.Get("Fire III");
		}
		string[] iceFiller = IceFiller;
		for (int i = 0; i < iceFiller.Length; i++)
		{
			ActionDef action = BlackMageData.Get(iceFiller[i]);
			if (job.CanUse(action, blm))
			{
				return action;
			}
		}
		ActionDef blizzard4Again = BlackMageData.Get("Blizzard IV");
		if (!job.CanUse(blizzard4Again, blm))
		{
			return BlackMageData.Get("Fire III");
		}
		return blizzard4Again;
	}

	private static ActionDef AreaFirePhase(BlackMageState blm, IJobSim job)
	{
		ActionDef flareStar = BlackMageData.Get("Flare Star");
		if (job.CanUse(flareStar, blm))
		{
			return flareStar;
		}
		ActionDef flare = BlackMageData.Get("Flare");
		if (job.CanUse(flare, blm))
		{
			return flare;
		}
		return AreaFiller(blm, job);
	}

	private static ActionDef AreaIcePhase(BlackMageState blm, IJobSim job)
	{
		ActionDef freeze = BlackMageData.Get("Freeze");
		if (blm.UmbralHearts < 3 && job.CanUse(freeze, blm))
		{
			return freeze;
		}
		return AreaFiller(blm, job);
	}

	private static ActionDef AreaFiller(BlackMageState blm, IJobSim job)
	{
		string[] areaFillers = AreaFillers;
		for (int i = 0; i < areaFillers.Length; i++)
		{
			ActionDef action = BlackMageData.Get(areaFillers[i]);
			if (job.CanUse(action, blm))
			{
				return action;
			}
		}
		return BlackMageData.Get(blm.InUmbralIce ? "Freeze" : "Flare");
	}

	private ActionDef? Weave(BlackMageState blm, IJobSim job, PlayerStats stats)
	{
		if (!WeavePlanner.CanWeave(blm, stats))
		{
			return null;
		}
		if (openerWeaveIndex >= OpenerWeaves.Length && PotionDue(blm))
		{
			potionIndex++;
			return BlackMageData.Get("Gemdraught");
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
				if (openerIndex > planned.AfterGcd && Ready(blm, planned.Action) && (planned.Action != "Gemdraught" || PotionDue(blm)))
				{
					openerWeaveIndex++;
					if (planned.Action == "Gemdraught")
					{
						potionIndex++;
					}
					return BlackMageData.Get(planned.Action);
				}
				if (!areaChain && openerIndex <= planned.AfterGcd)
				{
					return null;
				}
			}
		}
		if (!InOpener && blm.InAstralFire && blm.Mp < 800 && Ready(blm, "Manafont"))
		{
			return BlackMageData.Get("Manafont");
		}
		if (blm.InAstralFire && blm.Mp < 800 && blm.AstralSoul < 6 && Ready(blm, "Transpose"))
		{
			return BlackMageData.Get("Transpose");
		}
		if (areaChain)
		{
			if (blm.InUmbralIce && blm.UmbralHearts >= 3 && blm.Mp >= BlackMageData.AreaFirePhaseMp && Ready(blm, "Transpose"))
			{
				return BlackMageData.Get("Transpose");
			}
		}
		else if (blm.InUmbralIce && blm.UmbralIce >= 3 && blm.UmbralHearts >= 3 && blm.Mp >= 10000 && !blm.ParadoxReady && Ready(blm, "Transpose"))
		{
			return BlackMageData.Get("Transpose");
		}
		if (!WeavePlanner.FitsWithoutClipping(blm))
		{
			return null;
		}
		if (Ready(blm, "Ley Lines") && !blm.HasStatus("Ley Lines"))
		{
			return BlackMageData.Get("Ley Lines");
		}
		if ((blm.InAstralFire || blm.InUmbralIce) && blm.Polyglot < 3 && Ready(blm, "Amplifier"))
		{
			return BlackMageData.Get("Amplifier");
		}
		ActionDef upcoming = NextGcd(blm, job);
		if (upcoming.CastTime > 3.0 && job.CastTimeOf(upcoming, blm) > 0.0 && !blm.HasStatus("Triplecast") && !blm.HasStatus("Swiftcast"))
		{
			if (Ready(blm, "Swiftcast"))
			{
				return BlackMageData.Get("Swiftcast");
			}
			if (Ready(blm, "Triplecast"))
			{
				return BlackMageData.Get("Triplecast");
			}
		}
		if (!blm.HasStatus("Triplecast") && blm.Cooldown("Triplecast").ChargesAt(blm.Time) >= BlackMageData.Get("Triplecast").MaxCharges)
		{
			return BlackMageData.Get("Triplecast");
		}
		return null;
	}

	private bool PotionDue(BlackMageState blm)
	{
		if (potionIndex < potionTimes.Count && blm.Time + 1E-09 >= potionTimes[potionIndex])
		{
			return blm.Cooldown("Gemdraught").ChargesAt(blm.Time) > 0;
		}
		return false;
	}

	private static bool Ready(BlackMageState blm, string name)
	{
		return blm.Cooldown(name).ChargesAt(Math.Max(blm.Time, blm.AnimationLockUntil)) > 0;
	}
}
