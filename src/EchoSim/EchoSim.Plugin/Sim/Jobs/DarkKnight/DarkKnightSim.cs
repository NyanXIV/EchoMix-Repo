using System;
using System.Collections.Generic;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.DarkKnight;

public sealed class DarkKnightSim : IJobSim
{
	public string JobName => "Dark Knight";

	public MainAttribute MainAttribute => MainAttribute.Strength;

	public CombatRole Role => CombatRole.Tank;

	public int MainStatModifier { get; init; } = 105;

	public int HastePercent => 0;

	public int AutoAttackPotency => 90;

	public IReadOnlyDictionary<string, ActionDef> Actions => DarkKnightData.Actions;

	public SimState CreateState()
	{
		DarkKnightState state = new DarkKnightState();
		foreach (var (name, action) in DarkKnightData.Actions)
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
		DarkKnightState drk = (DarkKnightState)state;
		switch (action.Name)
		{
		case "Edge of Shadow":
			return drk.MpAt(drk.Time) >= 3000.0;
		case "Bloodspiller":
			return !drk.HasStatus("Delirium") && drk.Blood >= 50;
		case "Quietus":
			return !drk.HasStatus("Delirium") && drk.Blood >= 50;
		case "Impalement":
		case "Scarlet Delirium":
			return drk.HasStatus("Delirium");
		case "Disesteem":
			return drk.HasStatus("Scorn");
		case "Salt and Darkness":
			return drk.HasStatus("Salted Earth");
		case "Torcleaver":
		case "Comeuppance":
			return drk.IsDeliriumReady(action);
		default:
			if (action.ComboFrom != null)
			{
				return drk.IsComboReady(action);
			}
			return true;
		}
	}

	public double EffectivePotency(ActionDef action, SimState state)
	{
		DarkKnightState drk = (DarkKnightState)state;
		string name = action.Name;
		if ((name == "Comeuppance" || name == "Torcleaver") ? true : false)
		{
			return drk.IsDeliriumReady(action) ? action.ComboPotency : action.Potency;
		}
		return (action.ComboFrom != null && drk.IsComboReady(action)) ? action.ComboPotency : action.Potency;
	}

	public void OnExecuted(ActionDef action, SimState state, HitRecorder recordHit)
	{
		DarkKnightState drk = (DarkKnightState)state;
		if (action.IsGcd && drk.HasStatus("Blood Weapon"))
		{
			drk.ConsumeStack("Blood Weapon");
			drk.GainMp(600, drk.Time);
			drk.GainBlood(10);
		}
		if (action.IsGcd && drk.Time > 10.0 && !drk.HasStatus("Darkside"))
		{
			drk.Count("darkside.lapsed");
		}
		bool flag = action.IsGcd;
		if (flag)
		{
			bool flag2;
			switch (action.Name)
			{
			case "Hard Slash":
			case "Syphon Strike":
			case "Souleater":
			case "Unleash":
			case "Stalwart Soul":
				flag2 = true;
				break;
			default:
				flag2 = false;
				break;
			}
			flag = flag2;
		}
		if (flag)
		{
			if (action.IsComboStarter || (action.ComboFrom != null && drk.IsComboReady(action)))
			{
				drk.AdvanceCombo(action);
			}
			else
			{
				drk.BreakCombo();
			}
		}
		string name = action.Name;
		if (name == null)
		{
			return;
		}
		switch (name.Length)
		{
		default:
			return;
		case 13:
			switch (name[1])
			{
			default:
				return;
			case 'y':
				if (name == "Syphon Strike")
				{
					drk.GainMp(600, drk.Time);
				}
				return;
			case 't':
				if (name == "Stalwart Soul")
				{
					drk.GainBlood(20);
					drk.GainMp(600, drk.Time);
					drk.BreakCombo();
				}
				return;
			case 'b':
				break;
			case 'i':
				if (name == "Living Shadow")
				{
					drk.ApplyStatus("Scorn", 30.0);
					(string, int)[] simulacrumAttacks = DarkKnightData.SimulacrumAttacks;
					for (int i = 0; i < simulacrumAttacks.Length; i++)
					{
						var (source, potency) = simulacrumAttacks[i];
						recordHit(source, potency);
					}
				}
				return;
			}
			if (!(name == "Abyssal Drain"))
			{
				return;
			}
			break;
		case 9:
			switch (name[0])
			{
			case 'S':
				if (name == "Souleater")
				{
					drk.GainBlood(20);
					drk.BreakCombo();
				}
				break;
			case 'D':
				if (name == "Disesteem")
				{
					drk.RemoveStatus("Scorn");
				}
				break;
			}
			return;
		case 12:
			switch (name[0])
			{
			default:
				return;
			case 'B':
				break;
			case 'S':
				if (name == "Salted Earth")
				{
					drk.ApplyStatus("Salted Earth", 15.0);
					recordHit("Salted Earth (DOT)", 250.0 * action.TargetMultiplier(state.Targets));
				}
				return;
			}
			if (!(name == "Bloodspiller"))
			{
				return;
			}
			goto IL_034a;
		case 10:
			switch (name[0])
			{
			case 'I':
				if (name == "Impalement")
				{
					drk.ConsumeStack("Delirium");
				}
				break;
			case 'T':
				if (name == "Torcleaver")
				{
					drk.ConsumeStack("Delirium");
					drk.GainMp(200, drk.Time);
					drk.BreakDeliriumChain();
				}
				break;
			}
			return;
		case 14:
		{
			char c = name[0];
			if (c != 'C')
			{
				if (c != 'E' || !(name == "Edge of Shadow"))
				{
					return;
				}
				goto IL_03cc;
			}
			if (!(name == "Carve and Spit"))
			{
				return;
			}
			break;
		}
		case 7:
			if (!(name == "Quietus"))
			{
				return;
			}
			goto IL_034a;
		case 16:
			if (name == "Scarlet Delirium")
			{
				drk.ConsumeStack("Delirium");
				drk.AdvanceDeliriumChain(action);
			}
			return;
		case 11:
			if (name == "Comeuppance")
			{
				drk.ConsumeStack("Delirium");
				drk.GainMp(200, drk.Time);
				drk.AdvanceDeliriumChain(action);
			}
			return;
		case 15:
			if (!(name == "Flood of Shadow"))
			{
				return;
			}
			goto IL_03cc;
		case 8:
			{
				if (name == "Delirium")
				{
					drk.ApplyStatus("Delirium", 15.0, 3);
					drk.ApplyStatus("Blood Weapon", 15.0, 3);
				}
				return;
			}
			IL_034a:
			drk.Blood -= 50;
			return;
			IL_03cc:
			drk.SpendMp(3000.0, drk.Time);
			ExtendDarkside(drk);
			return;
		}
		drk.GainMp(600, drk.Time);
	}

	private static void ExtendDarkside(DarkKnightState drk)
	{
		double remaining = drk.StatusRemaining("Darkside");
		double total = Math.Min(remaining + 30.0, 60.0);
		if (remaining + 30.0 > 60.0)
		{
			drk.Count("darkside.overcapped", remaining + 30.0 - 60.0);
		}
		drk.ApplyStatus("Darkside", total, 1, 1.1);
	}
}
