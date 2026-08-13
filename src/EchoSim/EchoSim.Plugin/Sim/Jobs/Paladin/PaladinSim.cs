using System.Collections.Generic;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Paladin;

public sealed class PaladinSim : IJobSim
{
	public string JobName => "Paladin";

	public MainAttribute MainAttribute => MainAttribute.Strength;

	public CombatRole Role => CombatRole.Tank;

	public int MainStatModifier { get; init; } = 100;

	public int HastePercent => 0;

	public int AutoAttackPotency => 90;

	public double TraitMultiplier => 1.0;

	public IReadOnlyDictionary<string, ActionDef> Actions => PaladinData.Actions;

	public SimState CreateState()
	{
		PaladinState state = new PaladinState();
		foreach (var (name, action) in PaladinData.Actions)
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
		PaladinState pld = (PaladinState)state;
		switch (action.Name)
		{
		case "Atonement":
			return pld.HasStatus("Atonement Ready");
		case "Supplication":
			return pld.HasStatus("Supplication Ready");
		case "Sepulchre":
			return pld.HasStatus("Sepulchre Ready");
		case "Goring Blade":
			return pld.HasStatus("Goring Blade Ready");
		case "Blade of Honor":
			return pld.HasStatus("Blade of Honor Ready");
		case "Holy Spirit":
			return pld.HasStatus("Divine Might");
		case "Confiteor":
			return pld.HasStatus("Confiteor Ready") && pld.StatusStacks("Requiescat") > 0;
		case "Blade of Truth":
		case "Blade of Valor":
		case "Blade of Faith":
			return pld.IsBladeReady(action) && pld.StatusStacks("Requiescat") > 0;
		default:
			if (action.ComboFrom != null)
			{
				return pld.IsComboReady(action);
			}
			return true;
		}
	}

	public double EffectivePotency(ActionDef action, SimState state)
	{
		PaladinState pld = (PaladinState)state;
		if (action.Name == "Holy Spirit")
		{
			return pld.HasStatus("Divine Might") ? 500 : action.Potency;
		}
		if (action.Name == "Holy Circle")
		{
			return pld.HasStatus("Divine Might") ? 250 : action.Potency;
		}
		if (action.Name == "Confiteor")
		{
			return (pld.StatusStacks("Requiescat") > 0) ? action.ComboPotency : action.Potency;
		}
		bool flag;
		switch (action.Name)
		{
		case "Blade of Faith":
		case "Blade of Truth":
		case "Blade of Valor":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (flag)
		{
			return pld.IsBladeReady(action) ? action.ComboPotency : action.Potency;
		}
		return (action.ComboFrom != null && pld.IsComboReady(action)) ? action.ComboPotency : action.Potency;
	}

	public double CastTimeOf(ActionDef action, SimState state)
	{
		PaladinState pld = (PaladinState)state;
		if (action.Name != "Holy Spirit")
		{
			return action.CastTime;
		}
		if (!pld.HasStatus("Divine Might") && pld.StatusStacks("Requiescat") <= 0)
		{
			return action.CastTime;
		}
		return 0.0;
	}

	public void OnExecuted(ActionDef action, SimState state, HitRecorder recordHit)
	{
		PaladinState pld = (PaladinState)state;
		bool flag = action.IsGcd;
		if (flag)
		{
			bool flag2;
			switch (action.Name)
			{
			case "Fast Blade":
			case "Riot Blade":
			case "Royal Authority":
			case "Total Eclipse":
			case "Prominence":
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
			if (action.IsComboStarter || (action.ComboFrom != null && pld.IsComboReady(action)))
			{
				pld.AdvanceCombo(action);
			}
			else
			{
				pld.BreakCombo();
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
			case 'F':
				if (name == "Fight or Flight")
				{
					pld.ApplyStatus("Fight or Flight", 20.0, 1, 1.25);
					pld.ApplyStatus("Goring Blade Ready", 30.0);
				}
				break;
			case 'R':
				if (name == "Royal Authority")
				{
					pld.ApplyStatus("Divine Might", 30.0);
					pld.ApplyStatus("Atonement Ready", 30.0);
					pld.BreakCombo();
				}
				break;
			case 'C':
				if (name == "Circle of Scorn")
				{
					recordHit("Circle of Scorn (DOT)", 150.0 * action.TargetMultiplier(state.Targets));
				}
				break;
			}
			break;
		case 9:
			switch (name[0])
			{
			case 'I':
				if (name == "Imperator")
				{
					pld.ApplyStatus("Requiescat", 30.0, 4);
					pld.ApplyStatus("Confiteor Ready", 30.0);
				}
				break;
			case 'A':
				if (name == "Atonement")
				{
					pld.RemoveStatus("Atonement Ready");
					pld.ApplyStatus("Supplication Ready", 30.0);
				}
				break;
			case 'S':
				if (name == "Sepulchre")
				{
					pld.RemoveStatus("Sepulchre Ready");
				}
				break;
			case 'C':
				if (name == "Confiteor")
				{
					pld.ConsumeStack("Requiescat");
					pld.RemoveStatus("Confiteor Ready");
					pld.AdvanceBladeChain(action);
				}
				break;
			}
			break;
		case 12:
			switch (name[0])
			{
			case 'G':
				if (name == "Goring Blade")
				{
					pld.RemoveStatus("Goring Blade Ready");
				}
				break;
			case 'S':
				if (name == "Supplication")
				{
					pld.RemoveStatus("Supplication Ready");
					pld.ApplyStatus("Sepulchre Ready", 30.0);
				}
				break;
			}
			break;
		case 11:
			switch (name[5])
			{
			default:
				return;
			case 'S':
				if (!(name == "Holy Spirit"))
				{
					return;
				}
				break;
			case 'C':
				if (!(name == "Holy Circle"))
				{
					return;
				}
				break;
			}
			pld.RemoveStatus("Divine Might");
			break;
		case 14:
			switch (name[9])
			{
			case 'V':
				if (name == "Blade of Valor")
				{
					pld.ConsumeStack("Requiescat");
					pld.ApplyStatus("Blade of Honor Ready", 30.0);
					pld.BreakBladeChain();
				}
				break;
			case 'F':
				if (!(name == "Blade of Faith"))
				{
					break;
				}
				goto IL_04fc;
			case 'T':
				if (!(name == "Blade of Truth"))
				{
					break;
				}
				goto IL_04fc;
			case 'H':
				{
					if (name == "Blade of Honor")
					{
						pld.RemoveStatus("Blade of Honor Ready");
					}
					break;
				}
				IL_04fc:
				pld.ConsumeStack("Requiescat");
				pld.AdvanceBladeChain(action);
				break;
			}
			break;
		case 10:
			if (name == "Prominence")
			{
				pld.ApplyStatus("Divine Might", 30.0);
				pld.BreakCombo();
			}
			break;
		case 13:
			break;
		}
	}
}
