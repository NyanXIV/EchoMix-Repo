using System;
using System.Collections.Generic;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Sage;

public sealed class SageSim : IJobSim
{
	public string JobName => "Sage";

	public MainAttribute MainAttribute => MainAttribute.Mind;

	public CombatRole Role => CombatRole.Healer;

	public int MainStatModifier { get; init; } = 115;

	public int HastePercent => 0;

	public int AutoAttackPotency => 0;

	public double TraitMultiplier => 1.3;

	public IReadOnlyDictionary<string, ActionDef> Actions => SageData.Actions;

	public SimState CreateState()
	{
		SageState state = new SageState();
		foreach (var (name, action) in SageData.Actions)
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
		SageState sge = (SageState)state;
		return action.Name switch
		{
			"Eukrasia" => !sge.HasStatus("Eukrasia"), 
			"Eukrasian Dosis III" => sge.HasStatus("Eukrasia"), 
			"Dosis III" => !sge.HasStatus("Eukrasia"), 
			"Toxikon II" => false, 
			_ => true, 
		};
	}

	public double EffectivePotency(ActionDef action, SimState state)
	{
		return action.Potency;
	}

	public void OnExecuted(ActionDef action, SimState state, HitRecorder recordHit)
	{
		SageState sge = (SageState)state;
		string name = action.Name;
		if (!(name == "Eukrasia"))
		{
			if (name == "Eukrasian Dosis III")
			{
				sge.RemoveStatus("Eukrasia");
				double overlap = Math.Max(0.0, sge.DotExpiresAt - sge.Time);
				double alreadyPaid = overlap / 3.0;
				if (overlap > 0.0)
				{
					sge.Count("dot.clipped", overlap);
				}
				recordHit("Eukrasian Dosis III (DOT)", 90.0 * (10.0 - alreadyPaid));
				sge.DotExpiresAt = sge.Time + 30.0;
			}
		}
		else
		{
			sge.ApplyStatus("Eukrasia", 30.0);
		}
	}
}
