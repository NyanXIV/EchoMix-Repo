using System;
using System.Collections.Generic;
using System.Linq;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.RedMage;

public sealed class RedMageStandardRotation(IReadOnlyList<double>? potionTimes = null) : IRotation
{
	private readonly record struct PlannedWeave(int AfterGcd, string Action);

	private readonly List<double> potionTimes = (potionTimes ?? Array.Empty<double>()).ToList();

	private int openerIndex;

	private int openerWeaveIndex;

	private int potionIndex;

	public static readonly (string Timing, string Action, string Why)[] PrePullSteps = new(string, string, string)[1] { ("-5.0s", "Veraero III", "The only hard-cast Verspell in the rotation. Lands as the fight starts and leaves Dualcast up, so the opener's first global cooldown is already free.") };

	public static readonly string[] OpenerSteps = new string[27]
	{
		"Veraero III", "Verthunder III", "Swiftcast", "Gemdraught", "Verthunder III", "Fleche", "Acceleration", "Verthunder III", "Embolden", "Manafication",
		"Enchanted Riposte", "Contre Sixte", "Enchanted Zwerchhau", "Engagement", "Enchanted Redoublement", "Corps-a-Corps", "Verholy", "Vice of Thorns", "Scorch", "Engagement",
		"Corps-a-Corps", "Resolution", "Prefulgence", "Grand Impact", "Acceleration", "Verfire", "Grand Impact"
	};

	private static readonly string[] Opener = new string[12]
	{
		"Verthunder III", "Verthunder III", "Verthunder III", "Enchanted Riposte", "Enchanted Zwerchhau", "Enchanted Redoublement", "Verholy", "Scorch", "Resolution", "Grand Impact",
		"Verfire", "Grand Impact"
	};

	private static readonly PlannedWeave[] OpenerWeaves = new PlannedWeave[13]
	{
		new PlannedWeave(0, "Swiftcast"),
		new PlannedWeave(1, "Fleche"),
		new PlannedWeave(1, "Acceleration"),
		new PlannedWeave(2, "Embolden"),
		new PlannedWeave(2, "Manafication"),
		new PlannedWeave(3, "Contre Sixte"),
		new PlannedWeave(4, "Engagement"),
		new PlannedWeave(5, "Corps-a-Corps"),
		new PlannedWeave(6, "Vice of Thorns"),
		new PlannedWeave(7, "Engagement"),
		new PlannedWeave(7, "Corps-a-Corps"),
		new PlannedWeave(8, "Prefulgence"),
		new PlannedWeave(9, "Acceleration")
	};

	private const int OpenerPotionAfterWeave = 0;

	private const double PrefulgenceHoldFloor = 6.0;

	private const double PrePullLead = 5.0;

	private bool areaChain;

	private bool areaMelee;

	public string Name => "7.55 Rotation";

	public void Reset(SimState state, PlayerStats stats)
	{
		areaChain = state.UseAreaRotation;
		areaMelee = TargetChoice.CyclePotencyPerGcd(RedMageData.Actions, state.Targets, state.PositionalsLostFrom, "Enchanted Moulinet", "Enchanted Moulinet Deux", "Enchanted Moulinet Trois") > TargetChoice.CyclePotencyPerGcd(RedMageData.Actions, state.Targets, state.PositionalsLostFrom, "Enchanted Riposte", "Enchanted Zwerchhau", "Enchanted Redoublement");
		openerIndex = 0;
		openerWeaveIndex = 0;
		potionIndex = 0;
		RedMageState obj = (RedMageState)state;
		obj.GainWhite(6);
		obj.BankProc("Verstone Ready");
		obj.ApplyStatus("Dualcast", 10.0);
	}

	public ActionDef? NextAction(SimState state, IJobSim job, PlayerStats stats)
	{
		RedMageState rdm = (RedMageState)state;
		ActionDef ability = Weave(rdm, job, stats);
		if (ability != null)
		{
			return ability;
		}
		if (rdm.Time + 1E-09 < rdm.NextGcdAt)
		{
			return null;
		}
		if (openerIndex < Opener.Length)
		{
			ActionDef planned = RedMageData.Get(Opener[openerIndex]);
			openerIndex++;
			if (job.CanUse(planned, rdm))
			{
				return planned;
			}
			rdm.Count("opener.skipped");
			rdm.Count("opener.skipped:" + planned.Name);
		}
		return NextGcd(rdm, job);
	}

