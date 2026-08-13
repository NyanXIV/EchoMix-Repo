using System.Collections.Generic;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.DarkKnight;

public static class DarkKnightData
{
	public const double DarkKnightFalloff = 0.25;

	public const int MaxMp = 10000;

	public const int EdgeOfShadowCost = 3000;

	public const int SyphonStrikeMp = 600;

	public const int StalwartSoulMp = 600;

	public const int CarveAndSpitMp = 600;

	public const int BloodWeaponMp = 600;

	public const int DeliriumComboMp = 200;

	public const double MpPerSecond = 66.66666666666667;

	public const int MaxBlood = 100;

	public const int BloodspillerCost = 50;

	public const int SouleaterBlood = 20;

	public const int BloodWeaponBlood = 10;

	public const double DarksideMulti = 1.1;

	public const double DarksideDuration = 30.0;

	public const double DarksideMax = 60.0;

	public const int DeliriumStacks = 3;

	public const double DeliriumDuration = 15.0;

	public const int SaltedEarthTickPotency = 50;

	public const int SaltedEarthTicks = 5;

	public const double SaltedEarthDuration = 15.0;

	public static readonly (string Source, int Potency)[] SimulacrumAttacks = new(string, int)[5]
	{
		("Living Shadow: Abyssal Drain", 420),
		("Living Shadow: Shadowbringer", 570),
		("Living Shadow: Edge of Shadow", 420),
		("Living Shadow: Bloodspiller", 420),
		("Living Shadow: Disesteem", 620)
	};

	public static readonly IReadOnlyDictionary<string, ActionDef> Actions = new Dictionary<string, ActionDef>
	{
		["Unleash"] = new ActionDef
		{
			Name = "Unleash",
			Kind = ActionKind.Gcd,
			Potency = 120,
			IsComboStarter = true,
			MaxTargets = 8
		},
		["Stalwart Soul"] = new ActionDef
		{
			Name = "Stalwart Soul",
			Kind = ActionKind.Gcd,
			Potency = 120,
			ComboPotency = 160,
			ComboFrom = "Unleash",
			MaxTargets = 8
		},
		["Quietus"] = new ActionDef
		{
			Name = "Quietus",
			Kind = ActionKind.Gcd,
			Potency = 240,
			MaxTargets = 8
		},
		["Impalement"] = new ActionDef
		{
			Name = "Impalement",
			Kind = ActionKind.Gcd,
			Potency = 300,
			MaxTargets = 8
		},
		["Flood of Shadow"] = new ActionDef
		{
			Name = "Flood of Shadow",
			Kind = ActionKind.OffGcd,
			Potency = 160,
			MaxTargets = 8
		},
		["Unmend"] = new ActionDef
		{
			Name = "Unmend",
			Kind = ActionKind.Gcd,
			Potency = 150
		},
		["Hard Slash"] = new ActionDef
		{
			Name = "Hard Slash",
			Kind = ActionKind.Gcd,
			Potency = 300,
			IsComboStarter = true
		},
		["Syphon Strike"] = new ActionDef
		{
			Name = "Syphon Strike",
			Kind = ActionKind.Gcd,
			Potency = 240,
			ComboPotency = 380,
			ComboFrom = "Hard Slash"
		},
		["Souleater"] = new ActionDef
		{
			Name = "Souleater",
			Kind = ActionKind.Gcd,
			Potency = 260,
			ComboPotency = 480,
			ComboFrom = "Syphon Strike"
		},
		["Bloodspiller"] = new ActionDef
		{
			Name = "Bloodspiller",
			Kind = ActionKind.Gcd,
			Potency = 600
		},
		["Scarlet Delirium"] = new ActionDef
		{
			Name = "Scarlet Delirium",
			Kind = ActionKind.Gcd,
			Potency = 620
		},
		["Comeuppance"] = new ActionDef
		{
			Name = "Comeuppance",
			Kind = ActionKind.Gcd,
			Potency = 720,
			ComboFrom = "Scarlet Delirium",
			ComboPotency = 720
		},
		["Torcleaver"] = new ActionDef
		{
			Name = "Torcleaver",
			Kind = ActionKind.Gcd,
			Potency = 820,
			ComboFrom = "Comeuppance",
			ComboPotency = 820
		},
		["Disesteem"] = new ActionDef
		{
			Name = "Disesteem",
			MaxTargets = 8,
			Falloff = 0.25,
			Kind = ActionKind.Gcd,
			Potency = 1000
		},
		["Edge of Shadow"] = new ActionDef
		{
			Name = "Edge of Shadow",
			Kind = ActionKind.OffGcd,
			Potency = 460,
			Cooldown = 1.0
		},
		["Delirium"] = new ActionDef
		{
			Name = "Delirium",
			Kind = ActionKind.OffGcd,
			Potency = 0,
			Cooldown = 60.0
		},
		["Carve and Spit"] = new ActionDef
		{
			Name = "Carve and Spit",
			Kind = ActionKind.OffGcd,
			Potency = 540,
			Cooldown = 60.0
		},
		["Abyssal Drain"] = new ActionDef
		{
			Name = "Abyssal Drain",
			Kind = ActionKind.OffGcd,
			Potency = 240,
			SharesCooldownWith = new string[1] { "Carve and Spit" },
			MaxTargets = 8
		},
		["Shadowbringer"] = new ActionDef
		{
			Name = "Shadowbringer",
			MaxTargets = 8,
			Falloff = 0.25,
			Kind = ActionKind.OffGcd,
			Potency = 600,
			Cooldown = 60.0,
			MaxCharges = 2
		},
		["Living Shadow"] = new ActionDef
		{
			Name = "Living Shadow",
			Kind = ActionKind.OffGcd,
			Potency = 0,
			Cooldown = 120.0
		},
		["Salted Earth"] = new ActionDef
		{
			Name = "Salted Earth",
			MaxTargets = 8,
			Kind = ActionKind.OffGcd,
			Potency = 0,
			Cooldown = 90.0
		},
		["Salt and Darkness"] = new ActionDef
		{
			Name = "Salt and Darkness",
			MaxTargets = 8,
			Falloff = 0.25,
			Kind = ActionKind.OffGcd,
			Potency = 500,
			Cooldown = 20.0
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
