using System.Collections.Generic;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Machinist;

public sealed class MachinistSim : IJobSim
{
	public string JobName => "Machinist";

	public MainAttribute MainAttribute => MainAttribute.Dexterity;

	public CombatRole Role => CombatRole.PhysicalRanged;

	public int MainStatModifier { get; init; } = 115;

	public int HastePercent => 0;

	public int AutoAttackPotency => 80;

	public double TraitMultiplier => 1.2;

	public IReadOnlyDictionary<string, ActionDef> Actions => MachinistData.Actions;

	public SimState CreateState()
	{
		MachinistState state = new MachinistState();
		foreach (var (name, action) in MachinistData.Actions)
		{
			if (action.Cooldown > 0.0)
			{
				state.RegisterCooldown(name, action.Cooldown, action.MaxCharges);
			}
		}
		return state;
	}

	public bool CanUse(ActionDef action, SimState state)
	{
		MachinistState mch = (MachinistState)state;
		switch (action.Name)
		{
		case "Blazing Shot":
			return mch.HasStatus("Overheated");
		case "Excavator":
			return mch.HasStatus("Excavator Ready");
		case "Full Metal Field":
			return mch.HasStatus("Full Metal Machinist");
		case "Hypercharge":
			return mch.Heat >= 50 || mch.HasStatus("Hypercharged");
		case "Automaton Queen":
			return mch.Battery >= 50;
		default:
			if (action.ComboFrom != null)
			{
				return mch.IsComboReady(action);
			}
			return true;
		}
	}

	public double EffectivePotency(ActionDef action, SimState state)
	{
		MachinistState mch = (MachinistState)state;
		int potency = ((action.ComboFrom != null && mch.IsComboReady(action)) ? action.ComboPotency : action.Potency);
		if (mch.HasStatus("Overheated") && MachinistData.SingleTargetWeaponskills.Contains(action.Name))
		{
			potency += 20;
		}
		return potency;
	}

	public bool IsAutoCrit(ActionDef action, SimState state)
	{
		if (!(action.Name == "Full Metal Field"))
		{
			if (action.IsGcd)
			{
				return state.HasStatus("Reassembled");
			}
			return false;
		}
		return true;
	}

	public bool IsAutoDirectHit(ActionDef action, SimState state)
	{
		return IsAutoCrit(action, state);
	}

	public void OnExecuted(ActionDef action, SimState state, HitRecorder recordHit)
	{
		MachinistState mch = (MachinistState)state;
		FlushWildfire(mch, recordHit);
		if (action.IsGcd && action.Name != "Full Metal Field" && mch.HasStatus("Reassembled"))
		{
			mch.RemoveStatus("Reassembled");
		}
		if (action.IsGcd && mch.HasStatus("Wildfire"))
		{
			if (mch.WildfireStacks < 6)
			{
				mch.WildfireStacks++;
			}
			else
			{
				mch.Count("wildfire.wasted");
			}
		}
		string name = action.Name;
		if (name == null)
		{
			return;
		}
		switch (name.Length)
		{
		case 10:
			switch (name[0])
			{
			default:
				return;
			case 'S':
				break;
			case 'A':
				if (name == "Air Anchor")
				{
					mch.GainBattery(20);
				}
				return;
			case 'B':
				if (name == "Bioblaster")
				{
					recordHit("Bioblaster (DOT)", 250.0 * action.TargetMultiplier(state.Targets));
				}
				return;
			case 'R':
				if (name == "Reassemble")
				{
					mch.ApplyStatus("Reassembled", 5.0);
				}
				return;
			}
			if (!(name == "Scattergun"))
			{
				break;
			}
			goto IL_0252;
		case 17:
			switch (name[8])
			{
			default:
				return;
			case 'p':
				break;
			case 'l':
				if (name == "Heated Clean Shot")
				{
					if (mch.LastComboAction == "Heated Slug Shot")
					{
						mch.GainHeat(5);
						mch.GainBattery(10);
					}
					mch.BreakCombo();
				}
				return;
			case 't':
				if (name == "Barrel Stabilizer")
				{
					mch.ApplyStatus("Hypercharged", 30.0);
					mch.ApplyStatus("Full Metal Machinist", 30.0);
				}
				return;
			}
			if (!(name == "Heated Split Shot"))
			{
				break;
			}
			goto IL_0252;
		case 16:
			switch (name[0])
			{
			case 'H':
				if (name == "Heated Slug Shot")
				{
					if (mch.LastComboAction == "Heated Split Shot")
					{
						mch.GainHeat(5);
					}
					mch.AdvanceCombo(action);
				}
				break;
			case 'F':
				if (name == "Full Metal Field")
				{
					mch.RemoveStatus("Full Metal Machinist");
				}
				break;
			}
			break;
		case 9:
			switch (name[0])
			{
			case 'C':
				if (name == "Chain Saw")
				{
					mch.GainBattery(20);
					mch.ApplyStatus("Excavator Ready", 30.0);
				}
				break;
			case 'E':
				if (name == "Excavator")
				{
					mch.GainBattery(20);
					mch.RemoveStatus("Excavator Ready");
				}
				break;
			}
			break;
		case 12:
			if (!(name == "Blazing Shot"))
			{
				break;
			}
			goto IL_030c;
		case 13:
			if (!(name == "Auto Crossbow"))
			{
				break;
			}
			goto IL_030c;
		case 11:
			if (name == "Hypercharge")
			{
				if (mch.HasStatus("Hypercharged"))
				{
					mch.RemoveStatus("Hypercharged");
				}
				else
				{
					mch.Heat -= 50;
				}
				mch.ApplyStatus("Overheated", 10.0, 5);
			}
			break;
		case 8:
			if (name == "Wildfire")
			{
				mch.ApplyStatus("Wildfire", 10.0);
				mch.WildfireStacks = 0;
				mch.WildfireEndsAt = mch.Time + 10.0;
			}
			break;
		case 15:
			if (name == "Automaton Queen")
			{
				int spent = mch.Battery;
				mch.Battery = 0;
				mch.Count("queen.battery", spent);
				double listed = (double)spent * 26.6;
				recordHit("Automaton Queen (pet)", listed * 0.92);
			}
			break;
		case 14:
			break;
			IL_030c:
			mch.ConsumeStack("Overheated");
			mch.Cooldown("Double Check").Reduce(15.0, mch.Time);
			mch.Cooldown("Checkmate").Reduce(15.0, mch.Time);
			break;
			IL_0252:
			mch.GainHeat(5);
			mch.AdvanceCombo(action);
			break;
		}
	}

	private static void FlushWildfire(MachinistState mch, HitRecorder recordHit)
	{
		if (!(mch.WildfireEndsAt <= 0.0) && !(mch.Time + 1E-09 < mch.WildfireEndsAt))
		{
			int stacks = mch.WildfireStacks;
			mch.WildfireEndsAt = 0.0;
			mch.WildfireStacks = 0;
			if (stacks > 0)
			{
				recordHit("Wildfire (detonation)", stacks * 240);
				mch.Count("wildfire.detonated");
				mch.Count("wildfire.stacks", stacks);
			}
		}
	}
}