	private ActionDef NextGcd(RedMageState rdm, IJobSim job)
	{
		if (rdm.ResolutionReady)
		{
			return RedMageData.Get("Resolution");
		}
		if (rdm.ScorchReady)
		{
			return RedMageData.Get("Scorch");
		}
		if (rdm.ComboFinisherReady)
		{
			return RedMageData.Get((rdm.BlackMana <= rdm.WhiteMana) ? "Verflare" : "Verholy");
		}
		string[] array = ((!areaMelee) ? new string[3] { "Enchanted Redoublement", "Enchanted Zwerchhau", "Enchanted Riposte" } : new string[3] { "Enchanted Moulinet Trois", "Enchanted Moulinet Deux", "Enchanted Moulinet" });
		for (int i = 0; i < array.Length; i++)
		{
			ActionDef action = RedMageData.Get(array[i]);
			if (job.CanUse(action, rdm))
			{
				return action;
			}
		}
		ActionDef grandImpact = RedMageData.Get("Grand Impact");
		if (job.CanUse(grandImpact, rdm))
		{
			return grandImpact;
		}
		if (rdm.HasStatus("Dualcast") || rdm.HasStatus("Acceleration") || rdm.HasStatus("Swiftcast"))
		{
			bool wantsBlack = rdm.BlackMana <= rdm.WhiteMana;
			if (Accelerating(rdm))
			{
				bool blackHeld = rdm.HasStatus("Verfire Ready");
				bool whiteHeld = rdm.HasStatus("Verstone Ready");
				if (wantsBlack && blackHeld && !whiteHeld)
				{
					wantsBlack = false;
				}
				else if (!wantsBlack && whiteHeld && !blackHeld)
				{
					wantsBlack = true;
				}
			}
			if (!areaChain)
			{
				return RedMageData.Get(wantsBlack ? "Verthunder III" : "Veraero III");
			}
			return RedMageData.Get("Impact");
		}
		bool wantBlack = rdm.BlackMana <= rdm.WhiteMana;
		array = ((!wantBlack) ? new string[2] { "Verstone", "Verfire" } : new string[2] { "Verfire", "Verstone" });
		for (int i = 0; i < array.Length; i++)
		{
			ActionDef action2 = RedMageData.Get(array[i]);
			if (job.CanUse(action2, rdm))
			{
				return action2;
			}
		}
		if (!areaChain)
		{
			return RedMageData.Get("Jolt III");
		}
		return RedMageData.Get(wantBlack ? "Verthunder II" : "Veraero II");
	}

	private ActionDef? Weave(RedMageState rdm, IJobSim job, PlayerStats stats)
	{
		if (!WeavePlanner.CanWeave(rdm, stats))
		{
			return null;
		}
		if (openerWeaveIndex > 0 && potionIndex < potionTimes.Count && rdm.Time + 1E-09 >= potionTimes[potionIndex] && rdm.Cooldown("Gemdraught").ChargesAt(rdm.Time) > 0)
		{
			potionIndex++;
			return RedMageData.Get("Gemdraught");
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
				if (openerIndex > planned.AfterGcd && Ready(rdm, planned.Action) && job.CanUse(RedMageData.Get(planned.Action), rdm))
				{
					openerWeaveIndex++;
					return RedMageData.Get(planned.Action);
				}
				if (openerIndex <= planned.AfterGcd)
				{
					return null;
				}
			}
		}
		string[] array = new string[2] { "Prefulgence", "Vice of Thorns" };
		foreach (string name in array)
		{
			ActionDef action = RedMageData.Get(name);
			if (job.CanUse(action, rdm) && !HoldForEmbolden(rdm, name))
			{
				return action;
			}
		}
		if (Ready(rdm, "Embolden"))
		{
			return RedMageData.Get("Embolden");
		}
		if (Ready(rdm, "Manafication") && !rdm.HasStatus("Magicked Swordplay") && rdm.BlackMana < 50)
		{
			return RedMageData.Get("Manafication");
		}
		array = new string[2] { "Fleche", "Contre Sixte" };
		foreach (string name2 in array)
		{
			if (Ready(rdm, name2))
			{
				return RedMageData.Get(name2);
			}
		}
		bool comboImminent = rdm.HasStatus("Magicked Swordplay") || (rdm.BlackMana >= 50 && rdm.WhiteMana >= 50);
		if (Ready(rdm, "Acceleration") && !rdm.HasStatus("Dualcast") && !rdm.HasStatus("Grand Impact Ready") && !comboImminent)
		{
			return RedMageData.Get("Acceleration");
		}
		if (!WeavePlanner.FitsWithoutClipping(rdm))
		{
			return null;
		}
		if (Ready(rdm, "Swiftcast") && !rdm.HasStatus("Dualcast") && !rdm.HasStatus("Swiftcast") && !rdm.HasStatus("Acceleration"))
		{
			return RedMageData.Get("Swiftcast");
		}
		array = new string[2] { "Corps-a-Corps", "Engagement" };
		foreach (string name3 in array)
		{
			if (Ready(rdm, name3))
			{
				return RedMageData.Get(name3);
			}
		}
		return null;
	}

	private static bool HoldForEmbolden(RedMageState rdm, string name)
	{
		if (name != "Prefulgence" || rdm.HasStatus("Embolden"))
		{
			return false;
		}
		double remaining = rdm.StatusRemaining("Prefulgence Ready");
		if (remaining <= 6.0)
		{
			return false;
		}
		return rdm.Cooldown("Embolden").ReadyAt(rdm.Time) - rdm.Time < remaining - 6.0;
	}

	private static bool Accelerating(RedMageState rdm)
	{
		if (rdm.HasStatus("Acceleration") && !rdm.HasStatus("Dualcast"))
		{
			return !rdm.HasStatus("Swiftcast");
		}
		return false;
	}

	private static bool Ready(RedMageState rdm, string name)
	{
		if (rdm.HasCooldown(name))
		{
			return rdm.Cooldown(name).ChargesAt(Math.Max(rdm.Time, rdm.AnimationLockUntil)) > 0;
		}
		return true;
	}
}
