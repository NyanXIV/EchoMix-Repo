using System.Collections.Generic;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Viper;

public sealed class ViperSim : IJobSim
{
	public string JobName => "Viper";

	public MainAttribute MainAttribute => MainAttribute.Dexterity;

	public CombatRole Role => CombatRole.Melee;

	public int MainStatModifier { get; init; } = 110;

	public int HastePercent => 15;

	public int AutoAttackPotency => 90;

	public IReadOnlyDictionary<string, ActionDef> Actions => ViperData.Actions;

	public SimState CreateState()
	{
		ViperState state = new ViperState();
		foreach (var (name, action) in ViperData.Actions)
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
		ViperState vpr = (ViperState)state;
		switch (action.Name)
		{
		case "Reawaken":
			return !vpr.HasStatus("Reawakened") && (vpr.HasStatus("Ready to Reawaken") || vpr.SerpentOfferings >= 50);
		case "First Generation":
			return vpr.HasStatus("Reawakened") && vpr.AnguineTribute == 5;
		case "Second Generation":
			return vpr.HasStatus("Reawakened") && vpr.AnguineTribute == 4;
		case "Third Generation":
			return vpr.HasStatus("Reawakened") && vpr.AnguineTribute == 3;
		case "Fourth Generation":
			return vpr.HasStatus("Reawakened") && vpr.AnguineTribute == 2;
		case "Ouroboros":
			return vpr.HasStatus("Reawakened") && vpr.AnguineTribute == 1;
		case "Uncoiled Twinfang":
		case "Death Rattle":
		case "First Legacy":
		case "Third Legacy":
		case "Twinfang Bite":
		case "Second Legacy":
		case "Fourth Legacy":
		case "Twinblood Bite":
		case "Uncoiled Twinblood":
			return vpr.PendingLegacy == action.Name;
		case "Uncoiled Fury":
			return vpr.RattlingCoil > 0 && !vpr.HasStatus("Reawakened");
		case "Hunter's Coil":
			return vpr.CoilStep == 1;
		case "Swiftskin's Coil":
			return vpr.CoilStep == 2;
		case "Swiftskin's Sting":
		case "Hunter's Sting":
		{
			string lastComboAction = vpr.LastComboAction;
			return (lastComboAction == "Steel Fangs" || lastComboAction == "Reaving Fangs") ? true : false;
		}
		case "Hindsting Strike":
		case "Flanksting Strike":
			return vpr.LastComboAction == "Hunter's Sting";
		case "Hindsbane Fang":
		case "Flanksbane Fang":
			return vpr.LastComboAction == "Swiftskin's Sting";
		default:
			if (action.IsGcd)
			{
				return !vpr.HasStatus("Reawakened");
			}
			return true;
		}
	}

	public double EffectivePotency(ActionDef action, SimState state)
	{
		return action.Potency;
	}

