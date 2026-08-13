using System.Collections.Generic;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Summoner;

public sealed class SummonerSim : IJobSim
{
	public string JobName => "Summoner";

	public MainAttribute MainAttribute => MainAttribute.Intelligence;

	public CombatRole Role => CombatRole.Caster;

	public int MainStatModifier { get; init; } = 115;

	public int HastePercent => 0;

	public int AutoAttackPotency => 0;

	public double TraitMultiplier => 1.3;

	public IReadOnlyDictionary<string, ActionDef> Actions => SummonerData.Actions;

	public SimState CreateState()
	{
		SummonerState state = new SummonerState();
		foreach (var (name, action) in SummonerData.Actions)
		{
			if (action.Cooldown > 0.0)
			{
				state.RegisterCooldown(name, action.Cooldown, action.MaxCharges);
			}
		}
		return state;
	}

	public bool CanUse(ActionDef action, SimState state)
	{
		SummonerState smn = (SummonerState)state;
		switch (action.Name)
		{
		case "Summon Bahamut":
		case "Summon Phoenix":
		case "Summon Solar Bahamut":
			return smn.ActiveDemi == null && smn.ActiveEgi == null && SummonerData.DemiCycle[smn.DemiIndex] == action.Name;
		case "Umbral Impulse":
		case "Astral Impulse":
		case "Fountain of Fire":
			return smn.ActiveDemi != null && SummonerData.FillerFor(smn.ActiveDemi) == action.Name && smn.TranceCastsLeft > 0;
		case "Astral Flare":
		case "Umbral Flare":
		case "Brand of Purgatory":
			return smn.ActiveDemi != null && SummonerData.AreaFillerFor(smn.ActiveDemi) == action.Name && smn.TranceCastsLeft > 0;
		case "Enkindle Bahamut":
		case "Enkindle Phoenix":
		case "Enkindle Solar Bahamut":
			return smn.ActiveDemi != null && SummonerData.EnkindleFor(smn.ActiveDemi) == action.Name && smn.EnkindleReady;
		case "Rekindle":
		case "Sunflare":
		case "Deathflare":
			return smn.ActiveDemi != null && SummonerData.AstralFlowFor(smn.ActiveDemi) == action.Name && smn.AstralFlowReady;
		case "Summon Garuda II":
		case "Summon Titan II":
		case "Summon Ifrit II":
			return smn.ActiveDemi == null && smn.ActiveEgi == null && smn.EgisThisCycle < SummonerData.EgiCycle.Length && SummonerData.EgiCycle[smn.EgiIndex] == action.Name;
		case "Emerald Rite":
		case "Topaz Rite":
		case "Ruby Rite":
			return smn.ActiveEgi != null && SummonerData.GemshineFor(smn.ActiveEgi) == action.Name && smn.GemshineLeft > 0;
		case "Ruby Catastrophe":
		case "Topaz Catastrophe":
		case "Emerald Catastrophe":
			return smn.ActiveEgi != null && SummonerData.AreaGemshineFor(smn.ActiveEgi) == action.Name && smn.GemshineLeft > 0;
		case "Crimson Cyclone":
			return smn.HasStatus("Ifrit's Favor") && smn.IfritFavorCasts == 0;
		case "Crimson Strike":
			return smn.HasStatus("Ifrit's Favor") && smn.IfritFavorCasts == 1;
		case "Slipstream":
			return smn.HasStatus("Garuda's Favor");
		case "Mountain Buster":
			return smn.HasStatus("Titan's Favor");
		case "Ruin IV":
			return smn.HasStatus("Further Ruin");
		case "Searing Flash":
			return smn.HasStatus("Ruby's Glimmer");
		case "Necrotize":
			return smn.Aetherflow > 0;
		default:
			return true;
		}
	}

	public double EffectivePotency(ActionDef action, SimState state)
	{
		if (!SummonerData.IsPetAction(action.Name))
		{
			return action.Potency;
		}
		return (double)action.Potency * 0.775;
	}

