using System;
using System.Collections.Generic;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Scholar;

public sealed class ScholarSim : IJobSim
{
	public string JobName => "Scholar";

	public MainAttribute MainAttribute => MainAttribute.Mind;

	public CombatRole Role => CombatRole.Healer;

	public int MainStatModifier { get; init; } = 115;

	public int HastePercent => 0;

	public int AutoAttackPotency => 0;

	public double TraitMultiplier => 1.3;

	public IReadOnlyDictionary<string, ActionDef> Actions => ScholarData.Actions;

	public SimState CreateState()
	{
		ScholarState state = new ScholarState();
		foreach (var (name, action) in ScholarData.Actions)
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
		ScholarState sch = (ScholarState)state;
		switch (action.Name)
		{
		case "Energy Drain":
			return sch.Aetherflow > 0;
		case "Baneful Impaction":
			return sch.HasStatus("Impact Imminent");
		case "Aetherflow":
		case "Dissipation":
			return sch.Aetherflow == 0;
		case "Ruin II":
			return false;
		default:
			return true;
		}
	}

	public double EffectivePotency(ActionDef action, SimState state)
	{
		return action.Potency;
	}

	public void OnExecuted(ActionDef action, SimState state, HitRecorder recordHit)
	{
		ScholarState sch = (ScholarState)state;
		switch (action.Name)
		{
		case "Biolysis":
		{
			double overlap = Math.Max(0.0, sch.DotExpiresAt - sch.Time);
			double alreadyPaid = overlap / 3.0;
			if (overlap > 0.0)
			{
				sch.Count("dot.clipped", overlap);
			}
			recordHit("Biolysis (DOT)", 85.0 * (10.0 - alreadyPaid));
			sch.DotExpiresAt = sch.Time + 30.0;
			break;
		}
		case "Chain Stratagem":
			sch.ApplyStatus("Chain Stratagem", 20.0, 1, 1.0, 0.1);
			sch.ApplyStatus("Impact Imminent", 30.0);
			break;
		case "Baneful Impaction":
			sch.RemoveStatus("Impact Imminent");
			recordHit("Baneful Impaction (DOT)", 700.0 * action.TargetMultiplier(state.Targets));
			break;
		case "Aetherflow":
		case "Dissipation":
			sch.Aetherflow = 3;
			break;
		case "Energy Drain":
			sch.Aetherflow--;
			break;
		}
	}
}
