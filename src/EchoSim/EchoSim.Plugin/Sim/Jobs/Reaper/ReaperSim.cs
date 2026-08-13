using System.Collections.Generic;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Reaper;

public sealed class ReaperSim : IJobSim
{
	public string JobName => "Reaper";

	public MainAttribute MainAttribute => MainAttribute.Strength;

	public CombatRole Role => CombatRole.Melee;

	public int MainStatModifier { get; init; } = 115;

	public int HastePercent => 0;

	public int AutoAttackPotency => 90;

	public IReadOnlyDictionary<string, ActionDef> Actions => ReaperData.Actions;

	public SimState CreateState()
	{
		ReaperState state = new ReaperState();
		foreach (var (name, action) in ReaperData.Actions)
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
		ReaperState rpr = (ReaperState)state;
		switch (action.Name)
		{
		case "Void Reaping":
			return rpr.HasStatus("Enshrouded") && rpr.LemureShroud > 0;
		case "Cross Reaping":
			return rpr.HasStatus("Enshrouded") && rpr.LemureShroud > 0;
		case "Communio":
			return rpr.HasStatus("Enshrouded") && rpr.LemureShroud > 0;
		case "Sacrificium":
			return rpr.HasStatus("Enshrouded") && rpr.HasStatus("Oblatio");
		case "Lemure's Slice":
			return rpr.HasStatus("Enshrouded") && rpr.VoidShroud >= 2;
		case "Perfectio":
			return rpr.HasStatus("Perfectio Parata");
		case "Gibbet":
		case "Gallows":
			return rpr.HasStatus("Soul Reaver") && !rpr.HasStatus("Enshrouded");
		case "Executioner's Gibbet":
		case "Executioner's Gallows":
			return rpr.HasStatus("Executioner") && !rpr.HasStatus("Enshrouded");
		case "Guillotine":
			return rpr.HasStatus("Soul Reaver") && !rpr.HasStatus("Enshrouded");
		case "Executioner's Guillotine":
			return rpr.HasStatus("Executioner") && !rpr.HasStatus("Enshrouded");
		case "Grim Reaping":
			return rpr.HasStatus("Enshrouded") && rpr.LemureShroud > 0;
		case "Unveiled Gibbet":
			return rpr.Soul >= 50 && !rpr.HasStatus("Enshrouded") && !rpr.HasStatus("Soul Reaver") && !rpr.HasStatus("Enhanced Gallows");
		case "Unveiled Gallows":
			return rpr.Soul >= 50 && !rpr.HasStatus("Enshrouded") && !rpr.HasStatus("Soul Reaver") && rpr.HasStatus("Enhanced Gallows");
		case "Grim Swathe":
			return rpr.Soul >= 50 && !rpr.HasStatus("Enshrouded") && !rpr.HasStatus("Soul Reaver");
		case "Gluttony":
			return rpr.Soul >= 50 && !rpr.HasStatus("Enshrouded");
		case "Enshroud":
			return !rpr.HasStatus("Enshrouded") && (rpr.HasStatus("Ideal Host") || rpr.Shroud >= 50);
		case "Plentiful Harvest":
			return rpr.HasStatus("Immortal Sacrifice") && !rpr.HasStatus("Enshrouded");
		case "Whorl of Death":
		case "Shadow of Death":
			return true;
		default:
			if (action.IsGcd)
			{
				return !rpr.HasStatus("Enshrouded") && (action.ComboFrom == null || rpr.IsComboReady(action));
			}
			return true;
		}
	}

	public double EffectivePotency(ActionDef action, SimState state)
	{
		ReaperState rpr = (ReaperState)state;
		string name = action.Name;
		if ((name == "Void Reaping" || name == "Cross Reaping") ? true : false)
		{
			return ((action.Name == "Void Reaping") ? rpr.HasStatus("Enhanced Void Reaping") : rpr.HasStatus("Enhanced Cross Reaping")) ? action.Potency : 580;
		}
		return (action.ComboFrom != null && rpr.IsComboReady(action)) ? action.ComboPotency : action.Potency;
	}

