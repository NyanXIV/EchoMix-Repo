using System.Collections.Generic;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Dancer;

public sealed class DancerSim : IJobSim
{
	public string JobName => "Dancer";

	public MainAttribute MainAttribute => MainAttribute.Dexterity;

	public CombatRole Role => CombatRole.PhysicalRanged;

	public int MainStatModifier { get; init; } = 115;

	public int HastePercent => 0;

	public int AutoAttackPotency => 90;

	public double TraitMultiplier => 1.2;

	public IReadOnlyDictionary<string, ActionDef> Actions => DancerData.Actions;

	public SimState CreateState()
	{
		DancerState state = new DancerState();
		foreach (var (name, action) in DancerData.Actions)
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
		DancerState dnc = (DancerState)state;
		if (action.IsGcd)
		{
			if (dnc.StepsRemaining > 0)
			{
				return action.Name == "Dance Step";
			}
			if (dnc.FinishReady)
			{
				return action.Name == (dnc.DancingTechnical ? "Quadruple Technical Finish" : "Double Standard Finish");
			}
		}
		switch (action.Name)
		{
		case "Dance Step":
			return false;
		case "Double Standard Finish":
		case "Quadruple Technical Finish":
			return false;
		case "Emboite":
		case "Entrechat":
		case "Pirouette":
		case "Jete":
			return false;
		case "Reverse Cascade":
		case "Rising Windmill":
			return dnc.HasStatus("Silken Symmetry") || dnc.HasStatus("Flourishing Symmetry");
		case "Fountainfall":
		case "Bloodshower":
			return dnc.HasStatus("Silken Flow") || dnc.HasStatus("Flourishing Flow");
		case "Saber Dance":
			return dnc.Esprit >= 50;
		case "Dance of the Dawn":
			return dnc.Esprit >= 50 && dnc.HasStatus("Dance of the Dawn Ready");
		case "Starfall Dance":
			return dnc.HasStatus("Flourishing Starfall");
		case "Tillana":
			return dnc.HasStatus("Flourishing Finish");
		case "Last Dance":
			return dnc.HasStatus("Last Dance Ready");
		case "Finishing Move":
			return dnc.HasStatus("Finishing Move Ready");
		case "Fan Dance":
		case "Fan Dance II":
			return dnc.Feathers > 0;
		case "Fan Dance III":
			return dnc.HasStatus("Threefold Fan Dance");
		case "Fan Dance IV":
			return dnc.HasStatus("Fourfold Fan Dance");
		default:
			if (action.ComboFrom != null)
			{
				return dnc.IsComboReady(action);
			}
			return true;
		}
	}

	public bool IsAutoCrit(ActionDef action, SimState state)
	{
		return action.Name == "Starfall Dance";
	}

	public bool IsAutoDirectHit(ActionDef action, SimState state)
	{
		return IsAutoCrit(action, state);
	}

	public double EffectivePotency(ActionDef action, SimState state)
	{
		DancerState dnc = (DancerState)state;
		return (action.ComboFrom != null && dnc.IsComboReady(action)) ? action.ComboPotency : action.Potency;
	}

