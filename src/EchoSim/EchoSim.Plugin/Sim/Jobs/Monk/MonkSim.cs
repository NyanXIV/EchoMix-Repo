using System.Collections.Generic;
using System.Linq;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Monk;

public sealed class MonkSim : IJobSim
{
	private static readonly Dictionary<string, BeastChakra> Family = new Dictionary<string, BeastChakra>
	{
		["Leaping Opo"] = BeastChakra.OpoOpo,
		["Dragon Kick"] = BeastChakra.OpoOpo,
		["Rising Raptor"] = BeastChakra.Raptor,
		["Twin Snakes"] = BeastChakra.Raptor,
		["Pouncing Coeurl"] = BeastChakra.Coeurl,
		["Demolish"] = BeastChakra.Coeurl,
		["Shadow of the Destroyer"] = BeastChakra.OpoOpo,
		["Four-point Fury"] = BeastChakra.Raptor,
		["Rockbreaker"] = BeastChakra.Coeurl
	};

	private static readonly Dictionary<BeastChakra, string> NextForm = new Dictionary<BeastChakra, string>
	{
		[BeastChakra.OpoOpo] = "Raptor Form",
		[BeastChakra.Raptor] = "Coeurl Form",
		[BeastChakra.Coeurl] = "Opo-opo Form"
	};

	private static readonly Dictionary<string, string> SpendsFury = new Dictionary<string, string>
	{
		["Leaping Opo"] = "Opo-opo's Fury",
		["Rising Raptor"] = "Raptor's Fury",
		["Pouncing Coeurl"] = "Coeurl's Fury"
	};

	public string JobName => "Monk";

	public MainAttribute MainAttribute => MainAttribute.Strength;

	public CombatRole Role => CombatRole.Melee;

	public int MainStatModifier { get; init; } = 110;

	public int HastePercent => 20;

	public int AutoAttackPotency => 90;

	public IReadOnlyDictionary<string, ActionDef> Actions => MonkData.Actions;

	public SimState CreateState()
	{
		MonkState state = new MonkState();
		foreach (var (name, action) in MonkData.Actions)
		{
			if (action.Cooldown > 0.0)
			{
				state.RegisterCooldown(name, action.Cooldown, action.MaxCharges);
			}
		}
		state.RegisterCooldown("Gemdraught", 270.0);
		state.ApplyStatus("Opo-opo Form", 30.0);
		return state;
	}

	public bool CanUse(ActionDef action, SimState state)
	{
		MonkState mnk = (MonkState)state;
		switch (action.Name)
		{
		case "Phantom Rush":
		case "Elixir Burst":
		case "Celestial Revolution":
		case "Rising Phoenix":
			return mnk.Beast.Count == 3 && BlitzFor(mnk) == action.Name;
		case "The Forbidden Chakra":
		case "Enlightenment":
			return mnk.Chakra >= 5;
		case "Wind's Reply":
			return mnk.HasStatus("Wind's Rumination");
		case "Fire's Reply":
			return mnk.HasStatus("Fire's Rumination");
		default:
		{
			if (Family.TryGetValue(action.Name, out var family))
			{
				return FormMet(mnk, family);
			}
			return true;
		}
		}
	}

	private static bool FormMet(MonkState state, BeastChakra family)
	{
		if (state.HasStatus("Perfect Balance") || state.HasStatus("Formless Fist"))
		{
			return true;
		}
		return family switch
		{
			BeastChakra.OpoOpo => state.HasStatus("Opo-opo Form"), 
			BeastChakra.Raptor => state.HasStatus("Raptor Form"), 
			BeastChakra.Coeurl => state.HasStatus("Coeurl Form"), 
			_ => true, 
		};
	}

	public static string BlitzFor(MonkState state)
	{
		if (state.Beast.Count < 3)
		{
			return "Celestial Revolution";
		}
		int distinct = state.Beast.Distinct().Count();
		if (distinct == 2)
		{
			return "Celestial Revolution";
		}
		if (state.LunarNadi && state.SolarNadi)
		{
			return "Phantom Rush";
		}
		if (distinct != 1)
		{
			return "Rising Phoenix";
		}
		return "Elixir Burst";
	}

	public bool IsAutoCrit(ActionDef action, SimState state)
	{
		if (action.Name == "Leaping Opo")
		{
			return FormMet((MonkState)state, BeastChakra.OpoOpo);
		}
		return false;
	}

