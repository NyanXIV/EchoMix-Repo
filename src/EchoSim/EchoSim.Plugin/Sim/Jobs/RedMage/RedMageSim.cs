using System;
using System.Collections.Generic;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.RedMage;

public sealed class RedMageSim : IJobSim
{
	public string JobName => "Red Mage";

	public MainAttribute MainAttribute => MainAttribute.Intelligence;

	public CombatRole Role => CombatRole.Caster;

	public int MainStatModifier { get; init; } = 115;

	public int HastePercent => 0;

	public int AutoAttackPotency => 0;

	public double TraitMultiplier => 1.3;

	public IReadOnlyDictionary<string, ActionDef> Actions => RedMageData.Actions;

	public SimState CreateState()
	{
		RedMageState state = new RedMageState();
		foreach (var (name, action) in RedMageData.Actions)
		{
			if (action.Cooldown > 0.0)
			{
				state.RegisterCooldown(name, action.Cooldown, action.MaxCharges);
			}
		}
		return state;
	}

	public double CastTimeOf(ActionDef action, SimState state)
	{
		if (action.CastTime <= 0.0)
		{
			return 0.0;
		}
		RedMageState rdm = (RedMageState)state;
		if (!rdm.HasStatus("Dualcast") && !rdm.HasStatus("Swiftcast") && (!rdm.HasStatus("Acceleration") || !IsVerspell(action.Name)))
		{
			return action.CastTime;
		}
		return 0.0;
	}

	private static bool IsVerspell(string name)
	{
		switch (name)
		{
		case "Verthunder III":
		case "Veraero III":
		case "Impact":
			return true;
		default:
			return false;
		}
	}

	private static double ProcChanceFor(bool accelerated)
	{
		if (!accelerated)
		{
			return 0.5;
		}
		return 1.0;
	}

	public bool CanUse(ActionDef action, SimState state)
	{
		RedMageState rdm = (RedMageState)state;
		switch (action.Name)
		{
		case "Verfire":
			return rdm.HasStatus("Verfire Ready");
		case "Verstone":
			return rdm.HasStatus("Verstone Ready");
		case "Grand Impact":
			return rdm.HasStatus("Grand Impact Ready");
		case "Enchanted Moulinet":
			return rdm.HasStatus("Magicked Swordplay") || (rdm.BlackMana >= 50 && rdm.WhiteMana >= 50);
		case "Enchanted Moulinet Deux":
		case "Enchanted Moulinet Trois":
			return rdm.IsComboReady(action) && (rdm.HasStatus("Magicked Swordplay") || HasContinuationMana(rdm));
		case "Enchanted Riposte":
			return rdm.HasStatus("Magicked Swordplay") || (rdm.BlackMana >= 50 && rdm.WhiteMana >= 50);
		case "Enchanted Zwerchhau":
			return rdm.IsComboReady(action) && (rdm.HasStatus("Magicked Swordplay") || HasContinuationMana(rdm));
		case "Enchanted Redoublement":
			return rdm.IsComboReady(action) && (rdm.HasStatus("Magicked Swordplay") || HasContinuationMana(rdm));
		case "Verholy":
		case "Verflare":
			return rdm.ComboFinisherReady;
		case "Scorch":
			return rdm.ScorchReady;
		case "Resolution":
			return rdm.ResolutionReady;
		case "Vice of Thorns":
			return rdm.HasStatus("Thorned Flourish");
		case "Prefulgence":
			return rdm.HasStatus("Prefulgence Ready");
		default:
			return true;
		}
	}

	private static bool HasContinuationMana(RedMageState rdm)
	{
		if (rdm.BlackMana >= 15)
		{
			return rdm.WhiteMana >= 15;
		}
		return false;
	}

	public double EffectivePotency(ActionDef action, SimState state)
	{
		RedMageState rdm = (RedMageState)state;
		int potency = ((action.ComboFrom != null && rdm.IsComboReady(action)) ? action.ComboPotency : action.Potency);
		if (action.Name == "Impact" && rdm.HasStatus("Acceleration"))
		{
			return 260.0;
		}
		return potency;
	}

