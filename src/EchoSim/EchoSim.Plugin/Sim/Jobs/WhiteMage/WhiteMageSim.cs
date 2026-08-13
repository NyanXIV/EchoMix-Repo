using System;
using System.Collections.Generic;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.WhiteMage;

public sealed class WhiteMageSim : IJobSim
{
	public string JobName => "White Mage";

	public MainAttribute MainAttribute => MainAttribute.Mind;

	public CombatRole Role => CombatRole.Healer;

	public int MainStatModifier { get; init; } = 115;

	public int HastePercent => 0;

	public int AutoAttackPotency => 0;

	public double TraitMultiplier => 1.3;

	public IReadOnlyDictionary<string, ActionDef> Actions => WhiteMageData.Actions;

	public SimState CreateState()
	{
		WhiteMageState state = new WhiteMageState();
		foreach (var (name, action) in WhiteMageData.Actions)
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
		WhiteMageState whm = (WhiteMageState)state;
		whm.AdvanceResources(whm.Time);
		return action.Name switch
		{
			"Glare IV" => whm.HasStatus("Sacred Sight"), 
			"Afflatus Misery" => whm.BloodLilyReady, 
			"Afflatus Rapture" => whm.Lilies > 0 && !whm.BloodLilyReady, 
			_ => true, 
		};
	}

	public double EffectivePotency(ActionDef action, SimState state)
	{
		return action.Potency;
	}

	public int TransientHastePercent(SimState state)
	{
		if (!state.HasStatus("Presence of Mind"))
		{
			return 0;
		}
		return 20;
	}

	public void OnExecuted(ActionDef action, SimState state, HitRecorder recordHit)
	{
		WhiteMageState whm = (WhiteMageState)state;
		whm.AdvanceResources(whm.Time);
		switch (action.Name)
		{
		case "Dia":
		{
			double overlap = Math.Max(0.0, whm.DotExpiresAt - whm.Time);
			double alreadyPaid = overlap / 3.0;
			if (overlap > 0.0)
			{
				whm.Count("dot.clipped", overlap);
			}
			recordHit("Dia (DOT)", 85.0 * (10.0 - alreadyPaid));
			whm.DotExpiresAt = whm.Time + 30.0;
			break;
		}
		case "Glare IV":
			whm.ConsumeStack("Sacred Sight");
			break;
		case "Afflatus Rapture":
			whm.Lilies--;
			whm.BloodLily++;
			break;
		case "Afflatus Misery":
			whm.BloodLily = 0;
			break;
		case "Presence of Mind":
			whm.ApplyStatus("Presence of Mind", 15.0);
			whm.ApplyStatus("Sacred Sight", 30.0, 3);
			break;
		}
	}
}
