using System.Collections.Generic;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Ninja;

public sealed class NinjaSim : IJobSim
{
	private static readonly Dictionary<string, int> NinkiGain = new Dictionary<string, int>
	{
		["Spinning Edge"] = 5,
		["Gust Slash"] = 5,
		["Aeolian Edge"] = 15,
		["Armor Crush"] = 15,
		["Phantom Kamaitachi"] = 10,
		["Fleeting Raiju"] = 5,
		["Death Blossom"] = 5,
		["Hakke Mujinsatsu"] = 5
	};

	public string JobName => "Ninja";

	public MainAttribute MainAttribute => MainAttribute.Dexterity;

	public CombatRole Role => CombatRole.Melee;

	public int MainStatModifier { get; init; } = 110;

	public int HastePercent => 15;

	public int AutoAttackPotency => 90;

	public IReadOnlyDictionary<string, ActionDef> Actions => NinjaData.Actions;

	public SimState CreateState()
	{
		NinjaState state = new NinjaState();
		state.RegisterCooldown("Mudra", 20.0, 2);
		foreach (var (name, action) in NinjaData.Actions)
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
		NinjaState nin = (NinjaState)state;
		bool inTcj = nin.HasStatus("Ten Chi Jin");
		bool flag;
		switch (action.Name)
		{
		case "Fuma Shuriken (TCJ)":
		case "Raiton (TCJ)":
		case "Suiton (TCJ)":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		bool isTcjAction = flag;
		if (inTcj != isTcjAction)
		{
			return false;
		}
		switch (action.Name)
		{
		case "Phantom Kamaitachi":
			return nin.HasStatus("Phantom Kamaitachi Ready");
		case "Fleeting Raiju":
			return nin.HasStatus("Raiju Ready");
		case "Hyosho Ranryu":
			return nin.HasStatus("Kassatsu");
		case "Fuma Shuriken (TCJ)":
			return nin.TcjStep == 0;
		case "Raiton (TCJ)":
			return nin.TcjStep == 1;
		case "Suiton (TCJ)":
			return nin.TcjStep == 2;
		case "Bhavacakra":
			return nin.Ninki >= 50;
		case "Zesho Meppo":
			return nin.Ninki >= 50 && nin.HasStatus("Higi");
		case "Bunshin":
			return nin.Ninki >= 50;
		case "Hellfrog Medium":
			return nin.Ninki >= 50;
		case "Deathfrog Medium":
			return nin.Ninki >= 50 && nin.HasStatus("Higi");
		case "Goka Mekkyaku":
			return nin.HasStatus("Kassatsu");
		case "Kunai's Bane":
		case "Meisui":
			return nin.HasStatus("Shadow Walker");
		case "Tenri Jindo":
			return nin.HasStatus("Tenri Jindo Ready");
		case "Ten Chi Jin":
			return !nin.HasStatus("Kassatsu");
		default:
			return true;
		}
	}

	public double EffectivePotency(ActionDef action, SimState state)
	{
		NinjaState nin = (NinjaState)state;
		double potency = (nin.IsComboReady(action) ? action.ComboPotency : action.Potency);
		switch (action.Name)
		{
		case "Aeolian Edge":
			if (nin.Kazematoi > 0)
			{
				potency += 100.0;
			}
			break;
		case "Bhavacakra":
			if (nin.HasStatus("Meisui"))
			{
				potency = 550.0;
			}
			break;
		case "Zesho Meppo":
			if (nin.HasStatus("Meisui"))
			{
				potency = 850.0;
			}
			break;
		case "Phantom Kamaitachi":
			return PetPotency(potency, nin);
		}
		if (action.Kind == ActionKind.Ninjutsu && nin.HasStatus("Kassatsu"))
		{
			potency *= 1.3;
		}
		return potency;
	}

	private static double PetPotency(double listed, NinjaState nin)
	{
		double potency = listed * 0.92;
		if (nin.HasStatus("Kunai's Bane"))
		{
			potency /= 1.1;
		}
		return potency;
	}

	public void OnExecuted(ActionDef action, SimState state, HitRecorder recordHit)
	{
		NinjaState nin = (NinjaState)state;
		if (action.Kind == ActionKind.Gcd && action.Name != "Phantom Kamaitachi" && nin.HasStatus("Bunshin"))
		{
			nin.ConsumeStack("Bunshin");
			double shadow = ((action.MaxTargets == 8) ? (80.0 * action.TargetMultiplier(nin.Targets)) : 160.0);
			recordHit("Bunshin", PetPotency(shadow, nin));
			nin.GainNinki(5);
		}
		if (NinkiGain.TryGetValue(action.Name, out var ninki))
		{
			nin.GainNinki(ninki);
		}
		if (action.Kind == ActionKind.Gcd && !action.PreservesCombo)
		{
			if (action.IsComboStarter || nin.IsComboReady(action))
			{
				nin.AdvanceCombo(action);
			}
			else
			{
				nin.BreakCombo();
			}
		}
		bool flag;
		switch (action.Name)
		{
		case "Fuma Shuriken (TCJ)":
		case "Raiton (TCJ)":
		case "Suiton (TCJ)":
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (flag)
		{
			nin.TcjStep++;
			if (nin.TcjStep >= 3)
			{
				nin.RemoveStatus("Ten Chi Jin");
				nin.TcjStep = 0;
			}
		}
		string name = action.Name;
		if (name == null)
		{
			return;
		}
		switch (name.Length)
		{
		case 11:
			switch (name[3])
			{
			default:
				return;
			case 'o':
				if (name == "Armor Crush")
				{
					nin.GainKazematoi(2);
				}
				return;
			case 'h':
				break;
			case ' ':
				if (name == "Ten Chi Jin")
				{
					nin.ApplyStatus("Ten Chi Jin", 6.0);
					nin.ApplyStatus("Tenri Jindo Ready", 30.0);
					nin.TcjStep = 0;
				}
				return;
			case 'r':
				if (name == "Tenri Jindo")
				{
					nin.RemoveStatus("Tenri Jindo Ready");
				}
				return;
			}
			if (!(name == "Zesho Meppo"))
			{
				break;
			}
			goto IL_05f0;
		case 12:
		{
			char c = name[0];
			if ((uint)c <= 75u)
			{
				switch (c)
				{
				case 'A':
					if (name == "Aeolian Edge" && nin.Kazematoi > 0)
					{
						nin.Kazematoi--;
					}
					break;
				case 'K':
					if (name == "Kunai's Bane")
					{
						nin.ApplyStatus("Kunai's Bane", 15.0, 1, 1.1);
						nin.RemoveStatus("Shadow Walker");
					}
					break;
				}
				break;
			}
			if (c != 'R')
			{
				if (c != 'S' || !(name == "Suiton (TCJ)"))
				{
					break;
				}
				goto IL_041b;
			}
			if (!(name == "Raiton (TCJ)"))
			{
				break;
			}
			goto IL_03fc;
		}
		case 6:
		{
			char c = name[0];
			if (c != 'M')
			{
				if (c != 'R')
				{
					if (c != 'S' || !(name == "Suiton"))
					{
						break;
					}
					goto IL_041b;
				}
				if (!(name == "Raiton"))
				{
					break;
				}
				goto IL_03fc;
			}
			if (name == "Meisui")
			{
				nin.RemoveStatus("Shadow Walker");
				nin.ApplyStatus("Meisui", 30.0);
				nin.GainNinki(50);
			}
			break;
		}
		case 13:
			switch (name[0])
			{
			default:
				return;
			case 'H':
				if (!(name == "Hyosho Ranryu"))
				{
					return;
				}
				break;
			case 'G':
				if (!(name == "Goka Mekkyaku"))
				{
					return;
				}
				break;
			}
			nin.RemoveStatus("Kassatsu");
			break;
		case 8:
			switch (name[0])
			{
			case 'K':
				if (name == "Kassatsu")
				{
					nin.ApplyStatus("Kassatsu", 15.0);
				}
				break;
			case 'D':
				if (name == "Dokumori")
				{
					nin.ApplyStatus("Dokumori", 20.0, 1, 1.05);
					nin.ApplyStatus("Higi", 30.0);
					nin.GainNinki(40);
				}
				break;
			}
			break;
		case 14:
			if (name == "Fleeting Raiju")
			{
				nin.ConsumeStack("Raiju Ready");
			}
			break;
		case 18:
			if (name == "Phantom Kamaitachi")
			{
				nin.RemoveStatus("Phantom Kamaitachi Ready");
			}
			break;
		case 7:
			if (name == "Bunshin")
			{
				nin.SpendNinki(50);
				nin.ApplyStatus("Bunshin", 30.0, 5);
				nin.ApplyStatus("Phantom Kamaitachi Ready", 45.0);
			}
			break;
		case 10:
			if (!(name == "Bhavacakra"))
			{
				break;
			}
			goto IL_05e7;
		case 15:
			if (!(name == "Hellfrog Medium"))
			{
				break;
			}
			goto IL_05e7;
		case 16:
			if (!(name == "Deathfrog Medium"))
			{
				break;
			}
			goto IL_05f0;
		case 20:
			if (name == "Dream Within a Dream")
			{
				recordHit("Dream Within a Dream", action.Potency);
				recordHit("Dream Within a Dream", action.Potency);
			}
			break;
		case 9:
		case 17:
		case 19:
			break;
			IL_05f0:
			nin.SpendNinki(50);
			nin.RemoveStatus("Higi");
			break;
			IL_05e7:
			nin.SpendNinki(50);
			break;
			IL_041b:
			nin.ApplyStatus("Shadow Walker", 20.0);
			break;
			IL_03fc:
			nin.AddStack("Raiju Ready", 30.0, 3);
			break;
		}
	}
}
