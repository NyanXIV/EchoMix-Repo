using System;
using System.Collections.Generic;
using System.Linq;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Pictomancer;

public sealed class PictomancerStandardRotation(IReadOnlyList<double>? potionTimes = null) : IRotation
{
	private readonly record struct PlannedWeave(int AfterGcd, string Action);

	private readonly List<double> potionTimes = (potionTimes ?? Array.Empty<double>()).ToList();

	private int openerIndex;

	private int openerWeaveIndex;

	private int potionIndex;

	public static readonly (string Timing, string Action, string Why)[] PrePullSteps = new(string, string, string)[4]
	{
		("-20s", "Creature Motif", "Free out of combat, and the creature canvas has to be full before the first Living Muse charge is worth anything."),
		("-16s", "Weapon Motif", "Likewise for the hammer chain."),
		("-12s", "Landscape Motif", "The two-minute window will not wait four seconds for this."),
		("-4.5s", "Rainbow Drip", "1,000 potency and a White Paint, landing as the fight starts. The only Rainbow Drip in the rotation that pays full price for its cast.")
	};

	public static readonly string[] OpenerSteps = new string[20]
	{
		"Rainbow Drip", "Gemdraught", "Living Muse", "Striking Muse", "Creature Motif", "Starry Muse", "Hammer Stamp", "Subtractive Palette", "Blizzard in Cyan", "Stone in Yellow",
		"Thunder in Magenta", "Comet in Black", "Living Muse", "Mog of the Ages", "Star Prism", "Hammer Brush", "Polishing Hammer", "Rainbow Drip", "Fire in Red", "Aero in Green"
	};

	private static readonly string[] Opener = new string[12]
	{
		"Creature Motif", "Hammer Stamp", "Blizzard in Cyan", "Stone in Yellow", "Thunder in Magenta", "Comet in Black", "Star Prism", "Hammer Brush", "Polishing Hammer", "Rainbow Drip",
		"Fire in Red", "Aero in Green"
	};

	private static readonly PlannedWeave[] OpenerWeaves = new PlannedWeave[6]
	{
		new PlannedWeave(-1, "Living Muse"),
		new PlannedWeave(-1, "Striking Muse"),
		new PlannedWeave(0, "Starry Muse"),
		new PlannedWeave(1, "Subtractive Palette"),
		new PlannedWeave(5, "Living Muse"),
		new PlannedWeave(5, "Mog of the Ages")
	};

	private const double PortraitBurstHold = 45.0;

	public string Name => "7.55 Rotation";

	public void Reset(SimState state, PlayerStats stats)
	{
		openerIndex = 0;
		openerWeaveIndex = 0;
		potionIndex = 0;
		PictomancerState obj = (PictomancerState)state;
		obj.CreatureCanvas = true;
		obj.WeaponCanvas = true;
		obj.LandscapeCanvas = true;
		obj.GainWhitePaint();
	}

	public ActionDef? NextAction(SimState state, IJobSim job, PlayerStats stats)
	{
		PictomancerState pct = (PictomancerState)state;
		ActionDef ability = Weave(pct, job, stats);
		if (ability != null)
		{
			return ability;
		}
		if (pct.Time + 1E-09 < pct.NextGcdAt)
		{
			return null;
		}
		if (openerIndex < Opener.Length)
		{
			ActionDef planned = PictomancerData.Get(Opener[openerIndex]);
			openerIndex++;
			if (job.CanUse(planned, pct))
			{
				return planned;
			}
			pct.Count("opener.skipped");
			pct.Count("opener.skipped:" + planned.Name);
		}
		return NextGcd(pct, job);
	}

	private static ActionDef NextGcd(PictomancerState pct, IJobSim job)
	{
		ActionDef prism = First(pct, job, "Star Prism");
		if (prism != null)
		{
			return prism;
		}
		ActionDef hammer = First(pct, job, "Hammer Stamp", "Hammer Brush", "Polishing Hammer");
		if (hammer != null)
		{
			return hammer;
		}
		if (pct.HasStatus("Rainbow Bright"))
		{
			ActionDef drip = First(pct, job, "Rainbow Drip");
			if (drip != null)
			{
				return drip;
			}
		}
		ActionDef comet = First(pct, job, "Comet in Black");
		if (comet != null)
		{
			return comet;
		}
		ActionDef cool = First(pct, job, "Blizzard in Cyan", "Stone in Yellow", "Thunder in Magenta");
		if (cool != null)
		{
			return cool;
		}
		ActionDef motif = NeededMotif(pct, job);
		if (motif != null)
		{
			return motif;
		}
		ActionDef warm = First(pct, job, "Fire in Red", "Aero in Green", "Water in Blue");
		if (warm != null)
		{
			return warm;
		}
		return First(pct, job, "Holy in White") ?? Paint(pct, job, PictomancerData.Get("Fire in Red"));
	}

