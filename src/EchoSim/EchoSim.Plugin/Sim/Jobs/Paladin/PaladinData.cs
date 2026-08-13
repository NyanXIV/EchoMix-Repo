using System.Collections.Generic;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Paladin;

public static class PaladinData
{
	public const double PaladinFalloff = 0.6;

	public const double FightOrFlightMulti = 1.25;

	public const double FightOrFlightDuration = 20.0;

	public const int RequiescatStacks = 4;

	public const double RequiescatDuration = 30.0;

	public const double GrantDuration = 30.0;

	public const int CircleOfScornTickPotency = 30;

	public const int CircleOfScornTicks = 5;

	public const int HolySpiritDivineMight = 500;

	public const int HolyCircleDivineMight = 250;

	public static readonly IReadOnlyDictionary<string, ActionDef> Actions = new Dictionary<string, ActionDef>
	{
		["Total Eclipse"] = new ActionDef
		{
			Name = "Total Eclipse",
			Kind = ActionKind.Gcd,
			Potency = 120,
			IsComboStarter = true,
			MaxTargets = 8
		},
		["Prominence"] = new ActionDef
		{
			Name = "Prominence",
			Kind = ActionKind.Gcd,
			Potency = 100,
			ComboPotency = 220,
			ComboFrom = "Total Eclipse",
			MaxTargets = 8
		},
		["Holy Circle"] = new ActionDef
		{
			Name = "Holy Circle",
			Kind = ActionKind.Gcd,
			Potency = 100,
			MaxTargets = 8
		},
		["Fast Blade"] = new ActionDef
		{
			Name = "Fast Blade",
			Kind = ActionKind.Gcd,
			Potency = 220,
			IsComboStarter = true
		},
		["Riot Blade"] = new ActionDef
		{
			Name = "Riot Blade",
			Kind = ActionKind.Gcd,
			Potency = 170,
			ComboPotency = 330,
			ComboFrom = "Fast Blade"
		},
		["Royal Authority"] = new ActionDef
		{
			Name = "Royal Authority",
			Kind = ActionKind.Gcd,
			Potency = 200,
			ComboPotency = 460,
			ComboFrom = "Riot Blade"
		},
		["Atonement"] = new ActionDef
		{
			Name = "Atonement",
			Kind = ActionKind.Gcd,
			Potency = 460
		},
		["Supplication"] = new ActionDef
		{
			Name = "Supplication",
			Kind = ActionKind.Gcd,
			Potency = 500
		},
		["Sepulchre"] = new ActionDef
		{
			Name = "Sepulchre",
			Kind = ActionKind.Gcd,
			Potency = 540
		},
		["Holy Spirit"] = new ActionDef
		{
			Name = "Holy Spirit",
			Kind = ActionKind.Gcd,
			Potency = 400,
			CastTime = 1.5
		},
		["Goring Blade"] = new ActionDef
		{
			Name = "Goring Blade",
			Kind = ActionKind.Gcd,
			Potency = 700
		},
		["Confiteor"] = new ActionDef
		{
			Name = "Confiteor",
			MaxTargets = 8,
			Falloff = 0.6,
			Kind = ActionKind.Gcd,
			Potency = 500,
			ComboPotency = 920
		},
		["Blade of Faith"] = new ActionDef
		{
			Name = "Blade of Faith",
			MaxTargets = 8,
			Falloff = 0.6,
			Kind = ActionKind.Gcd,
			Potency = 260,
			ComboPotency = 760,
			ComboFrom = "Confiteor"
		},
		["Blade of Truth"] = new ActionDef
		{
			Name = "Blade of Truth",
			MaxTargets = 8,
			Falloff = 0.6,
			Kind = ActionKind.Gcd,
			Potency = 380,
			ComboPotency = 880,
			ComboFrom = "Blade of Faith"
		},
		["Blade of Valor"] = new ActionDef
		{
			Name = "Blade of Valor",
			MaxTargets = 8,
			Falloff = 0.6,
			Kind = ActionKind.Gcd,
			Potency = 500,
			ComboPotency = 920,
			ComboFrom = "Blade of Truth"
		},
		["Fight or Flight"] = new ActionDef
		{
			Name = "Fight or Flight",
			Kind = ActionKind.OffGcd,
			Potency = 0,
			Cooldown = 60.0
		},
		["Imperator"] = new ActionDef
		{
			Name = "Imperator",
			MaxTargets = 8,
			Falloff = 0.6,
			Kind = ActionKind.OffGcd,
			Potency = 580,
			Cooldown = 60.0
		},
		["Blade of Honor"] = new ActionDef
		{
			Name = "Blade of Honor",
			MaxTargets = 8,
			Falloff = 0.6,
			Kind = ActionKind.OffGcd,
			Potency = 1000
		},
		["Circle of Scorn"] = new ActionDef
		{
			Name = "Circle of Scorn",
			MaxTargets = 8,
			Kind = ActionKind.OffGcd,
			Potency = 140,
			Cooldown = 30.0
		},
		["Expiacion"] = new ActionDef
		{
			Name = "Expiacion",
			MaxTargets = 8,
			Falloff = 0.6,
			Kind = ActionKind.OffGcd,
			Potency = 450,
			Cooldown = 30.0
		},
		["Intervene"] = new ActionDef
		{
			Name = "Intervene",
			Kind = ActionKind.OffGcd,
			Potency = 150,
			Cooldown = 30.0,
			MaxCharges = 2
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
