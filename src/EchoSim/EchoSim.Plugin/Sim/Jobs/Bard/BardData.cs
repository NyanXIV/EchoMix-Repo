using System;
using System.Collections.Generic;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Bard;

public static class BardData
{
	public const double BardFalloff = 0.5;

	public const double HawksEyeChance = 0.35;

	public const double HawksEyeDuration = 30.0;

	public const int SoulVoicePerRepertoire = 5;

	public const int MaxSoulVoice = 100;

	public const int ApexMinimumGauge = 20;

	public const int BlastArrowThreshold = 80;

	public const double RepertoireInterval = 3.75;

	public const int MaxPitchPerfect = 3;

	public const int MaxPaeonStacks = 4;

	public const int PaeonHastePerStack = 4;

	public const double ArmysMuseDuration = 10.0;

	public const double BalladRecastReduction = 7.5;

	public const double SongDuration = 45.0;

	public const double MinuetHold = 43.0;

	public const double EncoreHoldFloor = 6.0;

	public const double BalladHold = 41.0;

	public const double SongCycle = 120.0;

	public const int CausticBiteTickPotency = 20;

	public const int StormbiteTickPotency = 25;

	public const double DotDuration = 45.0;

	public const double TickInterval = 3.0;

	public const int DotTicks = 15;

	public const int CausticBiteDotTotal = 300;

	public const int StormbiteDotTotal = 375;

	public const double RagingStrikesMulti = 1.15;

	public const double RagingStrikesDuration = 20.0;

	public const double BattleVoiceDirectHitBonus = 0.2;

	public const double BattleVoiceDuration = 20.0;

	public const double RadiantFinaleDuration = 20.0;

	public const double BarrageDuration = 10.0;

	public const double ReadyDuration = 30.0;

	public const double BlastArrowReadyDuration = 10.0;

	public const int BarrageHits = 3;

	public static readonly IReadOnlyDictionary<string, ActionDef> Actions = new Dictionary<string, ActionDef>
	{
		["Ladonsbite"] = new ActionDef
		{
			Name = "Ladonsbite",
			Kind = ActionKind.Gcd,
			Potency = 140,
			MaxTargets = 8
		},
		["Shadowbite"] = new ActionDef
		{
			Name = "Shadowbite",
			Kind = ActionKind.Gcd,
			Potency = 200,
			MaxTargets = 8
		},
		["Rain of Death"] = new ActionDef
		{
			Name = "Rain of Death",
			Kind = ActionKind.OffGcd,
			Potency = 100,
			SharesCooldownWith = new string[1] { "Heartbreak Shot" },
			MaxTargets = 8
		},
		["Burst Shot"] = new ActionDef
		{
			Name = "Burst Shot",
			Kind = ActionKind.Gcd,
			Potency = 220,
			PreservesCombo = true
		},
		["Refulgent Arrow"] = new ActionDef
		{
			Name = "Refulgent Arrow",
			Kind = ActionKind.Gcd,
			Potency = 280,
			PreservesCombo = true
		},
		["Caustic Bite"] = new ActionDef
		{
			Name = "Caustic Bite",
			Kind = ActionKind.Gcd,
			Potency = 150,
			PreservesCombo = true
		},
		["Stormbite"] = new ActionDef
		{
			Name = "Stormbite",
			Kind = ActionKind.Gcd,
			Potency = 100,
			PreservesCombo = true
		},
		["Iron Jaws"] = new ActionDef
		{
			Name = "Iron Jaws",
			Kind = ActionKind.Gcd,
			Potency = 100,
			PreservesCombo = true
		},
		["Apex Arrow"] = new ActionDef
		{
			Name = "Apex Arrow",
			MaxTargets = 8,
			Kind = ActionKind.Gcd,
			Potency = 700,
			PreservesCombo = true
		},
		["Blast Arrow"] = new ActionDef
		{
			Name = "Blast Arrow",
			MaxTargets = 8,
			Falloff = 0.5,
			Kind = ActionKind.Gcd,
			Potency = 700,
			PreservesCombo = true
		},
		["Resonant Arrow"] = new ActionDef
		{
			Name = "Resonant Arrow",
			MaxTargets = 8,
			Falloff = 0.5,
			Kind = ActionKind.Gcd,
			Potency = 640,
			PreservesCombo = true
		},
		["Radiant Encore"] = new ActionDef
		{
			Name = "Radiant Encore",
			MaxTargets = 8,
			Falloff = 0.5,
			Kind = ActionKind.Gcd,
			Potency = 1100,
			PreservesCombo = true
		},
		["Heartbreak Shot"] = new ActionDef
		{
			Name = "Heartbreak Shot",
			Kind = ActionKind.OffGcd,
			Potency = 180,
			Cooldown = 15.0,
			MaxCharges = 3
		},
		["Empyreal Arrow"] = new ActionDef
		{
			Name = "Empyreal Arrow",
			Kind = ActionKind.OffGcd,
			Potency = 260,
			Cooldown = 15.0
		},
		["Sidewinder"] = new ActionDef
		{
			Name = "Sidewinder",
			Kind = ActionKind.OffGcd,
			Potency = 400,
			Cooldown = 60.0
		},
		["Pitch Perfect"] = new ActionDef
		{
			Name = "Pitch Perfect",
			MaxTargets = 8,
			Falloff = 0.5,
			Kind = ActionKind.OffGcd,
			Potency = 360,
			Cooldown = 1.0
		},
		["Barrage"] = new ActionDef
		{
			Name = "Barrage",
			Kind = ActionKind.OffGcd,
			Cooldown = 120.0
		},
		["Raging Strikes"] = new ActionDef
		{
			Name = "Raging Strikes",
			Kind = ActionKind.OffGcd,
			Cooldown = 120.0
		},
		["Battle Voice"] = new ActionDef
		{
			Name = "Battle Voice",
			Kind = ActionKind.OffGcd,
			Cooldown = 120.0
		},
		["Radiant Finale"] = new ActionDef
		{
			Name = "Radiant Finale",
			Kind = ActionKind.OffGcd,
			Cooldown = 110.0
		},
		["The Wanderer's Minuet"] = new ActionDef
		{
			Name = "The Wanderer's Minuet",
			Kind = ActionKind.OffGcd,
			Cooldown = 120.0
		},
		["Mage's Ballad"] = new ActionDef
		{
			Name = "Mage's Ballad",
			Kind = ActionKind.OffGcd,
			Cooldown = 120.0
		},
		["Army's Paeon"] = new ActionDef
		{
			Name = "Army's Paeon",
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

	public static int MuseHasteFor(int repertoire)
	{
		if (repertoire > 0)
		{
			return repertoire switch
			{
				1 => 1, 
				2 => 2, 
				3 => 4, 
				_ => 12, 
			};
		}
		return 0;
	}

	public static double RadiantFinaleMulti(int coda)
	{
		if (coda < 3)
		{
			return coda switch
			{
				2 => 1.04, 
				1 => 1.02, 
				_ => 1.0, 
			};
		}
		return 1.06;
	}

	public static int RadiantEncorePotency(int coda)
	{
		if (coda < 3)
		{
			if (coda == 2)
			{
				return 800;
			}
			return 700;
		}
		return 1100;
	}

	public static double ApexArrowPotency(int soulVoice)
	{
		int gauge = Math.Clamp(soulVoice, 20, 100);
		return 140.0 + (double)(gauge - 20) * 7.0;
	}

	public static ActionDef Get(string name)
	{
		return Actions[name];
	}
}
