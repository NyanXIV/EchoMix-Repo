using System;
using System.Collections.Generic;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Warrior;

public sealed class WarriorSim : IJobSim
{
	public string JobName => "Warrior";

	public MainAttribute MainAttribute => MainAttribute.Strength;

	public CombatRole Role => CombatRole.Tank;

	public int MainStatModifier { get; init; } = 105;

	public int HastePercent => 0;

	public int AutoAttackPotency => 90;

	public IReadOnlyDictionary<string, ActionDef> Actions => WarriorData.Actions;

	public SimState CreateState()
	{
		WarriorState state = new WarriorState();
		foreach (var (name, action) in WarriorData.Actions)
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
		WarriorState war = (WarriorState)state;
		switch (action.Name)
		{
		case "Inner Chaos":
			return war.HasStatus("Nascent Chaos") && war.Beast >= 50;
		case "Fell Cleave":
			return (!war.HasStatus("Nascent Chaos") || war.Beast < 50) && (war.HasStatus("Inner Release") || war.Beast >= 50);
		case "Primal Rend":
			return war.HasStatus("Primal Rend Ready");
		case "Primal Ruination":
			return war.HasStatus("Primal Ruination Ready");
		case "Primal Wrath":
			return war.StatusStacks("Burgeoning Fury") >= 3;
		default:
			if (action.ComboFrom != null)
			{
				return war.IsComboReady(action);
			}
			return true;
		}
	}

	public double EffectivePotency(ActionDef action, SimState state)
	{
		WarriorState war = (WarriorState)state;
		return (action.ComboFrom != null && war.IsComboReady(action)) ? action.ComboPotency : action.Potency;
	}

	public bool IsAutoCrit(ActionDef action, SimState state)
	{
		switch (action.Name)
		{
		case "Inner Chaos":
		case "Primal Rend":
		case "Primal Ruination":
			return true;
		case "Chaotic Cyclone":
			return true;
		case "Decimate":
			return state.HasStatus("Inner Release");
		case "Fell Cleave":
			return state.HasStatus("Inner Release");
		default:
			return false;
		}
	}

	public bool IsAutoDirectHit(ActionDef action, SimState state)
	{
		return IsAutoCrit(action, state);
	}

	public void OnExecuted(ActionDef action, SimState state, HitRecorder recordHit)
	{
		WarriorState war = (WarriorState)state;
		if (action.IsGcd && war.Time > 10.0 && !war.HasStatus("Surging Tempest"))
		{
			war.Count("tempest.lapsed");
		}
		bool inCombo = action.ComboFrom != null && war.IsComboReady(action);
		if (action.IsGcd)
		{
			if (action.IsComboStarter || (action.ComboFrom != null && war.IsComboReady(action)))
			{
				war.AdvanceCombo(action);
			}
			else
			{
				war.BreakCombo();
			}
		}
		string name = action.Name;
		if (name == null)
		{
			return;
		}
		switch (name.Length)
		{
		case 15:
			switch (name[0])
			{
			default:
				return;
			case 'M':
				if (name == "Mythril Tempest")
				{
					if (inCombo)
					{
						war.GainBeast(20);
						ExtendSurgingTempest(war, 30.0);
					}
					war.BreakCombo();
				}
				return;
			case 'C':
				break;
			}
			if (!(name == "Chaotic Cyclone"))
			{
				break;
			}
			goto IL_02d4;
		case 12:
			switch (name[0])
			{
			case 'S':
				if (name == "Storm's Path")
				{
					if (inCombo)
					{
						war.GainBeast(20);
					}
					war.BreakCombo();
				}
				break;
			case 'P':
				if (name == "Primal Wrath")
				{
					war.RemoveStatus("Burgeoning Fury");
				}
				break;
			}
			break;
		case 11:
		{
			char c = name[0];
			if ((uint)c <= 73u)
			{
				if (c != 'F')
				{
					if (c != 'I' || !(name == "Inner Chaos"))
					{
						break;
					}
					goto IL_02d4;
				}
				if (!(name == "Fell Cleave"))
				{
					break;
				}
				goto IL_0272;
			}
			switch (c)
			{
			case 'S':
				if (name == "Storm's Eye")
				{
					if (inCombo)
					{
						war.GainBeast(10);
						ExtendSurgingTempest(war, 30.0);
					}
					war.BreakCombo();
				}
				break;
			case 'P':
				if (name == "Primal Rend")
				{
					war.RemoveStatus("Primal Rend Ready");
					war.ApplyStatus("Primal Ruination Ready", 20.0);
				}
				break;
			}
			break;
		}
		case 4:
			if (name == "Maim" && inCombo)
			{
				war.GainBeast(10);
			}
			break;
		case 8:
			if (!(name == "Decimate"))
			{
				break;
			}
			goto IL_0272;
		case 9:
			if (name == "Infuriate")
			{
				war.GainBeast(50);
				war.ApplyStatus("Nascent Chaos", 30.0);
			}
			break;
		case 13:
			if (name == "Inner Release")
			{
				war.ApplyStatus("Inner Release", 15.0, 3);
				war.ApplyStatus("Primal Rend Ready", 30.0);
				ExtendSurgingTempest(war, 10.0, refreshOnly: true);
			}
			break;
		case 16:
			if (name == "Primal Ruination")
			{
				war.RemoveStatus("Primal Ruination Ready");
			}
			break;
		case 5:
		case 6:
		case 7:
		case 10:
		case 14:
			break;
			IL_0272:
			if (war.HasStatus("Inner Release"))
			{
				war.ConsumeStack("Inner Release");
				war.AddStack("Burgeoning Fury", 30.0, 3);
				war.Count("fellcleave.free");
			}
			else
			{
				war.Beast -= 50;
			}
			ReduceInfuriate(war);
			break;
			IL_02d4:
			war.Beast -= 50;
			war.RemoveStatus("Nascent Chaos");
			ReduceInfuriate(war);
			break;
		}
	}

	private static void ReduceInfuriate(WarriorState war)
	{
		war.Cooldown("Infuriate").Reduce(5.0, war.Time);
	}

	private static void ExtendSurgingTempest(WarriorState war, double seconds, bool refreshOnly = false)
	{
		double remaining = war.StatusRemaining("Surging Tempest");
		if (!refreshOnly || !(remaining <= 0.0))
		{
			double total = Math.Min(remaining + seconds, 60.0);
			if (remaining + seconds > 60.0)
			{
				war.Count("tempest.overcapped", remaining + seconds - 60.0);
			}
			war.ApplyStatus("Surging Tempest", total, 1, 1.1);
		}
	}
}