	public void OnExecuted(ActionDef action, SimState state, HitRecorder recordHit)
	{
		SummonerState smn = (SummonerState)state;
		string name = action.Name;
		if (name == null)
		{
			return;
		}
		switch (name.Length)
		{
		case 14:
		{
			char c = name[0];
			if ((uint)c <= 67u)
			{
				switch (c)
				{
				default:
					return;
				case 'A':
					break;
				case 'C':
					if (name == "Crimson Strike")
					{
						smn.IfritFavorCasts = 0;
						smn.RemoveStatus("Ifrit's Favor");
						SpendGemshine(smn);
					}
					return;
				}
				if (!(name == "Astral Impulse"))
				{
					break;
				}
			}
			else
			{
				if (c == 'S')
				{
					if (!(name == "Summon Bahamut") && !(name == "Summon Phoenix"))
					{
						break;
					}
					goto IL_03b5;
				}
				if (c != 'U' || !(name == "Umbral Impulse"))
				{
					break;
				}
			}
			goto IL_0436;
		}
		case 12:
		{
			char c = name[0];
			if (c != 'A')
			{
				if (c == 'E')
				{
					if (!(name == "Emerald Rite"))
					{
						if (name == "Energy Drain")
						{
							smn.Aetherflow = 2;
							smn.ApplyStatus("Further Ruin", 60.0);
						}
						break;
					}
					goto IL_05a8;
				}
				if (c != 'U' || !(name == "Umbral Flare"))
				{
					break;
				}
			}
			else if (!(name == "Astral Flare"))
			{
				break;
			}
			goto IL_0436;
		}
		case 16:
			switch (name[9])
			{
			case 'o':
				break;
			case 'B':
				goto IL_0250;
			case 'P':
				goto IL_0261;
			case 'r':
				goto IL_0272;
			case 's':
				goto IL_0283;
			default:
				return;
			}
			if (!(name == "Fountain of Fire"))
			{
				break;
			}
			goto IL_0436;
		case 8:
			switch (name[0])
			{
			default:
				return;
			case 'S':
				if (!(name == "Sunflare"))
				{
					return;
				}
				break;
			case 'R':
				if (!(name == "Rekindle"))
				{
					return;
				}
				break;
			}
			goto IL_04a3;
		case 10:
		{
			char c = name[0];
			if (c != 'D')
			{
				switch (c)
				{
				default:
					return;
				case 'T':
					break;
				case 'S':
					if (name == "Slipstream")
					{
						smn.RemoveStatus("Garuda's Favor");
					}
					return;
				}
				if (!(name == "Topaz Rite"))
				{
					break;
				}
				goto IL_0571;
			}
			if (!(name == "Deathflare"))
			{
				break;
			}
			goto IL_04a3;
		}
		case 15:
			switch (name[7])
			{
			default:
				return;
			case 'I':
				if (!(name == "Summon Ifrit II"))
				{
					return;
				}
				break;
			case 'T':
				if (!(name == "Summon Titan II"))
				{
					return;
				}
				break;
			case ' ':
				if (name == "Crimson Cyclone")
				{
					smn.IfritFavorCasts = 1;
					SpendGemshine(smn);
				}
				return;
			case 'n':
				if (name == "Mountain Buster")
				{
					smn.RemoveStatus("Titan's Favor");
				}
				return;
			}
			goto IL_04ab;
		case 9:
			switch (name[0])
			{
			default:
				return;
			case 'R':
				break;
			case 'N':
				if (name == "Necrotize")
				{
					smn.Aetherflow--;
				}
				return;
			}
			if (!(name == "Ruby Rite"))
			{
				break;
			}
			goto IL_05a8;
		case 13:
			switch (name[8])
			{
			case 'L':
				if (name == "Searing Light")
				{
					smn.ApplyStatus("Searing Light", 20.0, 1, 1.05);
					smn.ApplyStatus("Ruby's Glimmer", 30.0);
				}
				break;
			case 'F':
				if (name == "Searing Flash")
				{
					smn.RemoveStatus("Ruby's Glimmer");
				}
				break;
			}
			break;
		case 20:
			if (!(name == "Summon Solar Bahamut"))
			{
				break;
			}
			goto IL_03b5;
		case 18:
			if (!(name == "Brand of Purgatory"))
			{
				break;
			}
			goto IL_0436;
		case 22:
			if (!(name == "Enkindle Solar Bahamut"))
			{
				break;
			}
			goto IL_049b;
		case 17:
			if (!(name == "Topaz Catastrophe"))
			{
				break;
			}
			goto IL_0571;
		case 19:
			if (!(name == "Emerald Catastrophe"))
			{
				break;
			}
			goto IL_05a8;
		case 7:
			if (name == "Ruin IV")
			{
				smn.RemoveStatus("Further Ruin");
			}
			break;
		case 11:
		case 21:
			break;
			IL_0261:
			if (!(name == "Enkindle Phoenix"))
			{
				break;
			}
			goto IL_049b;
			IL_0250:
			if (!(name == "Enkindle Bahamut"))
			{
				break;
			}
			goto IL_049b;
			IL_049b:
			smn.EnkindleReady = false;
			break;
			IL_0571:
			smn.ApplyStatus("Titan's Favor", 30.0);
			SpendGemshine(smn);
			break;
			IL_0436:
			if (smn.ActiveDemi != null && 6 - smn.TranceCastsLeft < 4)
			{
				var (wave, potency) = SummonerData.WaveFor(smn.ActiveDemi);
				recordHit(wave, (double)potency * 0.775);
			}
			smn.TranceCastsLeft--;
			if (smn.TranceCastsLeft <= 0)
			{
				smn.ActiveDemi = null;
			}
			break;
			IL_04a3:
			smn.AstralFlowReady = false;
			break;
			IL_0283:
			if (!(name == "Ruby Catastrophe"))
			{
				break;
			}
			goto IL_05a8;
			IL_0272:
			if (!(name == "Summon Garuda II"))
			{
				break;
			}
			goto IL_04ab;
			IL_04ab:
			smn.ActiveEgi = action.Name;
			smn.GemshineLeft = 4;
			smn.EgiIndex = (smn.EgiIndex + 1) % SummonerData.EgiCycle.Length;
			smn.EgisThisCycle++;
			if (action.Name == "Summon Ifrit II")
			{
				smn.ApplyStatus("Ifrit's Favor", 30.0);
				smn.IfritFavorCasts = 0;
			}
			else if (action.Name == "Summon Garuda II")
			{
				smn.ApplyStatus("Garuda's Favor", 30.0);
			}
			break;
			IL_05a8:
			SpendGemshine(smn);
			break;
			IL_03b5:
			smn.ActiveDemi = action.Name;
			smn.TranceCastsLeft = 6;
			smn.EnkindleReady = true;
			smn.AstralFlowReady = true;
			smn.DemiIndex = (smn.DemiIndex + 1) % SummonerData.DemiCycle.Length;
			smn.EgisThisCycle = 0;
			if (action.Name == "Summon Solar Bahamut")
			{
				smn.ApplyStatus("Refulgent Lux", 30.0);
			}
			break;
		}
	}

	private static void SpendGemshine(SummonerState smn)
	{
		smn.GemshineLeft--;
		if (smn.GemshineLeft <= 0)
		{
			smn.ActiveEgi = null;
		}
	}
}
