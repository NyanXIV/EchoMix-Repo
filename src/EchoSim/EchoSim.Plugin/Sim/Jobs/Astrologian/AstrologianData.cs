using System.Collections.Generic;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Astrologian;

public static class AstrologianData
{
	public const double MacrocosmosFalloff = 0.4;

	public const double OracleFalloff = 0.5;

	public const int CombustTickPotency = 70;

	public const int CombustTicks = 10;

	public const double CombustDuration = 30.0;

	public const double CombustRefreshLead = 2.5;

	public const double DivinationBonus = 1.06;

	public const double DivinationDuration = 20.0;

	public const double DiviningDuration = 30.0;

	public const double GiantDominanceDelay = 10.0;

	public const int StellarExplosionPotency = 310;

	public const double EarthlyStarLifetime = 20.0;

	public const double StellarDetonationLead = 2.5;

	public const double PrePullStarLead = 4.0;

	public const double DrawRecast = 55.0;

	public static readonly IReadOnlyDictionary<string, ActionDef> Actions = new Dictionary<string, ActionDef>
	{
		["Gravity II"] = new ActionDef
		{
			Name = "Gravity II",
			Kind = ActionKind.Gcd,
			Potency = 140,
			CastTime = 1.5,
			MaxTargets = 8
		},
		["Fall Malefic"] = new ActionDef
		{
			Name = "Fall Malefic",
			Kind = ActionKind.Gcd,
			Potency = 270,
			CastTime = 1.5
		},
		["Combust III"] = new ActionDef
		{
			Name = "Combust III",
			Kind = ActionKind.Gcd,
			Potency = 0
		},
		["Macrocosmos"] = new ActionDef
		{
			Name = "Macrocosmos",
			MaxTargets = 8,
			Falloff = 0.4,
			Kind = ActionKind.Gcd,
			Potency = 270,
			Cooldown = 180.0
		},
		["Divination"] = new ActionDef
		{
			Name = "Divination",
			Kind = ActionKind.OffGcd,
			Potency = 0,
			Cooldown = 120.0
		},
		["Oracle"] = new ActionDef
		{
			Name = "Oracle",
			MaxTargets = 8,
			Falloff = 0.5,
			Kind = ActionKind.OffGcd,
			Potency = 860
		},
		["Lord of Crowns"] = new ActionDef
		{
			Name = "Lord of Crowns",
			MaxTargets = 8,
			Kind = ActionKind.OffGcd,
			Potency = 400
		},
		["Astral Draw"] = new ActionDef
		{
			Name = "Astral Draw",
			Kind = ActionKind.OffGcd,
			Potency = 0,
			Cooldown = 55.0,
			SharesCooldownWith = new string[1] { "Umbral Draw" }
		},
		["Umbral Draw"] = new ActionDef
		{
			Name = "Umbral Draw",
			Kind = ActionKind.OffGcd,
			Potency = 0,
			Cooldown = 55.0,
			SharesCooldownWith = new string[1] { "Astral Draw" }
		},
		["Earthly Star"] = new ActionDef
		{
			Name = "Earthly Star",
			MaxTargets = 8,
			Kind = ActionKind.OffGcd,
			Potency = 0,
			Cooldown = 60.0
		},
		["Stellar Detonation"] = new ActionDef
		{
			Name = "Stellar Detonation",
			MaxTargets = 8,
			Kind = ActionKind.OffGcd,
			Potency = 310
		},
		["Lightspeed"] = new ActionDef
		{
			Name = "Lightspeed",
			Kind = ActionKind.OffGcd,
			Potency = 0,
			Cooldown = 90.0,
			MaxCharges = 2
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
