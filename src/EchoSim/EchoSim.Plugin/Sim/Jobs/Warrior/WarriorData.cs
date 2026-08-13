using System.Collections.Generic;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Warrior;

public static class WarriorData
{
	public const double WarriorFalloff = 0.5;

	public const int MaxBeastGauge = 100;

	public const int FellCleaveCost = 50;

	public const int InfuriateGauge = 50;

	public const int MaimGauge = 10;

	public const int StormsPathGauge = 20;

	public const int StormsEyeGauge = 10;

	public const int MythrilTempestGauge = 20;

	public const double SurgingTempestMulti = 1.1;

	public const double SurgingTempestDuration = 30.0;

	public const double SurgingTempestMax = 60.0;

	public const double InnerReleaseTempestExtension = 10.0;

	public const int InnerReleaseStacks = 3;

	public const double InnerReleaseDuration = 15.0;

	public const int WrathfulStacks = 3;

	public const double InfuriateReduction = 5.0;

	public static readonly IReadOnlyDictionary<string, ActionDef> Actions = new Dictionary<string, ActionDef>
	{
		["Overpower"] = new ActionDef
		{
			Name = "Overpower",
			Kind = ActionKind.Gcd,
			Potency = 110,
			IsComboStarter = true,
			MaxTargets = 8
		},
		["Mythril Tempest"] = new ActionDef
		{
			Name = "Mythril Tempest",
			Kind = ActionKind.Gcd,
			Potency = 100,
			ComboPotency = 140,
			ComboFrom = "Overpower",
			MaxTargets = 8
		},
		["Decimate"] = new ActionDef
		{
			Name = "Decimate",
			Kind = ActionKind.Gcd,
			Potency = 180,
			MaxTargets = 8
		},
		["Chaotic Cyclone"] = new ActionDef
		{
			Name = "Chaotic Cyclone",
			Kind = ActionKind.Gcd,
			Potency = 200,
			MaxTargets = 8
		},
		["Tomahawk"] = new ActionDef
		{
			Name = "Tomahawk",
			Kind = ActionKind.Gcd,
			Potency = 150
		},
		["Heavy Swing"] = new ActionDef
		{
			Name = "Heavy Swing",
			Kind = ActionKind.Gcd,
			Potency = 240,
			IsComboStarter = true
		},
		["Maim"] = new ActionDef
		{
			Name = "Maim",
			Kind = ActionKind.Gcd,
			Potency = 190,
			ComboPotency = 340,
			ComboFrom = "Heavy Swing"
		},
		["Storm's Path"] = new ActionDef
		{
			Name = "Storm's Path",
			Kind = ActionKind.Gcd,
			Potency = 220,
			ComboPotency = 500,
			ComboFrom = "Maim"
		},
		["Storm's Eye"] = new ActionDef
		{
			Name = "Storm's Eye",
			Kind = ActionKind.Gcd,
			Potency = 220,
			ComboPotency = 500,
			ComboFrom = "Maim"
		},
		["Fell Cleave"] = new ActionDef
		{
			Name = "Fell Cleave",
			Kind = ActionKind.Gcd,
			Potency = 580
		},
		["Inner Chaos"] = new ActionDef
		{
			Name = "Inner Chaos",
			Kind = ActionKind.Gcd,
			Potency = 700
		},
		["Primal Rend"] = new ActionDef
		{
			Name = "Primal Rend",
			MaxTargets = 8,
			Falloff = 0.5,
			Kind = ActionKind.Gcd,
			Potency = 720
		},
		["Primal Ruination"] = new ActionDef
		{
			Name = "Primal Ruination",
			MaxTargets = 8,
			Falloff = 0.5,
			Kind = ActionKind.Gcd,
			Potency = 800
		},
		["Inner Release"] = new ActionDef
		{
			Name = "Inner Release",
			Kind = ActionKind.OffGcd,
			Potency = 0,
			Cooldown = 60.0
		},
		["Primal Wrath"] = new ActionDef
		{
			Name = "Primal Wrath",
			MaxTargets = 8,
			Falloff = 0.5,
			Kind = ActionKind.OffGcd,
			Potency = 700
		},
		["Infuriate"] = new ActionDef
		{
			Name = "Infuriate",
			Kind = ActionKind.OffGcd,
			Potency = 0,
			Cooldown = 60.0,
			MaxCharges = 2
		},
		["Upheaval"] = new ActionDef
		{
			Name = "Upheaval",
			Kind = ActionKind.OffGcd,
			Potency = 420,
			Cooldown = 30.0
		},
		["Orogeny"] = new ActionDef
		{
			Name = "Orogeny",
			Kind = ActionKind.OffGcd,
			Potency = 150,
			SharesCooldownWith = new string[1] { "Upheaval" },
			MaxTargets = 8
		},
		["Onslaught"] = new ActionDef
		{
			Name = "Onslaught",
			Kind = ActionKind.OffGcd,
			Potency = 150,
			Cooldown = 30.0,
			MaxCharges = 3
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
