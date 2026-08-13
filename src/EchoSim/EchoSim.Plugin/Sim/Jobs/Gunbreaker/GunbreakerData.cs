using System.Collections.Generic;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Gunbreaker;

public static class GunbreakerData
{
	public const double GunbreakerFalloff = 0.6;

	public const double DoubleDownFalloff = 0.15;

	public const int MaxCartridges = 3;

	public const int MaxCartridgesUnderBloodfest = 6;

	public const int BloodfestCartridges = 3;

	public const double BloodfestDuration = 30.0;

	public const int BurstStrikeCost = 1;

	public const int GnashingFangCost = 1;

	public const int DoubleDownCost = 2;

	public const double NoMercyMulti = 1.2;

	public const double NoMercyDuration = 20.0;

	public const double ContinuationWindow = 10.0;

	public const double ReadyToBreakDuration = 30.0;

	public const double ReadyToReignDuration = 30.0;

	public const int SonicBreakTickPotency = 120;

	public const int SonicBreakTicks = 5;

	public const int BowShockTickPotency = 60;

	public const int BowShockTicks = 5;

	public static readonly IReadOnlyDictionary<string, ActionDef> Actions = new Dictionary<string, ActionDef>
	{
		["Demon Slice"] = new ActionDef
		{
			Name = "Demon Slice",
			Kind = ActionKind.Gcd,
			Potency = 100,
			IsComboStarter = true,
			MaxTargets = 8
		},
		["Demon Slaughter"] = new ActionDef
		{
			Name = "Demon Slaughter",
			Kind = ActionKind.Gcd,
			Potency = 100,
			ComboPotency = 160,
			ComboFrom = "Demon Slice",
			MaxTargets = 8
		},
		["Fated Circle"] = new ActionDef
		{
			Name = "Fated Circle",
			Kind = ActionKind.Gcd,
			Potency = 300,
			MaxTargets = 8
		},
		["Lightning Shot"] = new ActionDef
		{
			Name = "Lightning Shot",
			Kind = ActionKind.Gcd,
			Potency = 150
		},
		["Keen Edge"] = new ActionDef
		{
			Name = "Keen Edge",
			Kind = ActionKind.Gcd,
			Potency = 300,
			IsComboStarter = true
		},
		["Brutal Shell"] = new ActionDef
		{
			Name = "Brutal Shell",
			Kind = ActionKind.Gcd,
			Potency = 240,
			ComboPotency = 380,
			ComboFrom = "Keen Edge"
		},
		["Solid Barrel"] = new ActionDef
		{
			Name = "Solid Barrel",
			Kind = ActionKind.Gcd,
			Potency = 240,
			ComboPotency = 460,
			ComboFrom = "Brutal Shell"
		},
		["Burst Strike"] = new ActionDef
		{
			Name = "Burst Strike",
			Kind = ActionKind.Gcd,
			Potency = 420
		},
		["Gnashing Fang"] = new ActionDef
		{
			Name = "Gnashing Fang",
			Kind = ActionKind.Gcd,
			Potency = 440,
			Cooldown = 30.0,
			MaxCharges = 2
		},
		["Savage Claw"] = new ActionDef
		{
			Name = "Savage Claw",
			Kind = ActionKind.Gcd,
			Potency = 500,
			ComboFrom = "Gnashing Fang",
			ComboPotency = 500
		},
		["Wicked Talon"] = new ActionDef
		{
			Name = "Wicked Talon",
			Kind = ActionKind.Gcd,
			Potency = 560,
			ComboFrom = "Savage Claw",
			ComboPotency = 560
		},
		["Double Down"] = new ActionDef
		{
			Name = "Double Down",
			MaxTargets = 8,
			Falloff = 0.15,
			Kind = ActionKind.Gcd,
			Potency = 1000,
			Cooldown = 60.0
		},
		["Sonic Break"] = new ActionDef
		{
			Name = "Sonic Break",
			Kind = ActionKind.Gcd,
			Potency = 340
		},
		["Reign of Beasts"] = new ActionDef
		{
			Name = "Reign of Beasts",
			MaxTargets = 8,
			Falloff = 0.6,
			Kind = ActionKind.Gcd,
			Potency = 800
		},
		["Noble Blood"] = new ActionDef
		{
			Name = "Noble Blood",
			MaxTargets = 8,
			Falloff = 0.6,
			Kind = ActionKind.Gcd,
			Potency = 900,
			ComboFrom = "Reign of Beasts",
			ComboPotency = 900
		},
		["Lion Heart"] = new ActionDef
		{
			Name = "Lion Heart",
			MaxTargets = 8,
			Falloff = 0.6,
			Kind = ActionKind.Gcd,
			Potency = 1000,
			ComboFrom = "Noble Blood",
			ComboPotency = 1000
		},
		["No Mercy"] = new ActionDef
		{
			Name = "No Mercy",
			Kind = ActionKind.OffGcd,
			Potency = 0,
			Cooldown = 60.0
		},
		["Bloodfest"] = new ActionDef
		{
			Name = "Bloodfest",
			Kind = ActionKind.OffGcd,
			Potency = 0,
			Cooldown = 60.0
		},
		["Blasting Zone"] = new ActionDef
		{
			Name = "Blasting Zone",
			Kind = ActionKind.OffGcd,
			Potency = 800,
			Cooldown = 30.0
		},
		["Bow Shock"] = new ActionDef
		{
			Name = "Bow Shock",
			MaxTargets = 8,
			Kind = ActionKind.OffGcd,
			Potency = 150,
			Cooldown = 60.0
		},
		["Jugular Rip"] = new ActionDef
		{
			Name = "Jugular Rip",
			Kind = ActionKind.OffGcd,
			Potency = 220
		},
		["Abdomen Tear"] = new ActionDef
		{
			Name = "Abdomen Tear",
			Kind = ActionKind.OffGcd,
			Potency = 260
		},
		["Eye Gouge"] = new ActionDef
		{
			Name = "Eye Gouge",
			Kind = ActionKind.OffGcd,
			Potency = 300
		},
		["Hypervelocity"] = new ActionDef
		{
			Name = "Hypervelocity",
			Kind = ActionKind.OffGcd,
			Potency = 180
		},
		["Fated Brand"] = new ActionDef
		{
			Name = "Fated Brand",
			Kind = ActionKind.OffGcd,
			Potency = 120,
			MaxTargets = 8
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
