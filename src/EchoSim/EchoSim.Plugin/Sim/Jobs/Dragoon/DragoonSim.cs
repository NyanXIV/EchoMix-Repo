using System.Collections.Generic;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Dragoon;

public sealed class DragoonSim : IJobSim
{
	public string JobName => "Dragoon";

	public MainAttribute MainAttribute => MainAttribute.Strength;

	public CombatRole Role => CombatRole.Melee;

	public int MainStatModifier { get; init; } = 115;

	public int HastePercent => 0;

	public int AutoAttackPotency => 90;

	public IReadOnlyDictionary<string, ActionDef> Actions => DragoonData.Actions;

	public SimState CreateState()
	{
		DragoonState state = new DragoonState();
		foreach (var (name, action) in DragoonData.Actions)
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
		DragoonState drg = (DragoonState)state;
		switch (action.Name)
		{
		case "Raiden Thrust":
			return drg.HasStatus("Draconian Fire");
		case "True Thrust":
			return !drg.HasStatus("Draconian Fire");
		case "Mirage Dive":
			return drg.HasStatus("Dive Ready");
		case "Nastrond":
			return drg.HasStatus("Nastrond Ready");
		case "Starcross":
			return drg.HasStatus("Starcross Ready");
		case "Rise of the Dragon":
			return drg.HasStatus("Dragon's Flight");
		case "Stardiver":
			return drg.HasStatus("Life of the Dragon");
		case "Wyrmwind Thrust":
			return drg.Focus >= 2;
		default:
			if (action.ComboFrom != null)
			{
				return drg.IsComboReady(action);
			}
			return true;
		}
	}

	public double EffectivePotency(ActionDef action, SimState state)
	{
		DragoonState drg = (DragoonState)state;
		return (action.ComboFrom != null && drg.IsComboReady(action)) ? action.ComboPotency : action.Potency;
	}

	public bool IsAutoCrit(ActionDef action, SimState state)
	{
		if (action.IsGcd)
		{
			return state.HasStatus("Life Surge");
		}
		return false;
	}

	public void OnExecuted(ActionDef action, SimState state, HitRecorder recordHit)
	{
		DragoonState drg = (DragoonState)state;
		if (action.IsGcd && drg.HasStatus("Life Surge"))
		{
			drg.RemoveStatus("Life Surge");
		}
		switch (action.Name)
		{
		case "Life Surge":
			drg.ApplyStatus("Life Surge", 5.0);
			break;
		case "Lance Charge":
			drg.ApplyStatus("Lance Charge", 20.0, 1, 1.1);
			break;
		case "Battle Litany":
			drg.ApplyStatus("Battle Litany", 20.0, 1, 1.0, 0.1);
			break;
		case "Geirskogul":
			drg.ApplyStatus("Life of the Dragon", 20.0, 1, 1.15);
			drg.ApplyStatus("Nastrond Ready", 20.0);
			break;
		case "Nastrond":
			drg.RemoveStatus("Nastrond Ready");
			break;
		case "Stardiver":
			drg.ApplyStatus("Starcross Ready", 20.0);
			break;
		case "Starcross":
			drg.RemoveStatus("Starcross Ready");
			break;
		case "High Jump":
			drg.ApplyStatus("Dive Ready", 15.0);
			break;
		case "Mirage Dive":
			drg.RemoveStatus("Dive Ready");
			break;
		case "Dragonfire Dive":
			drg.ApplyStatus("Dragon's Flight", 30.0);
			break;
		case "Rise of the Dragon":
			drg.RemoveStatus("Dragon's Flight");
			break;
		case "Wyrmwind Thrust":
			drg.Focus -= 2;
			break;
		case "Raiden Thrust":
			drg.RemoveStatus("Draconian Fire");
			drg.GainFocus();
			drg.AdvanceCombo(DragoonData.Get("Raiden Thrust"));
			break;
		case "True Thrust":
			drg.AdvanceCombo(DragoonData.Get("Raiden Thrust"));
			break;
		case "Sonic Thrust":
		case "Spiral Blow":
			drg.ApplyStatus("Power Surge", 30.0, 1, 1.1);
			drg.AdvanceCombo(action);
			break;
		case "Doom Spike":
			drg.AdvanceCombo(DragoonData.Get("Draconian Fury"));
			break;
		case "Draconian Fury":
			drg.RemoveStatus("Draconian Fire");
			drg.GainFocus();
			drg.AdvanceCombo(DragoonData.Get("Draconian Fury"));
			break;
		case "Coerthan Torment":
			drg.ApplyStatus("Draconian Fire", 30.0);
			drg.AdvanceCombo(action);
			break;
		case "Chaotic Spring":
			recordHit("Chaotic Spring (DOT)", 360.0);
			drg.AdvanceCombo(action);
			break;
		case "Drakesbane":
			drg.ApplyStatus("Draconian Fire", 30.0);
			drg.NextLineIsBuff = !drg.NextLineIsBuff;
			drg.BreakCombo();
			break;
		default:
			if (action.IsGcd && action.ComboFrom != null)
			{
				drg.AdvanceCombo(action);
			}
			break;
		}
	}
}
