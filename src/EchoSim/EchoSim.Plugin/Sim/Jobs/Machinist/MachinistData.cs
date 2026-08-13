using System.Collections.Generic;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Machinist;

public static class MachinistData
{
	public const double MachinistFalloff = 0.25;

	public const double CheckFalloff = 0.3;

	public const double BioblasterDotPotency = 250.0;

	public const int MaxHeat = 100;

	public const int MaxBattery = 100;

	public const int HyperchargeHeatCost = 50;

	public const int QueenMinimumBattery = 50;

	public const int QueenHoldBattery = 90;

	public const int HeatPerComboStep = 5;

	public const int BatteryPerCombo = 10;

	public const int BatteryPerTool = 20;

	public const int OverheatedStacks = 5;

	public const double OverheatedDuration = 10.0;

	public const int OverheatedPotencyBonus = 20;

	public static readonly HashSet<string> SingleTargetWeaponskills = new HashSet<string> { "Heated Split Shot", "Heated Slug Shot", "Heated Clean Shot", "Drill", "Air Anchor", "Blazing Shot" };

	public const int WildfirePerWeaponskill = 240;

	public const int WildfireMaxStacks = 6;

	public const double WildfireDuration = 10.0;

	public const double QueenPotencyPerBattery = 26.6;

	public const double PetPotencyMultiplier = 0.92;

	public const double QueenDuration = 12.0;

	public const double ReassembleDuration = 5.0;

	public const double BarrelStabilizerDuration = 30.0;

	public const double ExcavatorReadyDuration = 30.0;

	public const double BlazingShotRecastReduction = 15.0;

	public static readonly IReadOnlyDictionary<string, ActionDef> Actions = new Dictionary<string, ActionDef>
	{
		["Scattergun"] = new ActionDef
		{
			Name = "Scattergun",
			Kind = ActionKind.Gcd,
			Potency = 130,
			MaxTargets = 8
		},
		["Auto Crossbow"] = new ActionDef
		{
			Name = "Auto Crossbow",
			BaseRecast = 1.5,
			Kind = ActionKind.Gcd,
			Potency = 180,
			MaxTargets = 8
		},
		["Bioblaster"] = new ActionDef
		{
			Name = "Bioblaster",
			Kind = ActionKind.Gcd,
			Potency = 50,
			Cooldown = 20.0,
			MaxCharges = 2,
			SharesCooldownWith = new string[1] { "Drill" },
			MaxTargets = 8
		},
		["Heated Split Shot"] = new ActionDef
		{
			Name = "Heated Split Shot",
			Kind = ActionKind.Gcd,
			Potency = 220,
			IsComboStarter = true
		},
		["Heated Slug Shot"] = new ActionDef
		{
			Name = "Heated Slug Shot",
			Kind = ActionKind.Gcd,
			Potency = 140,
			ComboPotency = 320,
			ComboFrom = "Heated Split Shot"
		},
		["Heated Clean Shot"] = new ActionDef
		{
			Name = "Heated Clean Shot",
			Kind = ActionKind.Gcd,
			Potency = 160,
			ComboPotency = 420,
			ComboFrom = "Heated Slug Shot"
		},
		["Drill"] = new ActionDef
		{
			Name = "Drill",
			Kind = ActionKind.Gcd,
			Potency = 660,
			Cooldown = 20.0,
			MaxCharges = 2,
			PreservesCombo = true
		},
		["Air Anchor"] = new ActionDef
		{
			Name = "Air Anchor",
			Kind = ActionKind.Gcd,
			Potency = 660,
			Cooldown = 40.0,
			PreservesCombo = true
		},
		["Chain Saw"] = new ActionDef
		{
			Name = "Chain Saw",
			MaxTargets = 8,
			Falloff = 0.25,
			Kind = ActionKind.Gcd,
			Potency = 660,
			Cooldown = 60.0,
			PreservesCombo = true
		},
		["Excavator"] = new ActionDef
		{
			Name = "Excavator",
			MaxTargets = 8,
			Falloff = 0.25,
			Kind = ActionKind.Gcd,
			Potency = 660,
			PreservesCombo = true
		},
		["Full Metal Field"] = new ActionDef
		{
			Name = "Full Metal Field",
			MaxTargets = 8,
			Falloff = 0.25,
			Kind = ActionKind.Gcd,
			Potency = 900,
			PreservesCombo = true
		},
		["Blazing Shot"] = new ActionDef
		{
			Name = "Blazing Shot",
			Kind = ActionKind.Gcd,
			Potency = 240,
			BaseRecast = 1.5,
			PreservesCombo = true
		},
		["Double Check"] = new ActionDef
		{
			Name = "Double Check",
			MaxTargets = 8,
			Falloff = 0.3,
			Kind = ActionKind.OffGcd,
			Potency = 180,
			Cooldown = 30.0,
			MaxCharges = 3
		},
		["Checkmate"] = new ActionDef
		{
			Name = "Checkmate",
			MaxTargets = 8,
			Falloff = 0.3,
			Kind = ActionKind.OffGcd,
			Potency = 180,
			Cooldown = 30.0,
			MaxCharges = 3
		},
		["Hypercharge"] = new ActionDef
		{
			Name = "Hypercharge",
			Kind = ActionKind.OffGcd,
			Cooldown = 10.0
		},
		["Barrel Stabilizer"] = new ActionDef
		{
			Name = "Barrel Stabilizer",
			Kind = ActionKind.OffGcd,
			Cooldown = 120.0
		},
		["Reassemble"] = new ActionDef
		{
			Name = "Reassemble",
			Kind = ActionKind.OffGcd,
			Cooldown = 55.0,
			MaxCharges = 2
		},
		["Wildfire"] = new ActionDef
		{
			Name = "Wildfire",
			Kind = ActionKind.OffGcd,
			Cooldown = 120.0
		},
		["Automaton Queen"] = new ActionDef
		{
			Name = "Automaton Queen",
			Kind = ActionKind.OffGcd,
			Cooldown = 6.0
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
