using System.Collections.Generic;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Reaper;

public static class ReaperData
{
	public const double ReaperFalloff = 0.2;

	public const double GluttonyFalloff = 0.25;

	public const int ReapingBasePotency = 580;

	public const double DeathsDesignMulti = 1.1;

	public const double DeathsDesignDuration = 30.0;

	public const double ArcaneCircleMulti = 1.03;

	public const double ArcaneCircleDuration = 20.0;

	public const double EnshroudDuration = 30.0;

	public const double BuffDuration = 30.0;

	public const int LemureShroudStacks = 5;

	public const int LemuresSliceCost = 2;

	public const int MaxSoul = 100;

	public const int MaxShroud = 100;

	public const int SoulSpenderCost = 50;

	public const int EnshroudShroudCost = 50;

	public static readonly IReadOnlyDictionary<string, ActionDef> Actions = new Dictionary<string, ActionDef>
	{
		["Slice"] = new ActionDef
		{
			Name = "Slice",
			Kind = ActionKind.Gcd,
			Potency = 420,
			IsComboStarter = true
		},
		["Waxing Slice"] = new ActionDef
		{
			Name = "Waxing Slice",
			Kind = ActionKind.Gcd,
			Potency = 260,
			ComboPotency = 500,
			ComboFrom = "Slice"
		},
		["Infernal Slice"] = new ActionDef
		{
			Name = "Infernal Slice",
			Kind = ActionKind.Gcd,
			Potency = 280,
			ComboPotency = 600,
			ComboFrom = "Waxing Slice"
		},
		["Shadow of Death"] = new ActionDef
		{
			Name = "Shadow of Death",
			Kind = ActionKind.Gcd,
			Potency = 300,
			PreservesCombo = true
		},
		["Soul Slice"] = new ActionDef
		{
			Name = "Soul Slice",
			Kind = ActionKind.Gcd,
			Potency = 520,
			Cooldown = 30.0,
			MaxCharges = 2,
			PreservesCombo = true
		},
		["Spinning Scythe"] = new ActionDef
		{
			Name = "Spinning Scythe",
			Kind = ActionKind.Gcd,
			Potency = 140,
			IsComboStarter = true,
			MaxTargets = 8
		},
		["Nightmare Scythe"] = new ActionDef
		{
			Name = "Nightmare Scythe",
			Kind = ActionKind.Gcd,
			Potency = 120,
			ComboPotency = 180,
			ComboFrom = "Spinning Scythe",
			MaxTargets = 8
		},
		["Whorl of Death"] = new ActionDef
		{
			Name = "Whorl of Death",
			Kind = ActionKind.Gcd,
			Potency = 100,
			MaxTargets = 8
		},
		["Soul Scythe"] = new ActionDef
		{
			Name = "Soul Scythe",
			Kind = ActionKind.Gcd,
			Potency = 180,
			Cooldown = 30.0,
			MaxCharges = 2,
			SharesCooldownWith = new string[1] { "Soul Slice" },
			MaxTargets = 8
		},
		["Guillotine"] = new ActionDef
		{
			Name = "Guillotine",
			Kind = ActionKind.Gcd,
			Potency = 200,
			PreservesCombo = true,
			MaxTargets = 8
		},
		["Executioner's Guillotine"] = new ActionDef
		{
			Name = "Executioner's Guillotine",
			Kind = ActionKind.Gcd,
			Potency = 260,
			PreservesCombo = true,
			MaxTargets = 8
		},
		["Grim Reaping"] = new ActionDef
		{
			Name = "Grim Reaping",
			Kind = ActionKind.Gcd,
			Potency = 220,
			PreservesCombo = true,
			MaxTargets = 8
		},
		["Lemure's Scythe"] = new ActionDef
		{
			Name = "Lemure's Scythe",
			Kind = ActionKind.OffGcd,
			Potency = 100,
			Cooldown = 1.0,
			SharesCooldownWith = new string[1] { "Lemure's Slice" },
			MaxTargets = 8
		},
		["Gibbet"] = new ActionDef
		{
			Name = "Gibbet",
			PositionalBonus = 60,
			Kind = ActionKind.Gcd,
			Potency = 620,
			PreservesCombo = true
		},
		["Gallows"] = new ActionDef
		{
			Name = "Gallows",
			PositionalBonus = 60,
			Kind = ActionKind.Gcd,
			Potency = 620,
			PreservesCombo = true
		},
		["Executioner's Gibbet"] = new ActionDef
		{
			Name = "Executioner's Gibbet",
			PositionalBonus = 60,
			Kind = ActionKind.Gcd,
			Potency = 820,
			PreservesCombo = true
		},
		["Executioner's Gallows"] = new ActionDef
		{
			Name = "Executioner's Gallows",
			PositionalBonus = 60,
			Kind = ActionKind.Gcd,
			Potency = 820,
			PreservesCombo = true
		},
		["Plentiful Harvest"] = new ActionDef
		{
			Name = "Plentiful Harvest",
			MaxTargets = 8,
			Falloff = 0.2,
			Kind = ActionKind.Gcd,
			Potency = 1000,
			PreservesCombo = true
		},
		["Void Reaping"] = new ActionDef
		{
			Name = "Void Reaping",
			Kind = ActionKind.Gcd,
			Potency = 640,
			BaseRecast = 1.5,
			PreservesCombo = true
		},
		["Cross Reaping"] = new ActionDef
		{
			Name = "Cross Reaping",
			Kind = ActionKind.Gcd,
			Potency = 640,
			BaseRecast = 1.5,
			PreservesCombo = true
		},
		["Communio"] = new ActionDef
		{
			Name = "Communio",
			MaxTargets = 8,
			Falloff = 0.2,
			Kind = ActionKind.Gcd,
			Potency = 1100,
			PreservesCombo = true
		},
		["Perfectio"] = new ActionDef
		{
			Name = "Perfectio",
			MaxTargets = 8,
			Falloff = 0.2,
			Kind = ActionKind.Gcd,
			Potency = 1300,
			PreservesCombo = true
		},
		["Unveiled Gibbet"] = new ActionDef
		{
			Name = "Unveiled Gibbet",
			Kind = ActionKind.OffGcd,
			Potency = 440,
			Cooldown = 1.0
		},
		["Unveiled Gallows"] = new ActionDef
		{
			Name = "Unveiled Gallows",
			Kind = ActionKind.OffGcd,
			Potency = 440,
			Cooldown = 1.0
		},
		["Grim Swathe"] = new ActionDef
		{
			Name = "Grim Swathe",
			Kind = ActionKind.OffGcd,
			Potency = 140,
			Cooldown = 1.0,
			MaxTargets = 8
		},
		["Gluttony"] = new ActionDef
		{
			Name = "Gluttony",
			MaxTargets = 8,
			Falloff = 0.25,
			Kind = ActionKind.OffGcd,
			Potency = 560,
			Cooldown = 60.0
		},
		["Enshroud"] = new ActionDef
		{
			Name = "Enshroud",
			Kind = ActionKind.OffGcd,
			Cooldown = 5.0
		},
		["Lemure's Slice"] = new ActionDef
		{
			Name = "Lemure's Slice",
			Kind = ActionKind.OffGcd,
			Potency = 280,
			Cooldown = 1.0
		},
		["Sacrificium"] = new ActionDef
		{
			Name = "Sacrificium",
			MaxTargets = 8,
			Falloff = 0.2,
			Kind = ActionKind.OffGcd,
			Potency = 700,
			Cooldown = 1.0
		},
		["Arcane Circle"] = new ActionDef
		{
			Name = "Arcane Circle",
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
