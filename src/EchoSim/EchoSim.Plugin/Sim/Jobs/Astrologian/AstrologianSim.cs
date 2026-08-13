using System;
using System.Collections.Generic;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Astrologian;

public sealed class AstrologianSim : IJobSim
{
	public string JobName => "Astrologian";

	public MainAttribute MainAttribute => MainAttribute.Mind;

	public CombatRole Role => CombatRole.Healer;

	public int MainStatModifier { get; init; } = 115;

	public int HastePercent => 0;

	public int AutoAttackPotency => 0;

	public double TraitMultiplier => 1.3;

	public IReadOnlyDictionary<string, ActionDef> Actions => AstrologianData.Actions;

	public SimState CreateState()
	{
		AstrologianState state = new AstrologianState();
		foreach (var (name, action) in AstrologianData.Actions)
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
		AstrologianState ast = (AstrologianState)state;
		return action.Name switch
		{
			"Oracle" => ast.HasStatus("Divining"), 
			"Lord of Crowns" => ast.LordReady, 
			"Astral Draw" => ast.NextDrawIsAstral, 
			"Umbral Draw" => !ast.NextDrawIsAstral, 
			"Earthly Star" => ast.GiantDominanceAt == double.MaxValue, 
			"Stellar Detonation" => ast.Time + 1E-09 >= ast.GiantDominanceAt, 
			_ => true, 
		};
	}

	public double EffectivePotency(ActionDef action, SimState state)
	{
		return action.Potency;
	}

	public void OnExecuted(ActionDef action, SimState state, HitRecorder recordHit)
	{
		AstrologianState ast = (AstrologianState)state;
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
			case 'C':
				if (name == "Combust III")
				{
					double overlap = Math.Max(0.0, ast.DotExpiresAt - ast.Time);
					double alreadyPaid = overlap / 3.0;
					if (overlap > 0.0)
					{
						ast.Count("dot.clipped", overlap);
					}
					recordHit("Combust III (DOT)", 70.0 * (10.0 - alreadyPaid));
					ast.DotExpiresAt = ast.Time + 30.0;
				}
				break;
			case 'A':
				if (name == "Astral Draw")
				{
					ast.LordReady = true;
					ast.NextDrawIsAstral = false;
				}
				break;
			case 'U':
				if (name == "Umbral Draw")
				{
					ast.NextDrawIsAstral = true;
				}
				break;
			}
			break;
		case 10:
			switch (name[0])
			{
			case 'D':
				if (name == "Divination")
				{
					ast.ApplyStatus("Divination", 20.0, 1, 1.06);
					ast.ApplyStatus("Divining", 30.0);
				}
				break;
			case 'L':
				_ = name == "Lightspeed";
				break;
			}
			break;
		case 6:
			if (name == "Oracle")
			{
				ast.RemoveStatus("Divining");
			}
			break;
		case 14:
			if (name == "Lord of Crowns")
			{
				ast.LordReady = false;
			}
			break;
		case 12:
			if (name == "Earthly Star")
			{
				ast.GiantDominanceAt = ast.Time + 10.0;
				ast.StarExpiresAt = ast.Time + 20.0;
			}
			break;
		case 18:
			if (name == "Stellar Detonation")
			{
				ast.GiantDominanceAt = double.MaxValue;
				ast.StarExpiresAt = double.MaxValue;
			}
			break;
		}
	}
}