	private static ActionDef? NeededMotif(PictomancerState pct, IJobSim job)
	{
		(bool, string, string, double)[] array = new(bool, string, string, double)[3]
		{
			(pct.LandscapeCanvas, "Starry Muse", "Landscape Motif", 15.0),
			(pct.WeaponCanvas, "Striking Muse", "Weapon Motif", 10.0),
			(pct.CreatureCanvas, "Living Muse", "Creature Motif", 10.0)
		};
		for (int i = 0; i < array.Length; i++)
		{
			var (painted, muse, motif, lead) = array[i];
			if (!painted)
			{
				CooldownState cooldown = pct.Cooldown(muse);
				if (cooldown.ChargesAt(pct.Time) > 0 || cooldown.ReadyAt(pct.Time) - pct.Time <= lead)
				{
					return PictomancerData.Get(motif);
				}
			}
		}
		return null;
	}

	private ActionDef? Weave(PictomancerState pct, IJobSim job, PlayerStats stats)
	{
		if (openerIndex == 0 && potionIndex < potionTimes.Count && pct.Time + 1E-09 >= potionTimes[potionIndex] && pct.Cooldown("Gemdraught").ChargesAt(pct.Time) > 0)
		{
			potionIndex++;
			return PictomancerData.Get("Gemdraught");
		}
		if (openerWeaveIndex < OpenerWeaves.Length)
		{
			PlannedWeave pull = OpenerWeaves[openerWeaveIndex];
			if (pull.AfterGcd < 0 && openerIndex == 0)
			{
				openerWeaveIndex++;
				if (Ready(pct, job, pull.Action))
				{
					return PictomancerData.Get(pull.Action);
				}
			}
		}
		if (!WeavePlanner.CanWeave(pct, stats))
		{
			return null;
		}
		if (potionIndex < potionTimes.Count && pct.Time + 1E-09 >= potionTimes[potionIndex] && pct.Cooldown("Gemdraught").ChargesAt(pct.Time) > 0)
		{
			potionIndex++;
			return PictomancerData.Get("Gemdraught");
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
				if (openerIndex > planned.AfterGcd && Ready(pct, job, planned.Action))
				{
					openerWeaveIndex++;
					return PictomancerData.Get(planned.Action);
				}
				if (openerIndex <= planned.AfterGcd)
				{
					return null;
				}
			}
		}
		if (Ready(pct, job, "Starry Muse"))
		{
			return PictomancerData.Get("Starry Muse");
		}
		if (!HoldPortraitForBurst(pct))
		{
			if (Ready(pct, job, "Retribution of the Madeen"))
			{
				return PictomancerData.Get("Retribution of the Madeen");
			}
			if (Ready(pct, job, "Mog of the Ages"))
			{
				return PictomancerData.Get("Mog of the Ages");
			}
		}
		if (Ready(pct, job, "Striking Muse") && !pct.HasStatus("Hammer Time"))
		{
			return PictomancerData.Get("Striking Muse");
		}
		if (Ready(pct, job, "Living Muse"))
		{
			return PictomancerData.Get("Living Muse");
		}
		if (Ready(pct, job, "Subtractive Palette"))
		{
			return PictomancerData.Get("Subtractive Palette");
		}
		return null;
	}

	private static ActionDef? First(PictomancerState pct, IJobSim job, params string[] names)
	{
		for (int i = 0; i < names.Length; i++)
		{
			ActionDef action = PictomancerData.Get(names[i]);
			if (job.CanUse(action, pct))
			{
				return Paint(pct, job, action);
			}
		}
		return null;
	}

	private static ActionDef Paint(PictomancerState pct, IJobSim job, ActionDef action)
	{
		string twin = PictomancerData.AreaTwin(action.Name);
		if (twin == null)
		{
			return action;
		}
		return TargetChoice.Best(job, pct, action, PictomancerData.Get(twin));
	}

	private static bool HoldPortraitForBurst(PictomancerState pct)
	{
		double untilStarry = pct.Cooldown("Starry Muse").ReadyAt(pct.Time) - pct.Time;
		if (untilStarry > 0.0)
		{
			return untilStarry <= 45.0;
		}
		return false;
	}

	private static bool Ready(PictomancerState pct, IJobSim job, string name)
	{
		ActionDef action = PictomancerData.Get(name);
		double at = Math.Max(pct.Time, pct.AnimationLockUntil);
		if (!pct.HasCooldown(name) || pct.Cooldown(name).ChargesAt(at) > 0)
		{
			return job.CanUse(action, pct);
		}
		return false;
	}
}
