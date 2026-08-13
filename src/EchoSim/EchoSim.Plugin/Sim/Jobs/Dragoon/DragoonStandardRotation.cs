using System;
using System.Collections.Generic;
using System.Linq;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Dragoon;

public sealed class DragoonStandardRotation(IReadOnlyList<double>? potionTimes = null) : IRotation
{
	private readonly record struct PlannedWeave(int AfterGcd, string Action);

	private readonly List<double> potionTimes = (potionTimes ?? Array.Empty<double>()).ToList();

	private int openerIndex;

	private int openerWeaveIndex;

	private int potionIndex;

	public static readonly (string Timing, string Action, string Why)[] PrePullSteps = new(string, string, string)[2]
	{
		("-15s", "Elusive Jump", "Not for the backflip. It grants Enhanced Piercing Talon for fifteen seconds, which is worth 150 potency on the pull below - so it is pressed exactly late enough to still be running when the timer hits zero."),
		("-0.85s", "Piercing Talon", "The pull, from outside melee range, which is how most fights start. It gets the global cooldown rolling before the boss is reachable and delays True Thrust just enough to line Battle Litany up better with the party's own buffs.")
	};

	public static readonly string[] OpenerSteps = new string[25]
	{
		"True Thrust", "Gemdraught", "Spiral Blow", "Lance Charge", "Battle Litany", "Chaotic Spring", "Geirskogul", "Wheeling Thrust", "High Jump", "Life Surge",
		"Drakesbane", "Dragonfire Dive", "Nastrond", "Raiden Thrust", "Stardiver", "Lance Barrage", "Starcross", "Life Surge", "Heavens' Thrust", "Rise of the Dragon",
		"Mirage Dive", "Fang and Claw", "Drakesbane", "Raiden Thrust", "Wyrmwind Thrust"
	};

	private static readonly string[] Opener = new string[11]
	{
		"True Thrust", "Spiral Blow", "Chaotic Spring", "Wheeling Thrust", "Drakesbane", "Raiden Thrust", "Lance Barrage", "Heavens' Thrust", "Fang and Claw", "Drakesbane",
		"Raiden Thrust"
	};

	private static readonly PlannedWeave[] OpenerWeaves = new PlannedWeave[13]
	{
		new PlannedWeave(1, "Lance Charge"),
		new PlannedWeave(1, "Battle Litany"),
		new PlannedWeave(2, "Geirskogul"),
		new PlannedWeave(3, "High Jump"),
		new PlannedWeave(3, "Life Surge"),
		new PlannedWeave(4, "Dragonfire Dive"),
		new PlannedWeave(4, "Nastrond"),
		new PlannedWeave(5, "Stardiver"),
		new PlannedWeave(6, "Starcross"),
		new PlannedWeave(6, "Life Surge"),
		new PlannedWeave(7, "Rise of the Dragon"),
		new PlannedWeave(7, "Mirage Dive"),
		new PlannedWeave(10, "Wyrmwind Thrust")
	};

	private bool areaChain;

	private static readonly string[] WeaveOrder = new string[11]
	{
		"Lance Charge", "Battle Litany", "Geirskogul", "Nastrond", "High Jump", "Dragonfire Dive", "Stardiver", "Starcross", "Rise of the Dragon", "Mirage Dive",
		"Wyrmwind Thrust"
	};

	public string Name => "7.55 Rotation";

	public void Reset(SimState state, PlayerStats stats)
	{
		openerIndex = 0;
		openerWeaveIndex = 0;
		potionIndex = 0;
		areaChain = state.UseAreaRotation;
	}

	public ActionDef? NextAction(SimState state, IJobSim job, PlayerStats stats)
	{
		DragoonState drg = (DragoonState)state;
		ActionDef ability = Weave(drg, job, stats);
		if (ability != null)
		{
			return ability;
		}
		if (drg.Time + 1E-09 < drg.NextGcdAt)
		{
			return null;
		}
		if (openerIndex < Opener.Length)
		{
			ActionDef planned = DragoonData.Get(Opener[openerIndex]);
			openerIndex++;
			if (job.CanUse(planned, drg))
			{
				return planned;
			}
			drg.Count("opener.skipped");
		}
		return NextGcd(drg, job);
	}