	public void OnExecuted(ActionDef action, SimState state, HitRecorder recordHit)
	{
		DancerState dnc = (DancerState)state;
		CollectExternalEsprit(dnc);
		string name = action.Name;
		if (name == null)
		{
			return;
		}
		switch (name.Length)
		{
		default:
			return;
		case 7:
			switch (name[0])
			{
			default:
				return;
			case 'C':
				break;
			case 'T':
				if (name == "Tillana")
				{
					dnc.RemoveStatus("Flourishing Finish");
					dnc.GainEsprit(50);
				}
				return;
			}
			if (!(name == "Cascade"))
			{
				return;
			}
			goto IL_0325;
		case 8:
		{
			char c = name[1];
			if (c != 'i')
			{
				switch (c)
				{
				default:
					return;
				case 'o':
					break;
				case 'l':
					if (name == "Flourish")
					{
						dnc.ApplyStatus("Flourishing Symmetry", 30.0);
						dnc.ApplyStatus("Flourishing Flow", 30.0);
						dnc.ApplyStatus("Threefold Fan Dance", 30.0);
						dnc.ApplyStatus("Fourfold Fan Dance", 30.0);
						dnc.ApplyStatus("Finishing Move Ready", 30.0);
					}
					return;
				}
				if (!(name == "Fountain"))
				{
					return;
				}
				goto IL_0345;
			}
			if (!(name == "Windmill"))
			{
				return;
			}
			goto IL_0325;
		}
		case 11:
		{
			char c = name[2];
			if (c != 'a')
			{
				switch (c)
				{
				default:
					return;
				case 'o':
					break;
				case 'b':
					if (name == "Saber Dance")
					{
						dnc.Esprit -= 50;
					}
					return;
				}
				if (!(name == "Bloodshower"))
				{
					return;
				}
				goto IL_0383;
			}
			if (!(name == "Bladeshower"))
			{
				return;
			}
			goto IL_0345;
		}
		case 15:
			switch (name[1])
			{
			default:
				return;
			case 'e':
				if (!(name == "Reverse Cascade"))
				{
					return;
				}
				break;
			case 'i':
				if (!(name == "Rising Windmill"))
				{
					return;
				}
				break;
			}
			ConsumeProc(dnc, "Flourishing Symmetry", "Silken Symmetry");
			dnc.GainEsprit(10);
			RollFeather(dnc);
			return;
		case 12:
		{
			char c = name[11];
			if (c != 'I')
			{
				switch (c)
				{
				default:
					return;
				case 'l':
					break;
				case 'V':
					if (name == "Fan Dance IV")
					{
						dnc.RemoveStatus("Fourfold Fan Dance");
					}
					return;
				}
				if (!(name == "Fountainfall"))
				{
					return;
				}
				goto IL_0383;
			}
			if (!(name == "Fan Dance II"))
			{
				return;
			}
			break;
		}
		case 14:
			switch (name[0])
			{
			case 'S':
				if (name == "Starfall Dance")
				{
					dnc.RemoveStatus("Flourishing Starfall");
				}
				break;
			case 'T':
				if (name == "Technical Step")
				{
					dnc.StepsRemaining = 4;
					dnc.DancingTechnical = true;
				}
				break;
			case 'F':
				if (name == "Finishing Move")
				{
					dnc.RemoveStatus("Finishing Move Ready");
					ApplyStandardFinish(dnc);
				}
				break;
			}
			return;
		case 10:
			switch (name[0])
			{
			case 'L':
				if (name == "Last Dance")
				{
					dnc.RemoveStatus("Last Dance Ready");
				}
				break;
			case 'D':
				if (name == "Dance Step")
				{
					dnc.StepsRemaining--;
					if (dnc.StepsRemaining <= 0)
					{
						dnc.FinishReady = true;
					}
				}
				break;
			}
			return;
		case 13:
			switch (name[0])
			{
			case 'S':
				if (name == "Standard Step")
				{
					dnc.StepsRemaining = 2;
					dnc.DancingTechnical = false;
				}
				break;
			case 'F':
				if (name == "Fan Dance III")
				{
					dnc.RemoveStatus("Threefold Fan Dance");
				}
				break;
			}
			return;
		case 9:
			switch (name[0])
			{
			default:
				return;
			case 'F':
				break;
			case 'D':
				if (name == "Devilment")
				{
					dnc.ApplyStatus("Devilment", 20.0, 1, 1.0, 0.2, 0.2);
					dnc.ApplyStatus("Flourishing Starfall", 20.0);
				}
				return;
			}
			if (!(name == "Fan Dance"))
			{
				return;
			}
			break;
		case 17:
			if (name == "Dance of the Dawn")
			{
				dnc.Esprit -= 50;
				dnc.RemoveStatus("Dance of the Dawn Ready");
			}
			return;
		case 22:
			if (name == "Double Standard Finish")
			{
				dnc.FinishReady = false;
				ApplyStandardFinish(dnc);
			}
			return;
		case 26:
			if (name == "Quadruple Technical Finish")
			{
				dnc.FinishReady = false;
				dnc.ApplyStatus("Technical Finish", 20.0, 1, 1.05);
				dnc.ApplyStatus("Flourishing Finish", 30.0);
				dnc.ApplyStatus("Dance of the Dawn Ready", 30.0);
			}
			return;
		case 16:
		case 18:
		case 19:
		case 20:
		case 21:
		case 23:
		case 24:
		case 25:
			return;
			IL_0345:
			dnc.GainEsprit(5);
			Roll(dnc, ref dnc.FlowCharge, "Silken Flow");
			dnc.BreakCombo();
			return;
			IL_0325:
			dnc.GainEsprit(5);
			Roll(dnc, ref dnc.SymmetryCharge, "Silken Symmetry");
			dnc.AdvanceCombo(action);
			return;
			IL_0383:
			ConsumeProc(dnc, "Flourishing Flow", "Silken Flow");
			dnc.GainEsprit(10);
			RollFeather(dnc);
			return;
		}
		dnc.Feathers--;
		Roll(dnc, ref dnc.FanDanceCharge, "Threefold Fan Dance");
	}

	private static void ApplyStandardFinish(DancerState dnc)
	{
		dnc.ApplyStatus("Standard Finish", 60.0, 1, 1.05);
		dnc.ApplyStatus("Last Dance Ready", 30.0);
	}

	private static void CollectExternalEsprit(DancerState dnc)
	{
		double elapsed = dnc.Time - dnc.ExternalEspritCollectedAt;
		dnc.ExternalEspritCollectedAt = dnc.Time;
		if (!(elapsed <= 0.0) && (dnc.HasStatus("Standard Finish") || dnc.HasStatus("Technical Finish")))
		{
			dnc.ExternalEsprit += elapsed * 1.3822115384615385;
			int whole = (int)dnc.ExternalEsprit;
			if (whole > 0)
			{
				dnc.ExternalEsprit -= whole;
				dnc.GainEsprit(whole);
			}
		}
	}

	private static void Roll(DancerState dnc, ref double charge, string status)
	{
		charge += 0.5;
		if (!(charge < 1.0))
		{
			charge -= 1.0;
			dnc.ApplyStatus(status, 30.0);
		}
	}

	private static void RollFeather(DancerState dnc)
	{
		dnc.FeatherCharge += 0.5;
		if (!(dnc.FeatherCharge < 1.0))
		{
			dnc.FeatherCharge -= 1.0;
			dnc.GainFeather();
		}
	}

	private static void ConsumeProc(DancerState dnc, string flourishing, string silken)
	{
		if (dnc.HasStatus(flourishing))
		{
			dnc.RemoveStatus(flourishing);
		}
		else
		{
			dnc.RemoveStatus(silken);
		}
	}
}