	public double AutoAttackInterval(SimState state, PlayerStats stats)
	{
		if (!state.HasStatus("Riddle of Wind"))
		{
			return stats.AutoAttackInterval;
		}
		return stats.AutoAttackInterval * 0.5;
	}

	public double EffectivePotency(ActionDef action, SimState state)
	{
		MonkState mnk = (MonkState)state;
		double potency = action.Potency;
		if (SpendsFury.TryGetValue(action.Name, out string fury) && mnk.HasStatus(fury))
		{
			potency = action.ComboPotency;
		}
		return potency;
	}

	public void OnExecuted(ActionDef action, SimState state, HitRecorder recordHit)
	{
		MonkState mnk = (MonkState)state;
		switch (action.Name)
		{
		case "Perfect Balance":
			mnk.Beast.Clear();
			mnk.ApplyStatus("Perfect Balance", 20.0, 3);
			return;
		case "Riddle of Fire":
			mnk.ApplyStatus("Riddle of Fire", 20.0, 1, 1.15);
			mnk.ApplyStatus("Fire's Rumination", 20.0);
			return;
		case "Riddle of Wind":
			mnk.ApplyStatus("Riddle of Wind", 15.0);
			mnk.ApplyStatus("Wind's Rumination", 15.0);
			return;
		case "Brotherhood":
			mnk.ApplyStatus("Brotherhood", 20.0, 1, 1.05);
			return;
		case "The Forbidden Chakra":
		case "Enlightenment":
			mnk.SpendChakra(5);
			return;
		case "Wind's Reply":
			mnk.RemoveStatus("Wind's Rumination");
			AdvanceForm(mnk, action);
			return;
		case "Fire's Reply":
			mnk.RemoveStatus("Fire's Rumination");
			mnk.ApplyStatus("Formless Fist", 30.0);
			return;
		case "Rising Phoenix":
		case "Celestial Revolution":
		case "Phantom Rush":
		case "Elixir Burst":
			ResolveBlitz(mnk, action.Name);
			return;
		}
		if (Family.ContainsKey(action.Name))
		{
			mnk.GainChakra();
			AdvanceForm(mnk, action);
		}
	}

	private static void AdvanceForm(MonkState state, ActionDef action)
	{
		if (!Family.TryGetValue(action.Name, out var family))
		{
			return;
		}
		if (SpendsFury.TryGetValue(action.Name, out string spent))
		{
			state.ConsumeStack(spent);
		}
		switch (action.Name)
		{
		case "Dragon Kick":
			state.AddStack("Opo-opo's Fury", 30.0, 1);
			break;
		case "Twin Snakes":
			state.AddStack("Raptor's Fury", 30.0, 1);
			break;
		case "Demolish":
			state.AddStack("Coeurl's Fury", 30.0, 2);
			state.AddStack("Coeurl's Fury", 30.0, 2);
			break;
		}
		if (state.HasStatus("Perfect Balance"))
		{
			state.Beast.Add(family);
			state.ConsumeStack("Perfect Balance");
			if (state.StatusStacks("Perfect Balance") <= 0)
			{
				state.RemoveStatus("Perfect Balance");
			}
			return;
		}
		if (state.HasStatus("Formless Fist"))
		{
			state.RemoveStatus("Formless Fist");
		}
		state.RemoveStatus("Opo-opo Form");
		state.RemoveStatus("Raptor Form");
		state.RemoveStatus("Coeurl Form");
		state.ApplyStatus(NextForm[family], 30.0);
	}

	private static void ResolveBlitz(MonkState state, string blitz)
	{
		switch (blitz)
		{
		case "Elixir Burst":
			state.LunarNadi = true;
			break;
		case "Rising Phoenix":
			state.SolarNadi = true;
			break;
		case "Phantom Rush":
			state.LunarNadi = false;
			state.SolarNadi = false;
			break;
		case "Celestial Revolution":
			state.Count("blitz.celestial");
			if (!state.LunarNadi)
			{
				state.LunarNadi = true;
			}
			else
			{
				state.SolarNadi = true;
			}
			break;
		}
		state.Beast.Clear();
		state.ApplyStatus("Formless Fist", 30.0);
	}
}
