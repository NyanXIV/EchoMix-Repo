using System.Collections.Generic;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Monk;

public static class MonkData
{
	public const double RiddleOfFireMulti = 1.15;

	public const double BrotherhoodMulti = 1.05;

	public const double RiddleOfFireDuration = 20.0;

	public const double RiddleOfWindDuration = 15.0;

	public const double BrotherhoodDuration = 20.0;

	public const double PerfectBalanceDuration = 20.0;

	public const double FormDuration = 30.0;

	public const int ChakraCost = 5;

	public const double MonkFalloff = 0.35;

	public const int HastePercent = 20;

	public const double SixSidedStarRecast = 4.0;

	public static readonly IReadOnlyDictionary<string, ActionDef> Actions = new Dictionary<string, ActionDef>
	{
		["Leaping Opo"] = new ActionDef
		{
			Name = "Leaping Opo",
			Kind = ActionKind.Gcd,
			Potency = 260,
			ComboPotency = 460
		},
		["Dragon Kick"] = new ActionDef
		{
			Name = "Dragon Kick",
			Kind = ActionKind.Gcd,
			Potency = 320
		},
		["Rising Raptor"] = new ActionDef
		{
			Name = "Rising Raptor",
			Kind = ActionKind.Gcd,
			Potency = 340,
			ComboPotency = 540
		},
		["Twin Snakes"] = new ActionDef
		{
			Name = "Twin Snakes",
			Kind = ActionKind.Gcd,
			Potency = 420
		},
		["Pouncing Coeurl"] = new ActionDef
		{
			Name = "Pouncing Coeurl",
			PositionalBonus = 60,
			Kind = ActionKind.Gcd,
			Potency = 370,
			ComboPotency = 520
		},
		["Demolish"] = new ActionDef
		{
			Name = "Demolish",
			PositionalBonus = 60,
			Kind = ActionKind.Gcd,
			Potency = 420
		},
		["Elixir Burst"] = new ActionDef
		{
			Name = "Elixir Burst",
			Kind = ActionKind.Gcd,
			Potency = 900,
			MaxTargets = 8,
			Falloff = 0.35
		},
		["Rising Phoenix"] = new ActionDef
		{
			Name = "Rising Phoenix",
			Kind = ActionKind.Gcd,
			Potency = 900,
			MaxTargets = 8,
			Falloff = 0.35
		},
		["Celestial Revolution"] = new ActionDef
		{
			Name = "Celestial Revolution",
			Kind = ActionKind.Gcd,
			Potency = 600
		},
		["Phantom Rush"] = new ActionDef
		{
			Name = "Phantom Rush",
			Kind = ActionKind.Gcd,
			Potency = 1500,
			MaxTargets = 8,
			Falloff = 0.35
		},
		["Wind's Reply"] = new ActionDef
		{
			Name = "Wind's Reply",
			Kind = ActionKind.Gcd,
			Potency = 1040,
			MaxTargets = 8,
			Falloff = 0.35
		},
		["Fire's Reply"] = new ActionDef
		{
			Name = "Fire's Reply",
			Kind = ActionKind.Gcd,
			Potency = 1400,
			MaxTargets = 8,
			Falloff = 0.35
		},
		["Shadow of the Destroyer"] = new ActionDef
		{
			Name = "Shadow of the Destroyer",
			Kind = ActionKind.Gcd,
			Potency = 120,
			MaxTargets = 8
		},
		["Four-point Fury"] = new ActionDef
		{
			Name = "Four-point Fury",
			Kind = ActionKind.Gcd,
			Potency = 140,
			MaxTargets = 8
		},
		["Rockbreaker"] = new ActionDef
		{
			Name = "Rockbreaker",
			Kind = ActionKind.Gcd,
			Potency = 150,
			MaxTargets = 8
		},
		["Enlightenment"] = new ActionDef
		{
			Name = "Enlightenment",
			Kind = ActionKind.OffGcd,
			Potency = 160,
			Cooldown = 1.0,
			SharesCooldownWith = new string[1] { "The Forbidden Chakra" },
			MaxTargets = 8
		},
		["Six-sided Star"] = new ActionDef
		{
			Name = "Six-sided Star",
			Kind = ActionKind.Gcd,
			Potency = 780,
			BaseRecast = 4.0
		},
		["The Forbidden Chakra"] = new ActionDef
		{
			Name = "The Forbidden Chakra",
			Kind = ActionKind.OffGcd,
			Potency = 400,
			Cooldown = 1.0
		},
		["Perfect Balance"] = new ActionDef
		{
			Name = "Perfect Balance",
			Kind = ActionKind.OffGcd,
			Cooldown = 40.0,
			MaxCharges = 2
		},
		["Riddle of Fire"] = new ActionDef
		{
			Name = "Riddle of Fire",
			Kind = ActionKind.OffGcd,
			Cooldown = 60.0
		},
		["Riddle of Wind"] = new ActionDef
		{
			Name = "Riddle of Wind",
			Kind = ActionKind.OffGcd,
			Cooldown = 90.0
		},
		["Brotherhood"] = new ActionDef
		{
			Name = "Brotherhood",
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
