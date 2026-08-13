using System;
using System.Collections.Generic;
using System.Linq;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Samurai;

public sealed class SamuraiStandardRotation(IReadOnlyList<double>? potionTimes = null) : IRotation
{
	private readonly record struct PlannedWeave(int AfterGcd, string Action);

	private readonly List<double> potionTimes = (potionTimes ?? Array.Empty<double>()).ToList();

	private int openerIndex;

	private int openerWeaveIndex;

	private int potionIndex;

	private const double RefreshThreshold = 15.0;

	private const double HiganbanaRefreshWindow = 10.0;

	private const double HiganbanaBurstWindow = 20.0;

	private const double SeneiReserveWindow = 16.0;

	public static readonly (string Timing, string Action, string Why)[] PrePullSteps = new(string, string, string)[2]
	{
		("-14s", "Meikyo Shisui", "Off the global cooldown and pressed early so it is charging again by the time the opener needs the second one. Its three free weaponskills are what let Gekko and Kasha open the fight directly, putting Fugetsu and Fuka up by the second GCD instead of the fourth. Fourteen seconds is the latest it can be, not a rough figure: the window lasts twenty, the third free weaponskill is the fifth-second Yukikaze, and the reference parse lands that Yukikaze at 5.66s with 0.34s to spare."),
		("-5s", "True North", "Gekko wants the rear and Kasha the flank, and the opener presses both before there is any time to move. Every potency figure this simulation uses for them assumes the positional lands.")
	};

	public static readonly string[] OpenerSteps = new string[24]
	{
		"Gekko", "Gemdraught", "Kasha", "Ikishoten", "Yukikaze", "Tendo Setsugekka", "Hissatsu: Senei", "Tendo Kaeshi Setsugekka", "Meikyo Shisui", "Gekko",
		"Zanshin", "Higanbana", "Ogi Namikiri", "Shoha", "Kaeshi: Namikiri", "Kasha", "Hissatsu: Shinten", "Gekko", "Hissatsu: Gyoten", "Gyofu",
		"Yukikaze", "Hissatsu: Shinten", "Tendo Setsugekka", "Tendo Kaeshi Setsugekka"
	};

	private static readonly PlannedWeave[] OpenerWeaves = new PlannedWeave[8]
	{
		new PlannedWeave(1, "Ikishoten"),
		new PlannedWeave(3, "Hissatsu: Senei"),
		new PlannedWeave(4, "Meikyo Shisui"),
		new PlannedWeave(5, "Zanshin"),
		new PlannedWeave(7, "Shoha"),
		new PlannedWeave(9, "Hissatsu: Shinten"),
		new PlannedWeave(10, "Hissatsu: Gyoten"),
		new PlannedWeave(12, "Hissatsu: Shinten")
	};

	private static readonly string[] Opener = new string[15]
	{
		"Gekko", "Kasha", "Yukikaze", "Tendo Setsugekka", "Tendo Kaeshi Setsugekka", "Gekko", "Higanbana", "Ogi Namikiri", "Kaeshi: Namikiri", "Kasha",
		"Gekko", "Gyofu", "Yukikaze", "Tendo Setsugekka", "Tendo Kaeshi Setsugekka"
	};

	private bool areaChain;

	private static readonly string[] WeaveOrder = new string[6] { "Ikishoten", "Zanshin", "Hissatsu: Senei", "Shoha", "Meikyo Shisui", "Hissatsu: Shinten" };

	public string Name => "7.55 Rotation";

	public void Reset(SimState state, PlayerStats stats)
	{
		openerIndex = 0;
		openerWeaveIndex = 0;
		potionIndex = 0;
		areaChain = state.UseAreaRotation;
		SamuraiState obj = (SamuraiState)state;
		obj.ApplyStatus("Meikyo Shisui", 6.0, 3);
		obj.ApplyStatus("Tendo", 16.0);
		obj.Cooldown("Meikyo Shisui").Use(-14.0);
	}

	public ActionDef? NextAction(SimState state, IJobSim job, PlayerStats stats)
	{
		SamuraiState sam = (SamuraiState)state;
		ActionDef ability = Weave(sam, job, stats);
		if (ability != null)
		{
			return ability;
		}
		if (sam.Time + 1E-09 < sam.NextGcdAt)
		{
			return null;
		}
		if (openerIndex < Opener.Length)
		{
			ActionDef planned = SamuraiData.Get(Opener[openerIndex]);
			openerIndex++;
			if (job.CanUse(planned, sam))
			{
				return planned;
			}
			sam.Count("opener.skipped");
			sam.Count($"opener.skipped:{planned.Name}@{openerIndex}");
		}
		return NextGcd(sam, job);
	}

