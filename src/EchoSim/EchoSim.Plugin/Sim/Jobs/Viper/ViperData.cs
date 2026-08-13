using System.Collections.Generic;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Viper;

public static class ViperData
{
	public const double ViperFalloff = 0.75;

	public const double HuntersInstinctMulti = 1.1;

	public const double BuffDuration = 40.0;

	public const double VenomDuration = 30.0;

	public const double ReawakenDuration = 30.0;

	public const double ReadyToReawakenDuration = 30.0;

	public const int MaxSerpentOfferings = 100;

	public const int ReawakenCost = 50;

	public const int MaxRattlingCoil = 3;

	public const int AnguineTributeStacks = 5;

	public const double GenerationRecast = 1.69;

	public const double OuroborosRecast = 2.54;

	public const double UncoiledFuryRecast = 3.5;

	public const double ReawakenBaseRecast = 2.2;

	public static readonly IReadOnlyDictionary<string, ActionDef> Actions = new Dictionary<string, ActionDef>
	{
		["Steel Maw"] = new ActionDef
		{
			Name = "Steel Maw",
			Kind = ActionKind.Gcd,
			Potency = 140,
			IsComboStarter = true,
			MaxTargets = 8
		},
		["Reaving Maw"] = new ActionDef
		{
			Name = "Reaving Maw",
			Kind = ActionKind.Gcd,
			Potency = 140,
			IsComboStarter = true,
			MaxTargets = 8
		},
		["Hunter's Bite"] = new ActionDef
		{
			Name = "Hunter's Bite",
			Kind = ActionKind.Gcd,
			Potency = 180,
			PreservesCombo = true,
			MaxTargets = 8
		},
		["Swiftskin's Bite"] = new ActionDef
		{
			Name = "Swiftskin's Bite",
			Kind = ActionKind.Gcd,
			Potency = 180,
			PreservesCombo = true,
			MaxTargets = 8
		},
		["Jagged Maw"] = new ActionDef
		{
			Name = "Jagged Maw",
			Kind = ActionKind.Gcd,
			Potency = 220,
			PreservesCombo = true,
			MaxTargets = 8
		},
		["Bloodied Maw"] = new ActionDef
		{
			Name = "Bloodied Maw",
			Kind = ActionKind.Gcd,
			Potency = 220,
			PreservesCombo = true,
			MaxTargets = 8
		},
		["Vicepit"] = new ActionDef
		{
			Name = "Vicepit",
			Kind = ActionKind.Gcd,
			Potency = 250,
			Cooldown = 40.0,
			MaxCharges = 2,
			SharesCooldownWith = new string[1] { "Vicewinder" },
			MaxTargets = 8
		},
		["Hunter's Den"] = new ActionDef
		{
			Name = "Hunter's Den",
			Kind = ActionKind.Gcd,
			Potency = 300,
			PreservesCombo = true,
			MaxTargets = 8
		},
		["Swiftskin's Den"] = new ActionDef
		{
			Name = "Swiftskin's Den",
			Kind = ActionKind.Gcd,
			Potency = 300,
			PreservesCombo = true,
			MaxTargets = 8
		},
		["Steel Fangs"] = new ActionDef
		{
			Name = "Steel Fangs",
			Kind = ActionKind.Gcd,
			Potency = 300,
			IsComboStarter = true
		},
		["Reaving Fangs"] = new ActionDef
		{
			Name = "Reaving Fangs",
			Kind = ActionKind.Gcd,
			Potency = 300,
			IsComboStarter = true
		},
		["Hunter's Sting"] = new ActionDef
		{
			Name = "Hunter's Sting",
			Kind = ActionKind.Gcd,
			Potency = 300,
			PreservesCombo = true
		},
		["Swiftskin's Sting"] = new ActionDef
		{
			Name = "Swiftskin's Sting",
			Kind = ActionKind.Gcd,
			Potency = 300,
			PreservesCombo = true
		},
		["Flanksting Strike"] = new ActionDef
		{
			Name = "Flanksting Strike",
			PositionalBonus = 60,
			Kind = ActionKind.Gcd,
			Potency = 500,
			PreservesCombo = true
		},
		["Hindsting Strike"] = new ActionDef
		{
			Name = "Hindsting Strike",
			PositionalBonus = 60,
			Kind = ActionKind.Gcd,
			Potency = 500,
			PreservesCombo = true
		},
		["Flanksbane Fang"] = new ActionDef
		{
			Name = "Flanksbane Fang",
			PositionalBonus = 60,
			Kind = ActionKind.Gcd,
			Potency = 500,
			PreservesCombo = true
		},
		["Hindsbane Fang"] = new ActionDef
		{
			Name = "Hindsbane Fang",
			PositionalBonus = 60,
			Kind = ActionKind.Gcd,
			Potency = 500,
			PreservesCombo = true
		},
		["Vicewinder"] = new ActionDef
		{
			Name = "Vicewinder",
			Kind = ActionKind.Gcd,
			Potency = 540,
			Cooldown = 40.0,
			MaxCharges = 2,
			PreservesCombo = true
		},
		["Hunter's Coil"] = new ActionDef
		{
			Name = "Hunter's Coil",
			PositionalBonus = 50,
			Kind = ActionKind.Gcd,
			Potency = 680,
			PreservesCombo = true
		},
		["Swiftskin's Coil"] = new ActionDef
		{
			Name = "Swiftskin's Coil",
			PositionalBonus = 50,
			Kind = ActionKind.Gcd,
			Potency = 680,
			PreservesCombo = true
		},
		["Uncoiled Fury"] = new ActionDef
		{
			Name = "Uncoiled Fury",
			MaxTargets = 8,
			Falloff = 0.75,
			Kind = ActionKind.Gcd,
			Potency = 680,
			BaseRecast = 3.5,
			PreservesCombo = true
		},
		["Reawaken"] = new ActionDef
		{
			Name = "Reawaken",
			MaxTargets = 8,
			Falloff = 0.75,
			Kind = ActionKind.Gcd,
			Potency = 750,
			BaseRecast = 2.2,
			PreservesCombo = true
		},
		["First Generation"] = new ActionDef
		{
			Name = "First Generation",
			MaxTargets = 8,
			Falloff = 0.75,
			Kind = ActionKind.Gcd,
			Potency = 680,
			FixedRecast = 1.69,
			PreservesCombo = true
		},
		["Second Generation"] = new ActionDef
		{
			Name = "Second Generation",
			MaxTargets = 8,
			Falloff = 0.75,
			Kind = ActionKind.Gcd,
			Potency = 680,
			FixedRecast = 1.69,
			PreservesCombo = true
		},
		["Third Generation"] = new ActionDef
		{
			Name = "Third Generation",
			MaxTargets = 8,
			Falloff = 0.75,
			Kind = ActionKind.Gcd,
			Potency = 680,
			FixedRecast = 1.69,
			PreservesCombo = true
		},
		["Fourth Generation"] = new ActionDef
		{
			Name = "Fourth Generation",
			MaxTargets = 8,
			Falloff = 0.75,
			Kind = ActionKind.Gcd,
			Potency = 680,
			FixedRecast = 1.69,
			PreservesCombo = true
		},
		["Ouroboros"] = new ActionDef
		{
			Name = "Ouroboros",
			MaxTargets = 8,
			Falloff = 0.75,
			Kind = ActionKind.Gcd,
			Potency = 1150,
			FixedRecast = 2.54,
			PreservesCombo = true
		},
		["Death Rattle"] = new ActionDef
		{
			Name = "Death Rattle",
			Kind = ActionKind.OffGcd,
			Potency = 280,
			Cooldown = 1.0
		},
		["Twinfang Bite"] = new ActionDef
		{
			Name = "Twinfang Bite",
			Kind = ActionKind.OffGcd,
			Potency = 170,
			Cooldown = 1.0
		},
		["Twinblood Bite"] = new ActionDef
		{
			Name = "Twinblood Bite",
			Kind = ActionKind.OffGcd,
			Potency = 170,
			Cooldown = 1.0
		},
		["Uncoiled Twinfang"] = new ActionDef
		{
			Name = "Uncoiled Twinfang",
			MaxTargets = 8,
			Falloff = 0.75,
			Kind = ActionKind.OffGcd,
			Potency = 170,
			Cooldown = 1.0
		},
		["Uncoiled Twinblood"] = new ActionDef
		{
			Name = "Uncoiled Twinblood",
			MaxTargets = 8,
			Falloff = 0.75,
			Kind = ActionKind.OffGcd,
			Potency = 170,
			Cooldown = 1.0
		},
		["First Legacy"] = new ActionDef
		{
			Name = "First Legacy",
			MaxTargets = 8,
			Falloff = 0.75,
			Kind = ActionKind.OffGcd,
			Potency = 320,
			Cooldown = 1.0
		},
		["Second Legacy"] = new ActionDef
		{
			Name = "Second Legacy",
			MaxTargets = 8,
			Falloff = 0.75,
			Kind = ActionKind.OffGcd,
			Potency = 320,
			Cooldown = 1.0
		},
		["Third Legacy"] = new ActionDef
		{
			Name = "Third Legacy",
			MaxTargets = 8,
			Falloff = 0.75,
			Kind = ActionKind.OffGcd,
			Potency = 320,
			Cooldown = 1.0
		},
		["Fourth Legacy"] = new ActionDef
		{
			Name = "Fourth Legacy",
			MaxTargets = 8,
			Falloff = 0.75,
			Kind = ActionKind.OffGcd,
			Potency = 320,
			Cooldown = 1.0
		},
		["Serpent's Ire"] = new ActionDef
		{
			Name = "Serpent's Ire",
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