	private ActionDef NextGcd(DragoonState drg, IJobSim job)
	{
		string lastComboAction;
		if (areaChain)
		{
			if (drg.LastComboAction == "Sonic Thrust" && drg.ComboExpiresAt > drg.Time)
			{
				return DragoonData.Get("Coerthan Torment");
			}
			lastComboAction = drg.LastComboAction;
			bool flag = ((lastComboAction == "Doom Spike" || lastComboAction == "Draconian Fury") ? true : false);
			if (flag && drg.ComboExpiresAt > drg.Time)
			{
				return DragoonData.Get("Sonic Thrust");
			}
			return DragoonData.Get(drg.HasStatus("Draconian Fire") ? "Draconian Fury" : "Doom Spike");
		}
		string[] preferred = ((!drg.NextLineIsBuff) ? new string[3] { "Lance Barrage", "Heavens' Thrust", "Fang and Claw" } : new string[3] { "Spiral Blow", "Chaotic Spring", "Wheeling Thrust" });
		string[] other = ((!drg.NextLineIsBuff) ? new string[3] { "Spiral Blow", "Chaotic Spring", "Wheeling Thrust" } : new string[3] { "Lance Barrage", "Heavens' Thrust", "Fang and Claw" });
		foreach (string item in preferred.Concat(other))
		{
			ActionDef action = DragoonData.Get(item);
			if (job.CanUse(action, drg))
			{
				return action;
			}
		}
		lastComboAction = drg.LastComboAction;
		if ((lastComboAction == "Fang and Claw" || lastComboAction == "Wheeling Thrust") ? true : false)
		{
			return DragoonData.Get("Drakesbane");
		}
		return DragoonData.Get(drg.HasStatus("Draconian Fire") ? "Raiden Thrust" : "True Thrust");
	}

	private ActionDef? Weave(DragoonState drg, IJobSim job, PlayerStats stats)
	{
		if (!WeaveFits(drg, stats))
		{
			return null;
		}
		if (potionIndex < potionTimes.Count && drg.Time + 1E-09 >= potionTimes[potionIndex] && Ready(drg, job, "Gemdraught"))
		{
			potionIndex++;
			return DragoonData.Get("Gemdraught");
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
				if (openerIndex > planned.AfterGcd && Ready(drg, job, planned.Action))
				{
					openerWeaveIndex++;
					return DragoonData.Get(planned.Action);
				}
				if (openerIndex <= planned.AfterGcd)
				{
					return null;
				}
			}
		}
		if (NextIsBigWeaponskill(drg) && !drg.HasStatus("Life Surge") && Ready(drg, job, "Life Surge"))
		{
			return DragoonData.Get("Life Surge");
		}
		string[] weaveOrder = WeaveOrder;
		foreach (string name in weaveOrder)
		{
			if (Ready(drg, job, name))
			{
				bool flag = ((name == "Mirage Dive" || name == "Rise of the Dragon") ? true : false);
				if (!flag || WeavePlanner.FitsWithoutClipping(drg))
				{
					return DragoonData.Get(name);
				}
			}
		}
		return null;
	}

	private static bool NextIsBigWeaponskill(DragoonState drg)
	{
		bool flag = drg.ComboExpiresAt > drg.Time;
		if (flag)
		{
			bool flag2;
			switch (drg.LastComboAction)
			{
			case "Fang and Claw":
			case "Wheeling Thrust":
			case "Lance Barrage":
				flag2 = true;
				break;
			default:
				flag2 = false;
				break;
			}
			flag = flag2;
		}
		return flag;
	}

	private static bool Ready(DragoonState drg, IJobSim job, string name)
	{
		double earliest = Math.Max(drg.Time, drg.AnimationLockUntil);
		if (drg.Cooldown(name).ChargesAt(earliest) > 0)
		{
			return job.CanUse(DragoonData.Get(name), drg);
		}
		return false;
	}

	private static bool WeaveFits(DragoonState drg, PlayerStats stats)
	{
		return WeavePlanner.CanWeave(drg, stats);
	}
}
