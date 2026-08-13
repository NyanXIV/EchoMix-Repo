using System.Collections.Generic;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Dragoon;

public static class DragoonData
{
	public const double PowerSurgeMulti = 1.1;

	public const double LanceChargeMulti = 1.1;

	public const double BattleLitanyCritBonus = 0.1;

	public const double DragoonFalloff = 0.5;

	public const double StarcrossFalloff = 0.4;

	public const double ChaoticSpringDotPotency = 360.0;

	public const double LifeOfTheDragonMulti = 1.15;

	public const double PowerSurgeDuration = 30.0;

	public const double LanceChargeDuration = 20.0;

	public const double BattleLitanyDuration = 20.0;

	public const double LifeOfTheDragonDuration = 20.0;

	public const double DraconianFireDuration = 30.0;

	public const double ChaoticSpringDotDuration = 24.0;

	public const int FocusCost = 2;

	public const int MaxFocus = 2;

	public static readonly IReadOnlyDictionary<string, ActionDef> Actions = new Dictionary<string, ActionDef>
	{
		["Piercing Talon"] = new ActionDef
		{
			Name = "Piercing Talon",
			Kind = ActionKind.Gcd,
			Potency = 200,
			ComboPotency = 350
		},
		["Elusive Jump"] = new ActionDef
		{
			Name = "Elusive Jump",
			Kind = ActionKind.OffGcd,
			Potency = 0,
			Cooldown = 30.0
		},
		["True Thrust"] = new ActionDef
		{
			Name = "True Thrust",
			Kind = ActionKind.Gcd,
			Potency = 230,
			IsComboStarter = true
		},
		["Raiden Thrust"] = new ActionDef
		{
			Name = "Raiden Thrust",
			Kind = ActionKind.Gcd,
			Potency = 320,
			IsComboStarter = true
		},
		["Lance Barrage"] = new ActionDef
		{
			Name = "Lance Barrage",
			Kind = ActionKind.Gcd,
			Potency = 130,
			ComboPotency = 340,
			ComboFrom = "Raiden Thrust"
		},
		["Heavens' Thrust"] = new ActionDef
		{
			Name = "Heavens' Thrust",
			Kind = ActionKind.Gcd,
			Potency = 160,
			ComboPotency = 460,
			ComboFrom = "Lance Barrage"
		},
		["Fang and Claw"] = new ActionDef
		{
			Name = "Fang and Claw",
			PositionalBonus = 40,
			Kind = ActionKind.Gcd,
			Potency = 180,
			ComboPotency = 340,
			ComboFrom = "Heavens' Thrust"
		},
		["Spiral Blow"] = new ActionDef
		{
			Name = "Spiral Blow",
			Kind = ActionKind.Gcd,
			Potency = 140,
			ComboPotency = 300,
			ComboFrom = "Raiden Thrust"
		},
		["Chaotic Spring"] = new ActionDef
		{
			Name = "Chaotic Spring",
			PositionalBonus = 40,
			Kind = ActionKind.Gcd,
			Potency = 180,
			ComboPotency = 340,
			ComboFrom = "Spiral Blow"
		},
		["Wheeling Thrust"] = new ActionDef
		{
			Name = "Wheeling Thrust",
			PositionalBonus = 40,
			Kind = ActionKind.Gcd,
			Potency = 180,
			ComboPotency = 340,
			ComboFrom = "Chaotic Spring"
		},
		["Drakesbane"] = new ActionDef
		{
			Name = "Drakesbane",
			Kind = ActionKind.Gcd,
			Potency = 460,
			PreservesCombo = false
		},
		["Doom Spike"] = new ActionDef
		{
			Name = "Doom Spike",
			Kind = ActionKind.Gcd,
			Potency = 110,
			IsComboStarter = true,
			MaxTargets = 8
		},
		["Draconian Fury"] = new ActionDef
		{
			Name = "Draconian Fury",
			Kind = ActionKind.Gcd,
			Potency = 130,
			IsComboStarter = true,
			MaxTargets = 8
		},
		["Sonic Thrust"] = new ActionDef
		{
			Name = "Sonic Thrust",
			Kind = ActionKind.Gcd,
			Potency = 100,
			ComboPotency = 120,
			ComboFrom = "Draconian Fury",
			MaxTargets = 8
		},
		["Coerthan Torment"] = new ActionDef
		{
			Name = "Coerthan Torment",
			Kind = ActionKind.Gcd,
			Potency = 100,
			ComboPotency = 150,
			ComboFrom = "Sonic Thrust",
			MaxTargets = 8
		},
		["Nastrond"] = new ActionDef
		{
			Name = "Nastrond",
			Kind = ActionKind.OffGcd,
			Potency = 720,
			Cooldown = 2.0,
			MaxTargets = 8,
			Falloff = 0.5
		},
		["High Jump"] = new ActionDef
		{
			Name = "High Jump",
			Kind = ActionKind.OffGcd,
			Potency = 400,
			Cooldown = 30.0
		},
		["Mirage Dive"] = new ActionDef
		{
			Name = "Mirage Dive",
			Kind = ActionKind.OffGcd,
			Potency = 380,
			Cooldown = 1.0
		},
		["Dragonfire Dive"] = new ActionDef
		{
			Name = "Dragonfire Dive",
			Kind = ActionKind.OffGcd,
			Potency = 500,
			Cooldown = 120.0,
			MaxTargets = 8,
			Falloff = 0.5
		},
		["Geirskogul"] = new ActionDef
		{
			Name = "Geirskogul",
			Kind = ActionKind.OffGcd,
			Potency = 280,
			Cooldown = 60.0,
			MaxTargets = 8,
			Falloff = 0.5
		},
		["Stardiver"] = new ActionDef
		{
			Name = "Stardiver",
			Kind = ActionKind.OffGcd,
			Potency = 840,
			Cooldown = 30.0,
			MaxTargets = 8,
			Falloff = 0.4
		},
		["Starcross"] = new ActionDef
		{
			Name = "Starcross",
			Kind = ActionKind.OffGcd,
			Potency = 1000,
			Cooldown = 1.0,
			MaxTargets = 8,
			Falloff = 0.4
		},
		["Rise of the Dragon"] = new ActionDef
		{
			Name = "Rise of the Dragon",
			Kind = ActionKind.OffGcd,
			Potency = 550,
			Cooldown = 1.0,
			MaxTargets = 8,
			Falloff = 0.5
		},
		["Wyrmwind Thrust"] = new ActionDef
		{
			Name = "Wyrmwind Thrust",
			Kind = ActionKind.OffGcd,
			Potency = 440,
			Cooldown = 10.0,
			MaxTargets = 8,
			Falloff = 0.5
		},
		["Life Surge"] = new ActionDef
		{
			Name = "Life Surge",
			Kind = ActionKind.OffGcd,
			Cooldown = 40.0,
			MaxCharges = 2
		},
		["Lance Charge"] = new ActionDef
		{
			Name = "Lance Charge",
			Kind = ActionKind.OffGcd,
			Cooldown = 60.0
		},
		["Battle Litany"] = new ActionDef
		{
			Name = "Battle Litany",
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
}