	public void OnExecuted(ActionDef action, SimState state, HitRecorder recordHit)
	{
		ReaperState rpr = (ReaperState)state;
		string name = action.Name;
		if (name == null)
		{
			return;
		}
		switch (name.Length)
		{
		default:
			return;
		case 12:
			switch (name[0])
			{
			default:
				return;
			case 'W':
				break;
			case 'G':
				if (name == "Grim Reaping")
				{
					rpr.LemureShroud--;
					rpr.VoidShroud++;
				}
				return;
			case 'V':
				if (name == "Void Reaping")
				{
					rpr.LemureShroud--;
					rpr.VoidShroud++;
					rpr.RemoveStatus("Enhanced Void Reaping");
					rpr.ApplyStatus("Enhanced Cross Reaping", 30.0);
				}
				return;
			}
			if (!(name == "Waxing Slice"))
			{
				return;
			}
			goto IL_032c;
		case 14:
		{
			char c = name[0];
			if (c != 'I')
			{
				if (c != 'L')
				{
					if (c != 'W' || !(name == "Whorl of Death"))
					{
						return;
					}
					goto IL_033c;
				}
				if (!(name == "Lemure's Slice"))
				{
					return;
				}
				goto IL_0644;
			}
			if (!(name == "Infernal Slice"))
			{
				return;
			}
			goto IL_032c;
		}
		case 15:
		{
			char c = name[0];
			if (c != 'L')
			{
				if (c != 'S')
				{
					if (c != 'U' || !(name == "Unveiled Gibbet"))
					{
						return;
					}
					break;
				}
				if (!(name == "Shadow of Death"))
				{
					return;
				}
				goto IL_033c;
			}
			if (!(name == "Lemure's Scythe"))
			{
				return;
			}
			goto IL_0644;
		}
		case 10:
		{
			char c = name[0];
			if (c != 'G')
			{
				if (c != 'S' || !(name == "Soul Slice"))
				{
					return;
				}
				goto IL_0375;
			}
			if (!(name == "Guillotine"))
			{
				return;
			}
			goto IL_044e;
		}
		case 11:
		{
			char c = name[1];
			if (c != 'a')
			{
				if (c != 'o')
				{
					if (c != 'r' || !(name == "Grim Swathe"))
					{
						return;
					}
					break;
				}
				if (!(name == "Soul Scythe"))
				{
					return;
				}
				goto IL_0375;
			}
			if (name == "Sacrificium")
			{
				rpr.RemoveStatus("Oblatio");
			}
			return;
		}
		case 13:
			switch (name[0])
			{
			case 'C':
				if (name == "Cross Reaping")
				{
					rpr.LemureShroud--;
					rpr.VoidShroud++;
					rpr.RemoveStatus("Enhanced Cross Reaping");
					rpr.ApplyStatus("Enhanced Void Reaping", 30.0);
				}
				break;
			case 'A':
				if (name == "Arcane Circle")
				{
					rpr.ApplyStatus("Arcane Circle", 20.0, 1, 1.03);
					rpr.ApplyStatus("Immortal Sacrifice", 30.0);
				}
				break;
			}
			return;
		case 8:
			switch (name[0])
			{
			case 'C':
				if (name == "Communio")
				{
					rpr.LemureShroud--;
					rpr.RemoveStatus("Enshrouded");
					rpr.RemoveStatus("Oblatio");
					rpr.VoidShroud = 0;
					rpr.LemureShroud = 0;
					if (rpr.HasStatus("Perfectio Occulta"))
					{
						rpr.RemoveStatus("Perfectio Occulta");
						rpr.ApplyStatus("Perfectio Parata", 30.0);
					}
				}
				break;
			case 'G':
				if (name == "Gluttony")
				{
					rpr.Soul -= 50;
					rpr.ApplyStatus("Executioner", 30.0, 2);
				}
				break;
			case 'E':
				if (name == "Enshroud")
				{
					if (rpr.HasStatus("Ideal Host"))
					{
						rpr.RemoveStatus("Ideal Host");
					}
					else
					{
						rpr.Shroud -= 50;
					}
					rpr.ApplyStatus("Enshrouded", 30.0);
					rpr.ApplyStatus("Oblatio", 30.0);
					rpr.LemureShroud = 5;
					rpr.VoidShroud = 0;
				}
				break;
			case 'D':
			case 'F':
				break;
			}
			return;
		case 5:
			if (!(name == "Slice"))
			{
				return;
			}
			goto IL_032c;
		case 6:
			if (!(name == "Gibbet"))
			{
				return;
			}
			goto IL_037e;
		case 20:
			if (!(name == "Executioner's Gibbet"))
			{
				return;
			}
			goto IL_037e;
		case 7:
			if (!(name == "Gallows"))
			{
				return;
			}
			goto IL_03e6;
		case 21:
			if (!(name == "Executioner's Gallows"))
			{
				return;
			}
			goto IL_03e6;
		case 24:
			if (!(name == "Executioner's Guillotine"))
			{
				return;
			}
			goto IL_044e;
		case 17:
			if (name == "Plentiful Harvest")
			{
				rpr.RemoveStatus("Immortal Sacrifice");
				rpr.ApplyStatus("Ideal Host", 30.0);
				rpr.ApplyStatus("Perfectio Occulta", 30.0);
			}
			return;
		case 9:
			if (name == "Perfectio")
			{
				rpr.RemoveStatus("Perfectio Parata");
			}
			return;
		case 16:
			if (!(name == "Unveiled Gallows"))
			{
				return;
			}
			break;
		case 18:
		case 19:
		case 22:
		case 23:
			return;
			IL_044e:
			rpr.GainShroud(10);
			rpr.ConsumeStack((action.Name == "Guillotine") ? "Soul Reaver" : "Executioner");
			if (rpr.HasStatus("Enhanced Gallows"))
			{
				rpr.RemoveStatus("Enhanced Gallows");
				rpr.ApplyStatus("Enhanced Gibbet", 30.0);
			}
			else
			{
				rpr.RemoveStatus("Enhanced Gibbet");
				rpr.ApplyStatus("Enhanced Gallows", 30.0);
			}
			return;
			IL_033c:
			rpr.GainSoul(10);
			rpr.ApplyStatus("Death's Design", 30.0, 1, 1.1);
			return;
			IL_03e6:
			rpr.GainShroud(10);
			rpr.ConsumeStack((action.Name == "Gallows") ? "Soul Reaver" : "Executioner");
			rpr.RemoveStatus("Enhanced Gallows");
			rpr.ApplyStatus("Enhanced Gibbet", 30.0);
			return;
			IL_0644:
			rpr.VoidShroud -= 2;
			return;
			IL_037e:
			rpr.GainShroud(10);
			rpr.ConsumeStack((action.Name == "Gibbet") ? "Soul Reaver" : "Executioner");
			rpr.RemoveStatus("Enhanced Gibbet");
			rpr.ApplyStatus("Enhanced Gallows", 30.0);
			return;
			IL_032c:
			rpr.GainSoul(10);
			rpr.AdvanceCombo(action);
			return;
			IL_0375:
			rpr.GainSoul(50);
			return;
		}
		rpr.Soul -= 50;
		rpr.ApplyStatus("Soul Reaver", 30.0);
	}
}