	public void OnExecuted(ActionDef action, SimState state, HitRecorder recordHit)
	{
		RedMageState rdm = (RedMageState)state;
		bool accelerated = false;
		if (action.CastTime > 0.0)
		{
			if (CastTimeOf(action, rdm) <= 0.0)
			{
				if (rdm.HasStatus("Dualcast"))
				{
					rdm.RemoveStatus("Dualcast");
				}
				else if (rdm.HasStatus("Swiftcast"))
				{
					rdm.RemoveStatus("Swiftcast");
				}
				else
				{
					accelerated = true;
					rdm.ConsumeStack("Acceleration");
				}
			}
			else
			{
				if (rdm.HasStatus("Dualcast"))
				{
					rdm.Count("dualcast.overwritten");
				}
				rdm.ApplyStatus("Dualcast", 15.0);
				if (IsVerspell(action.Name))
				{
					rdm.Count("verspell.hardcast");
				}
			}
		}
		string name = action.Name;
		if (name == null)
		{
			return;
		}
		switch (name.Length)
		{
		case 8:
			switch (name[3])
			{
			case 't':
				if (name == "Jolt III")
				{
					rdm.GainBlack(2);
					rdm.GainWhite(2);
				}
				break;
			case 's':
				if (name == "Verstone")
				{
					rdm.GainWhite(6);
					rdm.RemoveStatus("Verstone Ready");
				}
				break;
			case 'f':
				if (name == "Verflare")
				{
					rdm.GainBlack(11);
					rdm.BankProc("Verfire Ready", 0.2);
					rdm.ComboFinisherReady = false;
					rdm.ScorchReady = true;
				}
				break;
			case 'o':
				if (name == "Embolden")
				{
					rdm.ApplyStatus("Embolden", 20.0, 1, 1.05);
					rdm.ApplyStatus("Thorned Flourish", 30.0);
				}
				break;
			}
			break;
		case 14:
			switch (name[1])
			{
			case 'e':
				if (name == "Verthunder III")
				{
					rdm.GainBlack(6);
					rdm.BankProc("Verfire Ready", ProcChanceFor(accelerated));
				}
				break;
			case 'i':
				if (name == "Vice of Thorns")
				{
					rdm.RemoveStatus("Thorned Flourish");
				}
				break;
			}
			break;
		case 11:
			switch (name[0])
			{
			case 'V':
				if (name == "Veraero III")
				{
					rdm.GainWhite(6);
					rdm.BankProc("Verstone Ready", ProcChanceFor(accelerated));
				}
				break;
			case 'P':
				if (name == "Prefulgence")
				{
					rdm.RemoveStatus("Prefulgence Ready");
				}
				break;
			}
			break;
		case 10:
			switch (name[0])
			{
			case 'V':
				if (name == "Veraero II")
				{
					rdm.GainWhite(7);
				}
				break;
			case 'R':
				if (name == "Resolution")
				{
					rdm.GainBlack(4);
					rdm.GainWhite(4);
					rdm.ResolutionReady = false;
				}
				break;
			}
			break;
		case 6:
			switch (name[0])
			{
			case 'I':
				if (name == "Impact")
				{
					rdm.GainBlack(3);
					rdm.GainWhite(3);
				}
				break;
			case 'S':
				if (name == "Scorch")
				{
					rdm.GainBlack(4);
					rdm.GainWhite(4);
					rdm.ScorchReady = false;
					rdm.ResolutionReady = true;
				}
				break;
			}
			break;
		case 7:
			switch (name[3])
			{
			case 'f':
				if (name == "Verfire")
				{
					rdm.GainBlack(6);
					rdm.RemoveStatus("Verfire Ready");
				}
				break;
			case 'h':
				if (name == "Verholy")
				{
					rdm.GainWhite(11);
					rdm.BankProc("Verstone Ready", 0.2);
					rdm.ComboFinisherReady = false;
					rdm.ScorchReady = true;
				}
				break;
			}
			break;
		case 12:
			switch (name[0])
			{
			case 'G':
				if (name == "Grand Impact")
				{
					rdm.GainBlack(3);
					rdm.GainWhite(3);
					rdm.RemoveStatus("Grand Impact Ready");
				}
				break;
			case 'A':
				if (name == "Acceleration")
				{
					rdm.ApplyStatus("Acceleration", 20.0);
					rdm.ApplyStatus("Grand Impact Ready", 30.0);
				}
				break;
			case 'M':
				if (name == "Manafication")
				{
					rdm.ApplyStatus("Magicked Swordplay", 60.0, 3);
					rdm.ApplyStatus("Prefulgence Ready", 30.0);
				}
				break;
			}
			break;
		case 13:
			if (name == "Verthunder II")
			{
				rdm.GainBlack(7);
			}
			break;
		case 18:
			if (name == "Enchanted Moulinet")
			{
				SpendMelee(rdm, 20);
				rdm.AdvanceCombo(action);
			}
			break;
		case 23:
			if (name == "Enchanted Moulinet Deux")
			{
				SpendMelee(rdm, 15);
				rdm.AdvanceCombo(action);
			}
			break;
		case 24:
			if (name == "Enchanted Moulinet Trois")
			{
				SpendMelee(rdm, 15);
				rdm.BreakCombo();
				rdm.ComboFinisherReady = true;
			}
			break;
		case 17:
			if (name == "Enchanted Riposte")
			{
				SpendMelee(rdm, 20);
				rdm.AdvanceCombo(action);
			}
			break;
		case 19:
			if (name == "Enchanted Zwerchhau")
			{
				SpendMelee(rdm, 15);
				rdm.AdvanceCombo(action);
			}
			break;
		case 22:
			if (name == "Enchanted Redoublement")
			{
				SpendMelee(rdm, 15);
				rdm.BreakCombo();
				rdm.ComboFinisherReady = true;
			}
			break;
		case 9:
			if (name == "Swiftcast")
			{
				rdm.ApplyStatus("Swiftcast", 10.0);
			}
			break;
		case 15:
		case 16:
		case 20:
		case 21:
			break;
		}
	}

	private static void SpendMelee(RedMageState rdm, int cost)
	{
		if (rdm.HasStatus("Magicked Swordplay"))
		{
			rdm.ConsumeStack("Magicked Swordplay");
			return;
		}
		rdm.BlackMana = Math.Max(0, rdm.BlackMana - cost);
		rdm.WhiteMana = Math.Max(0, rdm.WhiteMana - cost);
	}
}
