using System.Collections.Generic;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Dancer;

public static class DancerData
{
	public const double DancerFalloff = 0.6;

	public const double StarfallFalloff = 0.75;

	public const int MaxEsprit = 100;

	public const int SaberDanceCost = 50;

	public const int EspritSpendThreshold = 80;

	public const int MaxFeathers = 4;

	public const int EspritPerCombo = 5;

	public const int EspritPerProc = 10;

	public const int TillanaEsprit = 50;

	public const double ExternalEspritPerSecond = 1.3822115384615385;

	public const double ProcChance = 0.5;

	public const double ProcDuration = 30.0;

	public const double StepRecast = 1.5;

	public const double DanceStepRecast = 1.0;

	public const int StandardSteps = 2;

	public const int TechnicalSteps = 4;

	public const double PrePullStandardStep = 15.0;

	public const double FlourishBurstHold = 15.0;

	public const double StandardFinishMulti = 1.05;

	public const double TechnicalFinishMulti = 1.05;

	public const double StandardFinishDuration = 60.0;

	public const double TechnicalFinishDuration = 20.0;

	public const double DevilmentDuration = 20.0;

	public const double DevilmentCritBonus = 0.2;

	public const double DevilmentDirectHitBonus = 0.2;

	public const double ReadyDuration = 30.0;

	public static readonly IReadOnlyDictionary<string, ActionDef> Actions = new Dictionary<string, ActionDef>
	{
		["Windmill"] = new ActionDef
		{
			Name = "Windmill",
			Kind = ActionKind.Gcd,
			Potency = 120,
			IsComboStarter = true,
			MaxTargets = 8
		},
		["Bladeshower"] = new ActionDef
		{
			Name = "Bladeshower",
			Kind = ActionKind.Gcd,
			Potency = 100,
			ComboPotency = 160,
			ComboFrom = "Windmill",
			MaxTargets = 8
		},
		["Rising Windmill"] = new ActionDef
		{
			Name = "Rising Windmill",
			Kind = ActionKind.Gcd,
			Potency = 160,
			MaxTargets = 8
		},
		["Bloodshower"] = new ActionDef
		{
			Name = "Bloodshower",
			Kind = ActionKind.Gcd,
			Potency = 200,
			MaxTargets = 8
		},
		["Fan Dance II"] = new ActionDef
		{
			Name = "Fan Dance II",
			Kind = ActionKind.OffGcd,
			Potency = 100,
			SharesCooldownWith = new string[1] { "Fan Dance" },
			MaxTargets = 8
		},
		["Cascade"] = new ActionDef
		{
			Name = "Cascade",
			Kind = ActionKind.Gcd,
			Potency = 220,
			IsComboStarter = true
		},
		["Fountain"] = new ActionDef
		{
			Name = "Fountain",
			Kind = ActionKind.Gcd,
			Potency = 120,
			ComboPotency = 280,
			ComboFrom = "Cascade"
		},
		["Reverse Cascade"] = new ActionDef
		{
			Name = "Reverse Cascade",
			Kind = ActionKind.Gcd,
			Potency = 280,
			PreservesCombo = true
		},
		["Fountainfall"] = new ActionDef
		{
			Name = "Fountainfall",
			Kind = ActionKind.Gcd,
			Potency = 340,
			PreservesCombo = true
		},
		["Saber Dance"] = new ActionDef
		{
			Name = "Saber Dance",
			MaxTargets = 8,
			Falloff = 0.6,
			Kind = ActionKind.Gcd,
			Potency = 540,
			PreservesCombo = true
		},
		["Dance of the Dawn"] = new ActionDef
		{
			Name = "Dance of the Dawn",
			MaxTargets = 8,
			Falloff = 0.6,
			Kind = ActionKind.Gcd,
			Potency = 1000,
			PreservesCombo = true
		},
		["Starfall Dance"] = new ActionDef
		{
			Name = "Starfall Dance",
			MaxTargets = 8,
			Falloff = 0.75,
			Kind = ActionKind.Gcd,
			Potency = 600,
			PreservesCombo = true
		},
		["Tillana"] = new ActionDef
		{
			Name = "Tillana",
			MaxTargets = 8,
			Falloff = 0.6,
			Kind = ActionKind.Gcd,
			Potency = 600,
			PreservesCombo = true
		},
		["Last Dance"] = new ActionDef
		{
			Name = "Last Dance",
			MaxTargets = 8,
			Falloff = 0.6,
			Kind = ActionKind.Gcd,
			Potency = 540,
			PreservesCombo = true
		},
		["Finishing Move"] = new ActionDef
		{
			Name = "Finishing Move",
			MaxTargets = 8,
			Falloff = 0.6,
			Kind = ActionKind.Gcd,
			Potency = 850,
			Cooldown = 30.0,
			SharesCooldownWith = new string[1] { "Standard Step" },
			PreservesCombo = true
		},
		["Standard Step"] = new ActionDef
		{
			Name = "Standard Step",
			Kind = ActionKind.Gcd,
			Cooldown = 30.0,
			FixedRecast = 1.5,
			PreservesCombo = true
		},
		["Technical Step"] = new ActionDef
		{
			Name = "Technical Step",
			Kind = ActionKind.Gcd,
			Cooldown = 120.0,
			FixedRecast = 1.5,
			PreservesCombo = true
		},
		["Dance Step"] = new ActionDef
		{
			Name = "Dance Step",
			Kind = ActionKind.Gcd,
			Potency = 0,
			FixedRecast = 1.0,
			PreservesCombo = true
		},
		["Emboite"] = NamedStep("Emboite"),
		["Entrechat"] = NamedStep("Entrechat"),
		["Jete"] = NamedStep("Jete"),
		["Pirouette"] = NamedStep("Pirouette"),
		["Double Standard Finish"] = new ActionDef
		{
			Name = "Double Standard Finish",
			MaxTargets = 8,
			Falloff = 0.6,
			Kind = ActionKind.Gcd,
			Potency = 850,
			FixedRecast = 1.5,
			PreservesCombo = true
		},
		["Quadruple Technical Finish"] = new ActionDef
		{
			Name = "Quadruple Technical Finish",
			MaxTargets = 8,
			Falloff = 0.6,
			Kind = ActionKind.Gcd,
			Potency = 1300,
			FixedRecast = 1.5,
			PreservesCombo = true
		},
		["Fan Dance"] = new ActionDef
		{
			Name = "Fan Dance",
			Kind = ActionKind.OffGcd,
			Potency = 180,
			Cooldown = 1.0
		},
		["Fan Dance III"] = new ActionDef
		{
			Name = "Fan Dance III",
			MaxTargets = 8,
			Falloff = 0.6,
			Kind = ActionKind.OffGcd,
			Potency = 220,
			Cooldown = 1.0
		},
		["Fan Dance IV"] = new ActionDef
		{
			Name = "Fan Dance IV",
			MaxTargets = 8,
			Falloff = 0.6,
			Kind = ActionKind.OffGcd,
			Potency = 460,
			Cooldown = 1.0
		},
		["Flourish"] = new ActionDef
		{
			Name = "Flourish",
			Kind = ActionKind.OffGcd,
			Cooldown = 60.0
		},
		["Devilment"] = new ActionDef
		{
			Name = "Devilment",
			Kind = ActionKind.OffGcd,
			Cooldown = 120.0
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

	private static ActionDef NamedStep(string name)
	{
		return new ActionDef
		{
			Name = name,
			Kind = ActionKind.Gcd,
			Potency = 0,
			FixedRecast = 1.0,
			PreservesCombo = true
		};
	}
}
