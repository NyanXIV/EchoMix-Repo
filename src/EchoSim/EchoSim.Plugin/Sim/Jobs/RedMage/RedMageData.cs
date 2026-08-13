using System.Collections.Generic;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.RedMage;

public static class RedMageData
{
	public const double RedMageFalloff = 0.55;

	public const int MaxMana = 100;

	public const int MeleeComboCost = 50;

	public const int RiposteCost = 20;

	public const int ContinuationCost = 15;

	public const int ManaPerVerspell = 6;

	public const int ManaPerJolt = 2;

	public const int ManaPerGrandImpact = 3;

	public const int ManaPerAreaVerspell = 7;

	public const int ImpactAccelerationPotency = 260;

	public const int ManaPerFinisher = 11;

	public const int ManaPerScorch = 4;

	public const double ProcChance = 0.5;

	public const double AcceleratedProcChance = 1.0;

	public const double FinisherProcChance = 0.2;

	public const double ProcDuration = 30.0;

	public const double DualcastDuration = 15.0;

	public const double AccelerationDuration = 20.0;

	public const double GrandImpactDuration = 30.0;

	public const double EmboldenDuration = 20.0;

	public const double ThornedFlourishDuration = 30.0;

	public const double PrefulgenceDuration = 30.0;

	public const double EmboldenSelfBonus = 1.05;

	public const int MagickedSwordplayStacks = 3;

	public static readonly IReadOnlyDictionary<string, ActionDef> Actions = new Dictionary<string, ActionDef>
	{
		["Jolt III"] = new ActionDef
		{
			Name = "Jolt III",
			Kind = ActionKind.Gcd,
			Potency = 360,
			CastTime = 2.0
		},
		["Verfire"] = new ActionDef
		{
			Name = "Verfire",
			Kind = ActionKind.Gcd,
			Potency = 380,
			CastTime = 2.0
		},
		["Verstone"] = new ActionDef
		{
			Name = "Verstone",
			Kind = ActionKind.Gcd,
			Potency = 380,
			CastTime = 2.0
		},
		["Verthunder II"] = new ActionDef
		{
			Name = "Verthunder II",
			Kind = ActionKind.Gcd,
			Potency = 140,
			CastTime = 2.0,
			MaxTargets = 8
		},
		["Veraero II"] = new ActionDef
		{
			Name = "Veraero II",
			Kind = ActionKind.Gcd,
			Potency = 140,
			CastTime = 2.0,
			MaxTargets = 8
		},
		["Impact"] = new ActionDef
		{
			Name = "Impact",
			Kind = ActionKind.Gcd,
			Potency = 210,
			CastTime = 5.0,
			MaxTargets = 8
		},
		["Verthunder III"] = new ActionDef
		{
			Name = "Verthunder III",
			Kind = ActionKind.Gcd,
			Potency = 440,
			CastTime = 5.0
		},
		["Veraero III"] = new ActionDef
		{
			Name = "Veraero III",
			Kind = ActionKind.Gcd,
			Potency = 440,
			CastTime = 5.0
		},
		["Grand Impact"] = new ActionDef
		{
			Name = "Grand Impact",
			MaxTargets = 8,
			Falloff = 0.55,
			Kind = ActionKind.Gcd,
			Potency = 600
		},
		["Enchanted Moulinet"] = new ActionDef
		{
			Name = "Enchanted Moulinet",
			Kind = ActionKind.Gcd,
			Potency = 130,
			MaxTargets = 8
		},
		["Enchanted Moulinet Deux"] = new ActionDef
		{
			Name = "Enchanted Moulinet Deux",
			Kind = ActionKind.Gcd,
			Potency = 140,
			ComboFrom = "Enchanted Moulinet",
			ComboPotency = 140,
			MaxTargets = 8
		},
		["Enchanted Moulinet Trois"] = new ActionDef
		{
			Name = "Enchanted Moulinet Trois",
			Kind = ActionKind.Gcd,
			Potency = 150,
			ComboFrom = "Enchanted Moulinet Deux",
			ComboPotency = 150,
			MaxTargets = 8
		},
		["Enchanted Riposte"] = new ActionDef
		{
			Name = "Enchanted Riposte",
			Kind = ActionKind.Gcd,
			Potency = 340,
			BaseRecast = 1.5
		},
		["Enchanted Zwerchhau"] = new ActionDef
		{
			Name = "Enchanted Zwerchhau",
			Kind = ActionKind.Gcd,
			Potency = 380,
			BaseRecast = 1.5,
			ComboFrom = "Enchanted Riposte",
			ComboPotency = 380
		},
		["Enchanted Redoublement"] = new ActionDef
		{
			Name = "Enchanted Redoublement",
			Kind = ActionKind.Gcd,
			Potency = 560,
			BaseRecast = 2.2,
			ComboFrom = "Enchanted Zwerchhau",
			ComboPotency = 560
		},
		["Verflare"] = new ActionDef
		{
			Name = "Verflare",
			MaxTargets = 8,
			Falloff = 0.55,
			Kind = ActionKind.Gcd,
			Potency = 650
		},
		["Verholy"] = new ActionDef
		{
			Name = "Verholy",
			MaxTargets = 8,
			Falloff = 0.55,
			Kind = ActionKind.Gcd,
			Potency = 650
		},
		["Scorch"] = new ActionDef
		{
			Name = "Scorch",
			MaxTargets = 8,
			Falloff = 0.55,
			Kind = ActionKind.Gcd,
			Potency = 750
		},
		["Resolution"] = new ActionDef
		{
			Name = "Resolution",
			MaxTargets = 8,
			Falloff = 0.55,
			Kind = ActionKind.Gcd,
			Potency = 850
		},
		["Fleche"] = new ActionDef
		{
			Name = "Fleche",
			Kind = ActionKind.OffGcd,
			Potency = 480,
			Cooldown = 25.0
		},
		["Contre Sixte"] = new ActionDef
		{
			Name = "Contre Sixte",
			MaxTargets = 8,
			Kind = ActionKind.OffGcd,
			Potency = 420,
			Cooldown = 35.0
		},
		["Corps-a-Corps"] = new ActionDef
		{
			Name = "Corps-a-Corps",
			Kind = ActionKind.OffGcd,
			Potency = 130,
			Cooldown = 35.0,
			MaxCharges = 2
		},
		["Engagement"] = new ActionDef
		{
			Name = "Engagement",
			Kind = ActionKind.OffGcd,
			Potency = 180,
			Cooldown = 35.0,
			MaxCharges = 2
		},
		["Acceleration"] = new ActionDef
		{
			Name = "Acceleration",
			Kind = ActionKind.OffGcd,
			Cooldown = 55.0,
			MaxCharges = 2
		},
		["Manafication"] = new ActionDef
		{
			Name = "Manafication",
			Kind = ActionKind.OffGcd,
			Cooldown = 110.0
		},
		["Embolden"] = new ActionDef
		{
			Name = "Embolden",
			Kind = ActionKind.OffGcd,
			Cooldown = 120.0
		},
		["Vice of Thorns"] = new ActionDef
		{
			Name = "Vice of Thorns",
			MaxTargets = 8,
			Falloff = 0.55,
			Kind = ActionKind.OffGcd,
			Potency = 950
		},
		["Prefulgence"] = new ActionDef
		{
			Name = "Prefulgence",
			MaxTargets = 8,
			Falloff = 0.55,
			Kind = ActionKind.OffGcd,
			Potency = 1200
		},
		["Swiftcast"] = new ActionDef
		{
			Name = "Swiftcast",
			Kind = ActionKind.OffGcd,
			Cooldown = 60.0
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
