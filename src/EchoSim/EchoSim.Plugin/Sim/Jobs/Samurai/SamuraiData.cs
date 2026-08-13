using System.Collections.Generic;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Samurai;

public static class SamuraiData
{
	public const double SamuraiFalloff = 0.4;

	public const double FugetsuMulti = 1.13;

	public const double FugetsuDuration = 40.0;

	public const double FukaDuration = 40.0;

	public const double MeikyoDuration = 20.0;

	public const double TendoDuration = 30.0;

	public const int MeikyoStacks = 3;

	public const double TsubameDuration = 30.0;

	public const double IkishotenBuffDuration = 30.0;

	public const double HiganbanaDotDuration = 60.0;

	public const int HiganbanaTickPotency = 50;

	public const int HiganbanaTicks = 20;

	public const int MaxKenki = 100;

	public const int MaxMeditation = 3;

	public const int ShintenCost = 25;

	public const int GyotenCost = 10;

	public const int SeneiCost = 25;

	public const int ZanshinCost = 50;

	public static readonly IReadOnlyDictionary<string, ActionDef> Actions = new Dictionary<string, ActionDef>
	{
		["Gyofu"] = new ActionDef
		{
			Name = "Gyofu",
			Kind = ActionKind.Gcd,
			Potency = 240,
			IsComboStarter = true
		},
		["Jinpu"] = new ActionDef
		{
			Name = "Jinpu",
			Kind = ActionKind.Gcd,
			Potency = 140,
			ComboPotency = 300,
			ComboFrom = "Gyofu"
		},
		["Gekko"] = new ActionDef
		{
			Name = "Gekko",
			PositionalBonus = 50,
			Kind = ActionKind.Gcd,
			Potency = 160,
			ComboPotency = 420,
			ComboFrom = "Jinpu"
		},
		["Shifu"] = new ActionDef
		{
			Name = "Shifu",
			Kind = ActionKind.Gcd,
			Potency = 140,
			ComboPotency = 300,
			ComboFrom = "Gyofu"
		},
		["Kasha"] = new ActionDef
		{
			Name = "Kasha",
			PositionalBonus = 50,
			Kind = ActionKind.Gcd,
			Potency = 160,
			ComboPotency = 420,
			ComboFrom = "Shifu"
		},
		["Yukikaze"] = new ActionDef
		{
			Name = "Yukikaze",
			Kind = ActionKind.Gcd,
			Potency = 160,
			ComboPotency = 340,
			ComboFrom = "Gyofu"
		},
		["Higanbana"] = new ActionDef
		{
			Name = "Higanbana",
			Kind = ActionKind.Gcd,
			Potency = 200
		},
		["Midare Setsugekka"] = new ActionDef
		{
			Name = "Midare Setsugekka",
			Kind = ActionKind.Gcd,
			Potency = 680
		},
		["Kaeshi: Setsugekka"] = new ActionDef
		{
			Name = "Kaeshi: Setsugekka",
			Kind = ActionKind.Gcd,
			Potency = 680
		},
		["Tendo Setsugekka"] = new ActionDef
		{
			Name = "Tendo Setsugekka",
			Kind = ActionKind.Gcd,
			Potency = 1100
		},
		["Tendo Kaeshi Setsugekka"] = new ActionDef
		{
			Name = "Tendo Kaeshi Setsugekka",
			Kind = ActionKind.Gcd,
			Potency = 1100
		},
		["Ogi Namikiri"] = new ActionDef
		{
			Name = "Ogi Namikiri",
			Kind = ActionKind.Gcd,
			Potency = 1000,
			MaxTargets = 8,
			Falloff = 0.4
		},
		["Kaeshi: Namikiri"] = new ActionDef
		{
			Name = "Kaeshi: Namikiri",
			Kind = ActionKind.Gcd,
			Potency = 1000,
			MaxTargets = 8,
			Falloff = 0.4
		},
		["Fuko"] = new ActionDef
		{
			Name = "Fuko",
			Kind = ActionKind.Gcd,
			Potency = 100,
			IsComboStarter = true,
			MaxTargets = 8
		},
		["Mangetsu"] = new ActionDef
		{
			Name = "Mangetsu",
			Kind = ActionKind.Gcd,
			Potency = 100,
			ComboPotency = 120,
			ComboFrom = "Fuko",
			MaxTargets = 8
		},
		["Oka"] = new ActionDef
		{
			Name = "Oka",
			Kind = ActionKind.Gcd,
			Potency = 100,
			ComboPotency = 120,
			ComboFrom = "Fuko",
			MaxTargets = 8
		},
		["Tenka Goken"] = new ActionDef
		{
			Name = "Tenka Goken",
			Kind = ActionKind.Gcd,
			Potency = 300,
			MaxTargets = 8
		},
		["Kaeshi: Goken"] = new ActionDef
		{
			Name = "Kaeshi: Goken",
			Kind = ActionKind.Gcd,
			Potency = 300,
			MaxTargets = 8
		},
		["Tendo Goken"] = new ActionDef
		{
			Name = "Tendo Goken",
			Kind = ActionKind.Gcd,
			Potency = 410,
			MaxTargets = 8
		},
		["Tendo Kaeshi Goken"] = new ActionDef
		{
			Name = "Tendo Kaeshi Goken",
			Kind = ActionKind.Gcd,
			Potency = 410,
			MaxTargets = 8
		},
		["Hissatsu: Shinten"] = new ActionDef
		{
			Name = "Hissatsu: Shinten",
			Kind = ActionKind.OffGcd,
			Potency = 250,
			Cooldown = 1.0
		},
		["Hissatsu: Gyoten"] = new ActionDef
		{
			Name = "Hissatsu: Gyoten",
			Kind = ActionKind.OffGcd,
			Potency = 100,
			Cooldown = 5.0
		},
		["Hissatsu: Kyuten"] = new ActionDef
		{
			Name = "Hissatsu: Kyuten",
			Kind = ActionKind.OffGcd,
			Potency = 100,
			Cooldown = 1.0,
			SharesCooldownWith = new string[1] { "Hissatsu: Shinten" },
			MaxTargets = 8
		},
		["Hissatsu: Senei"] = new ActionDef
		{
			Name = "Hissatsu: Senei",
			Kind = ActionKind.OffGcd,
			Potency = 800,
			Cooldown = 60.0
		},
		["Hissatsu: Guren"] = new ActionDef
		{
			Name = "Hissatsu: Guren",
			Kind = ActionKind.OffGcd,
			Potency = 400,
			Cooldown = 60.0,
			SharesCooldownWith = new string[1] { "Hissatsu: Senei" },
			MaxTargets = 8
		},
		["Shoha"] = new ActionDef
		{
			Name = "Shoha",
			Kind = ActionKind.OffGcd,
			Potency = 640,
			Cooldown = 15.0,
			MaxTargets = 8,
			Falloff = 0.4
		},
		["Zanshin"] = new ActionDef
		{
			Name = "Zanshin",
			Kind = ActionKind.OffGcd,
			Potency = 940,
			Cooldown = 1.0,
			MaxTargets = 8,
			Falloff = 0.4
		},
		["Meikyo Shisui"] = new ActionDef
		{
			Name = "Meikyo Shisui",
			Kind = ActionKind.OffGcd,
			Cooldown = 55.0,
			MaxCharges = 2
		},
		["Ikishoten"] = new ActionDef
		{
			Name = "Ikishoten",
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
