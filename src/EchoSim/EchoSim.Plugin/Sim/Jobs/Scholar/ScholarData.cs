using System.Collections.Generic;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Scholar;

public static class ScholarData
{
	public const int BiolysisTickPotency = 85;

	public const int BiolysisTicks = 10;

	public const double BiolysisDuration = 30.0;

	public const double BiolysisRefreshLead = 2.5;

	public const int BanefulImpactionTickPotency = 140;

	public const int BanefulImpactionTicks = 5;

	public const double BanefulImpactionDuration = 15.0;

	public const int AetherflowStacks = 3;

	public const double ChainStratagemCritBonus = 0.1;

	public const double ChainStratagemDuration = 20.0;

	public const double ImpactImminentDuration = 30.0;

	public static readonly IReadOnlyDictionary<string, ActionDef> Actions = new Dictionary<string, ActionDef>
	{
		["Art of War II"] = new ActionDef
		{
			Name = "Art of War II",
			Kind = ActionKind.Gcd,
			Potency = 180,
			CastTime = 1.5,
			MaxTargets = 8
		},
		["Broil IV"] = new ActionDef
		{
			Name = "Broil IV",
			Kind = ActionKind.Gcd,
			Potency = 320,
			CastTime = 1.5
		},
		["Biolysis"] = new ActionDef
		{
			Name = "Biolysis",
			Kind = ActionKind.Gcd,
			Potency = 0
		},
		["Ruin II"] = new ActionDef
		{
			Name = "Ruin II",
			Kind = ActionKind.Gcd,
			Potency = 220
		},
		["Chain Stratagem"] = new ActionDef
		{
			Name = "Chain Stratagem",
			Kind = ActionKind.OffGcd,
			Potency = 0,
			Cooldown = 120.0
		},
		["Baneful Impaction"] = new ActionDef
		{
			Name = "Baneful Impaction",
			MaxTargets = 8,
			Kind = ActionKind.OffGcd,
			Potency = 0
		},
		["Energy Drain"] = new ActionDef
		{
			Name = "Energy Drain",
			Kind = ActionKind.OffGcd,
			Potency = 100
		},
		["Aetherflow"] = new ActionDef
		{
			Name = "Aetherflow",
			Kind = ActionKind.OffGcd,
			Potency = 0,
			Cooldown = 60.0
		},
		["Dissipation"] = new ActionDef
		{
			Name = "Dissipation",
			Kind = ActionKind.OffGcd,
			Potency = 0,
			Cooldown = 180.0
		},
		["Gemdraught"] = new ActionDef
		{
			Name = "Gemdraught",
			Kind = ActionKind.OffGcd,
			Potency = 0,
			Cooldown = 270.0
		}
	};

	public static ActionDef Get(string name)
	{
		return Actions[name];
	}
}
