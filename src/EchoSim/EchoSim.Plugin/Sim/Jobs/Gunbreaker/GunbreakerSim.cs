using System.Collections.Generic;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Gunbreaker;

public sealed class GunbreakerSim : IJobSim
{
	public string JobName => "Gunbreaker";

	public MainAttribute MainAttribute => MainAttribute.Strength;

	public CombatRole Role => CombatRole.Tank;

	public int MainStatModifier { get; init; } = 100;

	public int HastePercent => 0;

	public int AutoAttackPotency => 90;

	public IReadOnlyDictionary<string, ActionDef> Actions => GunbreakerData.Actions;

	public SimState CreateState()
	{
		GunbreakerState state = new GunbreakerState();
		foreach (var (name, action) in GunbreakerData.Actions)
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
		GunbreakerState gnb = (GunbreakerState)state;
		switch (action.Name)
		{
		case "Burst Strike":
			return gnb.Cartridges >= 1;
		case "Gnashing Fang":
			return gnb.Cartridges >= 1;
		case "Double Down":
			return gnb.Cartridges >= 2;
		case "Jugular Rip":
			return gnb.HasStatus("Ready to Rip");
		case "Abdomen Tear":
			return gnb.HasStatus("Ready to Tear");
		case "Eye Gouge":
			return gnb.HasStatus("Ready to Gouge");
		case "Hypervelocity":
			return gnb.HasStatus("Ready to Blast");
		case "Fated Brand":
			return gnb.HasStatus("Ready to Raze");
		case "Sonic Break":
			return gnb.HasStatus("Ready to Break");
		case "Reign of Beasts":
			return gnb.HasStatus("Ready to Reign");
		case "Wicked Talon":
		case "Savage Claw":
			return gnb.IsFangReady(action);
		case "Noble Blood":
		case "Lion Heart":
			return gnb.IsReignReady(action);
		default:
			if (action.ComboFrom != null)
			{
				return gnb.IsComboReady(action);
			}
			return true;
		}
	}

	public double EffectivePotency(ActionDef action, SimState state)
	{
		GunbreakerState gnb = (GunbreakerState)state;
		string name = action.Name;
		if ((name == "Savage Claw" || name == "Wicked Talon") ? true : false)
		{
			return gnb.IsFangReady(action) ? action.ComboPotency : action.Potency;
		}
		name = action.Name;
		if ((name == "Noble Blood" || name == "Lion Heart") ? true : false)
		{
			return gnb.IsReignReady(action) ? action.ComboPotency : action.Potency;
		}
		return (action.ComboFrom != null && gnb.IsComboReady(action)) ? action.ComboPotency : action.Potency;
	}

	public void OnExecuted(ActionDef action, SimState state, HitRecorder recordHit)
	{
		GunbreakerState gnb = (GunbreakerState)state;
		bool flag = action.IsGcd;
		if (flag)
		{
			bool flag2;
			switch (action.Name)
			{
			case "Keen Edge":
			case "Brutal Shell":
			case "Solid Barrel":
			case "Demon Slice":
			case "Demon Slaughter":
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
			if (action.IsComboStarter || (action.ComboFrom != null && gnb.IsComboReady(action)))
			{
				gnb.AdvanceCombo(action);
			}
			else
			{
				gnb.BreakCombo();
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
			case 'D':
				break;
			case 'R':
				if (name == "Reign of Beasts")
				{
					gnb.RemoveStatus("Ready to Reign");
					gnb.AdvanceReignChain(action);
				}
				return;
			}
			if (!(name == "Demon Slaughter"))
			{
				break;
			}
			goto IL_02fc;
		case 12:
			switch (name[0])
			{
			default:
				return;
			case 'S':
				break;
			case 'B':
				if (name == "Burst Strike")
				{
					gnb.Cartridges--;
					gnb.ApplyStatus("Ready to Blast", 10.0);
				}
				return;
			case 'F':
				if (name == "Fated Circle")
				{
					gnb.Cartridges--;
					gnb.ApplyStatus("Ready to Raze", 10.0);
				}
				return;
			case 'W':
				if (name == "Wicked Talon")
				{
					gnb.ApplyStatus("Ready to Gouge", 10.0);
					gnb.BreakFangChain();
				}
				return;
			case 'A':
				if (name == "Abdomen Tear")
				{
					gnb.RemoveStatus("Ready to Tear");
				}
				return;
			}
			if (!(name == "Solid Barrel"))
			{
				break;
			}
			goto IL_02fc;
		case 13:
			switch (name[0])
			{
			case 'G':
				if (name == "Gnashing Fang")
				{
					gnb.Cartridges--;
					gnb.ApplyStatus("Ready to Rip", 10.0);
					gnb.AdvanceFangChain(action);
				}
				break;
			case 'H':
				if (name == "Hypervelocity")
				{
					gnb.RemoveStatus("Ready to Blast");
				}
				break;
			}
			break;
		case 11:
			switch (name[2])
			{
			case 'v':
				if (name == "Savage Claw")
				{
					gnb.ApplyStatus("Ready to Tear", 10.0);
					gnb.AdvanceFangChain(action);
				}
				break;
			case 'u':
				if (name == "Double Down")
				{
					gnb.Cartridges -= 2;
				}
				break;
			case 'g':
				if (name == "Jugular Rip")
				{
					gnb.RemoveStatus("Ready to Rip");
				}
				break;
			case 't':
				if (name == "Fated Brand")
				{
					gnb.RemoveStatus("Ready to Raze");
				}
				break;
			case 'n':
				if (name == "Sonic Break")
				{
					gnb.RemoveStatus("Ready to Break");
					recordHit("Sonic Break (DOT)", 600.0);
				}
				break;
			case 'b':
				if (name == "Noble Blood")
				{
					gnb.AdvanceReignChain(action);
				}
				break;
			}
			break;
		case 9:
			switch (name[1])
			{
			case 'y':
				if (name == "Eye Gouge")
				{
					gnb.RemoveStatus("Ready to Gouge");
				}
				break;
			case 'o':
				if (name == "Bow Shock")
				{
					recordHit("Bow Shock (DOT)", 300.0 * action.TargetMultiplier(state.Targets));
				}
				break;
			case 'l':
				if (name == "Bloodfest")
				{
					gnb.ApplyStatus("Bloodfest", 30.0);
					gnb.GainCartridges(3);
					gnb.ApplyStatus("Ready to Reign", 30.0);
				}
				break;
			}
			break;
		case 8:
			if (name == "No Mercy")
			{
				gnb.ApplyStatus("No Mercy", 20.0, 1, 1.2);
				gnb.ApplyStatus("Ready to Break", 30.0);
			}
			break;
		case 10:
			if (name == "Lion Heart")
			{
				gnb.BreakReignChain();
			}
			break;
		case 14:
			break;
			IL_02fc:
			gnb.GainCartridges(1);
			gnb.BreakCombo();
			break;
		}
	}
}