	public void OnExecuted(ActionDef action, SimState state, HitRecorder recordHit)
	{
		ViperState vpr = (ViperState)state;
		if (action.IsGcd)
		{
			vpr.PendingLegacy = null;
		}
		string name = action.Name;
		if (name == null)
		{
			return;
		}
		switch (name.Length)
		{
		case 11:
			switch (name[0])
			{
			default:
				return;
			case 'S':
				if (!(name == "Steel Fangs"))
				{
					return;
				}
				break;
			case 'R':
				if (!(name == "Reaving Maw"))
				{
					return;
				}
				break;
			}
			goto IL_0423;
		case 9:
			switch (name[0])
			{
			default:
				return;
			case 'S':
				break;
			case 'O':
				if (name == "Ouroboros")
				{
					vpr.AnguineTribute = 0;
					vpr.RemoveStatus("Reawakened");
				}
				return;
			}
			if (!(name == "Steel Maw"))
			{
				break;
			}
			goto IL_0423;
		case 13:
			switch (name[0])
			{
			default:
				return;
			case 'R':
				break;
			case 'H':
				goto IL_0206;
			case 'U':
				if (name == "Uncoiled Fury")
				{
					vpr.RattlingCoil--;
					vpr.PendingLegacy = "Uncoiled Twinfang";
				}
				return;
			case 'T':
				goto IL_0238;
			case 'S':
				goto IL_0249;
			case 'F':
				goto IL_026a;
			}
			if (!(name == "Reaving Fangs"))
			{
				break;
			}
			goto IL_0423;
		case 14:
		{
			char c = name[1];
			if (c != 'i')
			{
				switch (c)
				{
				default:
					return;
				case 'u':
					break;
				case 'w':
					if (name == "Twinblood Bite")
					{
						if (vpr.HasStatus("Swiftskin's Venom"))
						{
							vpr.RemoveStatus("Swiftskin's Venom");
							vpr.PendingLegacy = "Twinfang Bite";
						}
						else
						{
							vpr.PendingLegacy = null;
						}
					}
					return;
				}
				if (!(name == "Hunter's Sting"))
				{
					break;
				}
				goto IL_042b;
			}
			if (!(name == "Hindsbane Fang"))
			{
				break;
			}
			goto IL_049b;
		}
		case 17:
			switch (name[1])
			{
			case 'w':
				break;
			case 'l':
				goto IL_02bf;
			case 'e':
				if (name == "Second Generation")
				{
					vpr.AnguineTribute--;
					vpr.PendingLegacy = "Second Legacy";
				}
				return;
			case 'o':
				if (name == "Fourth Generation")
				{
					vpr.AnguineTribute--;
					vpr.PendingLegacy = "Fourth Legacy";
				}
				return;
			case 'n':
				if (name == "Uncoiled Twinfang")
				{
					vpr.PendingLegacy = "Uncoiled Twinblood";
				}
				return;
			default:
				return;
			}
			if (!(name == "Swiftskin's Sting"))
			{
				break;
			}
			goto IL_0463;
		case 16:
		{
			char c = name[0];
			if ((uint)c <= 72u)
			{
				switch (c)
				{
				default:
					return;
				case 'H':
					break;
				case 'F':
					if (name == "First Generation")
					{
						vpr.AnguineTribute--;
						vpr.PendingLegacy = "First Legacy";
					}
					return;
				}
				if (!(name == "Hindsting Strike"))
				{
					break;
				}
				goto IL_049b;
			}
			if (c != 'S')
			{
				if (c == 'T' && name == "Third Generation")
				{
					vpr.AnguineTribute--;
					vpr.PendingLegacy = "Third Legacy";
				}
				break;
			}
			if (name == "Swiftskin's Bite")
			{
				goto IL_0463;
			}
			if (!(name == "Swiftskin's Coil"))
			{
				break;
			}
			goto IL_054d;
		}
		case 10:
		{
			char c = name[0];
			if (c != 'J')
			{
				if (c != 'V' || !(name == "Vicewinder"))
				{
					break;
				}
				goto IL_04c5;
			}
			if (!(name == "Jagged Maw"))
			{
				break;
			}
			goto IL_049b;
		}
		case 12:
			switch (name[0])
			{
			case 'B':
				break;
			case 'H':
				goto IL_038a;
			case 'D':
				goto IL_039b;
			case 'F':
				goto IL_03ac;
			case 'T':
				goto IL_03bd;
			default:
				return;
			}
			if (!(name == "Bloodied Maw"))
			{
				break;
			}
			goto IL_049b;
		case 15:
		{
			char c = name[0];
			if (c != 'F')
			{
				if (c != 'S' || !(name == "Swiftskin's Den"))
				{
					break;
				}
				goto IL_054d;
			}
			if (!(name == "Flanksbane Fang"))
			{
				break;
			}
			goto IL_049b;
		}
		case 7:
			if (!(name == "Vicepit"))
			{
				break;
			}
			goto IL_04c5;
		case 8:
			if (name == "Reawaken")
			{
				if (vpr.HasStatus("Ready to Reawaken"))
				{
					vpr.RemoveStatus("Ready to Reawaken");
				}
				else
				{
					vpr.SerpentOfferings -= 50;
				}
				vpr.ApplyStatus("Reawakened", 30.0);
				vpr.AnguineTribute = 5;
			}
			break;
		case 18:
			{
				if (!(name == "Uncoiled Twinblood"))
				{
					break;
				}
				goto IL_072b;
			}
			IL_04d3:
			vpr.GainOfferings(5);
			vpr.ApplyStatus("Hunter's Instinct", 40.0, 1, 1.1);
			vpr.ApplyStatus("Hunter's Venom", 30.0);
			vpr.PendingLegacy = "Twinfang Bite";
			vpr.CoilStep = 2;
			break;
			IL_054d:
			vpr.GainOfferings(5);
			vpr.ApplyStatus("Swiftscaled", 40.0);
			vpr.ApplyStatus("Swiftskin's Venom", 30.0);
			vpr.PendingLegacy = "Twinblood Bite";
			vpr.CoilStep = 0;
			break;
			IL_0238:
			if (name == "Twinfang Bite")
			{
				if (vpr.HasStatus("Hunter's Venom"))
				{
					vpr.RemoveStatus("Hunter's Venom");
					vpr.PendingLegacy = "Twinblood Bite";
				}
				else
				{
					vpr.PendingLegacy = null;
				}
			}
			break;
			IL_02bf:
			if (!(name == "Flanksting Strike"))
			{
				break;
			}
			goto IL_049b;
			IL_0463:
			vpr.ApplyStatus("Swiftscaled", 40.0);
			vpr.AdvanceCombo(action);
			break;
			IL_03bd:
			if (!(name == "Third Legacy"))
			{
				break;
			}
			goto IL_072b;
			IL_03ac:
			if (!(name == "First Legacy"))
			{
				break;
			}
			goto IL_072b;
			IL_039b:
			if (!(name == "Death Rattle"))
			{
				break;
			}
			goto IL_072b;
			IL_038a:
			if (!(name == "Hunter's Den"))
			{
				break;
			}
			goto IL_04d3;
			IL_0423:
			vpr.AdvanceCombo(action);
			break;
			IL_04c5:
			vpr.GainCoil();
			vpr.CoilStep = 1;
			break;
			IL_0206:
			if (name == "Hunter's Bite")
			{
				goto IL_042b;
			}
			if (!(name == "Hunter's Coil"))
			{
				break;
			}
			goto IL_04d3;
			IL_049b:
			vpr.GainOfferings(10);
			vpr.FinisherCycle = (vpr.FinisherCycle + 1) % 4;
			vpr.PendingLegacy = "Death Rattle";
			vpr.BreakCombo();
			break;
			IL_026a:
			if (!(name == "Fourth Legacy"))
			{
				break;
			}
			goto IL_072b;
			IL_0249:
			if (!(name == "Second Legacy"))
			{
				if (name == "Serpent's Ire")
				{
					vpr.GainCoil();
					vpr.ApplyStatus("Ready to Reawaken", 30.0);
				}
				break;
			}
			goto IL_072b;
			IL_042b:
			vpr.ApplyStatus("Hunter's Instinct", 40.0, 1, 1.1);
			vpr.AdvanceCombo(action);
			break;
			IL_072b:
			vpr.PendingLegacy = null;
			break;
		}
	}
}