	private ActionDef NextGcd(SamuraiState sam, IJobSim job)
	{
		string[] array = ((!areaChain) ? new string[4] { "Tendo Kaeshi Setsugekka", "Kaeshi: Setsugekka", "Kaeshi: Namikiri", "Ogi Namikiri" } : new string[4] { "Tendo Kaeshi Goken", "Kaeshi: Goken", "Kaeshi: Namikiri", "Ogi Namikiri" });
		for (int i = 0; i < array.Length; i++)
		{
			ActionDef repeat = SamuraiData.Get(array[i]);
			if (job.CanUse(repeat, sam))
			{
				return repeat;
			}
		}
		if (areaChain)
		{
			if (sam.SenCount == 2)
			{
				ActionDef goken = SamuraiData.Get(sam.HasStatus("Tendo") ? "Tendo Goken" : "Tenka Goken");
				if (job.CanUse(goken, sam))
				{
					return goken;
				}
			}
			if (sam.HasStatus("Meikyo Shisui") || sam.LastComboAction == "Fuko")
			{
				return SamuraiData.Get((!sam.Getsu) ? "Mangetsu" : "Oka");
			}
			return SamuraiData.Get("Fuko");
		}
		double higanbanaLeft = sam.HiganbanaExpiresAt - sam.Time;
		double refreshWindow = (sam.HasStatus("Meikyo Shisui") ? 20.0 : 10.0);
		if (sam.SenCount == 1 && higanbanaLeft < refreshWindow)
		{
			return SamuraiData.Get("Higanbana");
		}
		if (sam.SenCount == 3)
		{
			ActionDef iaijutsu = SamuraiData.Get(sam.HasStatus("Tendo") ? "Tendo Setsugekka" : "Midare Setsugekka");
			if (job.CanUse(iaijutsu, sam))
			{
				return iaijutsu;
			}
		}
		if (sam.HasStatus("Meikyo Shisui"))
		{
			if (!sam.Getsu)
			{
				return SamuraiData.Get("Gekko");
			}
			if (!sam.Ka)
			{
				return SamuraiData.Get("Kasha");
			}
			if (!sam.Setsu)
			{
				return SamuraiData.Get("Yukikaze");
			}
			return SamuraiData.Get("Gekko");
		}
		if (sam.LastComboAction == "Jinpu")
		{
			return SamuraiData.Get("Gekko");
		}
		if (sam.LastComboAction == "Shifu")
		{
			return SamuraiData.Get("Kasha");
		}
		if (sam.LastComboAction == "Gyofu")
		{
			return SamuraiData.Get(ChooseLine(sam));
		}
		return SamuraiData.Get("Gyofu");
	}

	private static string ChooseLine(SamuraiState sam)
	{
		if (sam.StatusRemaining("Fugetsu") < 15.0)
		{
			return "Jinpu";
		}
		if (sam.StatusRemaining("Fuka") < 15.0)
		{
			return "Shifu";
		}
		if (!sam.Setsu)
		{
			return "Yukikaze";
		}
		if (!sam.Getsu)
		{
			return "Jinpu";
		}
		if (!sam.Ka)
		{
			return "Shifu";
		}
		return "Yukikaze";
	}

	private ActionDef? Weave(SamuraiState sam, IJobSim job, PlayerStats stats)
	{
		if (!WeaveFits(sam, stats))
		{
			return null;
		}
		if (potionIndex < potionTimes.Count && sam.Time + 1E-09 >= potionTimes[potionIndex] && Ready(sam, job, "Gemdraught"))
		{
			potionIndex++;
			return SamuraiData.Get("Gemdraught");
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
				if (openerIndex > planned.AfterGcd && Ready(sam, job, planned.Action))
				{
					openerWeaveIndex++;
					return SamuraiData.Get(planned.Action);
				}
				if (openerIndex <= planned.AfterGcd)
				{
					return null;
				}
			}
		}
		string[] weaveOrder = WeaveOrder;
		foreach (string name in weaveOrder)
		{
			if (name == "Meikyo Shisui" && (sam.HasStatus("Meikyo Shisui") || sam.HasStatus("Tendo")))
			{
				continue;
			}
			bool flag = ((name == "Hissatsu: Shinten" || name == "Hissatsu: Gyoten") ? true : false);
			if (flag && sam.HasStatus("Zanshin Ready") && sam.Kenki < 50)
			{
				continue;
			}
			if (name == "Hissatsu: Shinten" && sam.Kenki < 50)
			{
				double earliest = Math.Max(sam.Time, sam.AnimationLockUntil);
				if (sam.Cooldown("Hissatsu: Senei").ReadyAt(earliest) - earliest <= 16.0)
				{
					continue;
				}
			}
			ActionDef actionDef = ((name == "Hissatsu: Shinten") ? TargetChoice.Best(job, sam, SamuraiData.Get("Hissatsu: Shinten"), SamuraiData.Get("Hissatsu: Kyuten")) : ((!(name == "Hissatsu: Senei")) ? SamuraiData.Get(name) : TargetChoice.Best(job, sam, SamuraiData.Get("Hissatsu: Senei"), SamuraiData.Get("Hissatsu: Guren"))));
			ActionDef action = actionDef;
			if (Ready(sam, job, name) && job.CanUse(action, sam))
			{
				return action;
			}
		}
		return null;
	}

	private static bool Ready(SamuraiState sam, IJobSim job, string name)
	{
		double earliest = Math.Max(sam.Time, sam.AnimationLockUntil);
		if (sam.Cooldown(name).ChargesAt(earliest) > 0)
		{
			return job.CanUse(SamuraiData.Get(name), sam);
		}
		return false;
	}

	private static bool WeaveFits(SamuraiState sam, PlayerStats stats)
	{
		return WeavePlanner.CanWeave(sam, stats);
	}
}
