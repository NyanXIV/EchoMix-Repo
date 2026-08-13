using System;
using System.Collections.Generic;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.BlackMage;

public sealed class BlackMageSim : IJobSim
{
	private static readonly IReadOnlyDictionary<string, int> BaseMpCost = new Dictionary<string, int>
	{
		["Fire III"] = 2000,
		["Fire IV"] = 800,
		["Blizzard III"] = 800,
		["Blizzard IV"] = 800,
		["Paradox"] = 1600,
		["Freeze"] = 1000
	};

	public string JobName => "Black Mage";

	public MainAttribute MainAttribute => MainAttribute.Intelligence;

	public CombatRole Role => CombatRole.Caster;

	public int MainStatModifier { get; init; } = 115;

	public int HastePercent => 0;

	public double TraitMultiplier => 1.3;

	public int AutoAttackPotency => 0;

	public IReadOnlyDictionary<string, ActionDef> Actions => BlackMageData.Actions;

	public SimState CreateState()
	{
		BlackMageState state = new BlackMageState();
		foreach (var (name, action) in BlackMageData.Actions)
		{
			if (action.Cooldown > 0.0)
			{
				state.RegisterCooldown(name, action.Cooldown, action.MaxCharges);
			}
		}
		return state;
	}

	public int TransientHastePercent(SimState state)
	{
		if (!state.HasStatus("Ley Lines"))
		{
			return 0;
		}
		return 15;
	}

	public double CastTimeOf(ActionDef action, SimState state)
	{
		BlackMageState blm = (BlackMageState)state;
		if (action.CastTime <= 0.0)
		{
			return 0.0;
		}
		if (blm.HasStatus("Swiftcast") || blm.HasStatus("Triplecast"))
		{
			return 0.0;
		}
		if (!(action.Name == "Fire III") || !blm.HasStatus("Firestarter"))
		{
			return action.CastTime;
		}
		return 0.0;
	}

	public bool CanUse(ActionDef action, SimState state)
	{
		BlackMageState blm = (BlackMageState)state;
		blm.AdvanceResources(blm.Time);
		switch (action.Name)
		{
		case "Flare Star":
			return blm.AstralSoul >= 6;
		case "Xenoglossy":
		case "Foul":
			return blm.Polyglot > 0;
		case "High Thunder":
		case "High Thunder II":
			return blm.HasStatus("Thunderhead");
		case "Paradox":
			return blm.ParadoxReady && blm.Mp >= MpCost(action, blm);
		case "Despair":
			return blm.InAstralFire && blm.Mp >= 800;
		case "Flare":
			return blm.InAstralFire && blm.Mp >= 800;
		case "Freeze":
			return blm.InUmbralIce && blm.Mp >= MpCost(action, blm);
		case "Blizzard IV":
			return blm.InUmbralIce && blm.Mp >= MpCost(action, blm);
		case "Transpose":
			return blm.InAstralFire || blm.InUmbralIce;
		default:
			return blm.Mp >= MpCost(action, blm);
		}
	}

	public static int MpCost(ActionDef action, BlackMageState blm)
	{
		if (action.Name == "Despair")
		{
			return blm.Mp;
		}
		if (action.Name == "Flare")
		{
			if (blm.UmbralHearts <= 0)
			{
				return blm.Mp;
			}
			return (int)Math.Round((double)blm.Mp * (2.0 / 3.0));
		}
		if (action.Name == "Fire III" && blm.HasStatus("Firestarter"))
		{
			return 0;
		}
		int baseCost = BaseMpCost.GetValueOrDefault(action.Name);
		if (baseCost == 0)
		{
			return 0;
		}
		switch (BlackMageData.AspectOf(action.Name))
		{
		case Aspect.Fire:
			if (blm.UmbralIce >= 3)
			{
				return 0;
			}
			if (blm.InUmbralIce)
			{
				return baseCost / 2;
			}
			if (blm.InAstralFire)
			{
				return (blm.UmbralHearts > 0) ? baseCost : (baseCost * 2);
			}
			break;
		case Aspect.Ice:
			if (blm.InUmbralIce)
			{
				return 0;
			}
			break;
		}
		if (action.Name == "Paradox")
		{
			return (!blm.InUmbralIce) ? baseCost : 0;
		}
		return baseCost;
	}

	public double EffectivePotency(ActionDef action, SimState state)
	{
		BlackMageState blm = (BlackMageState)state;
		double potency = action.Potency;
		Aspect aspect = BlackMageData.AspectOf(action.Name);
		double num;
		if (aspect != Aspect.Fire)
		{
			if (aspect != Aspect.Ice)
			{
				goto IL_0065;
			}
			num = potency * 1.0;
		}
		else if (blm.InAstralFire)
		{
			num = potency * BlackMageData.AstralFireOnFire[blm.AstralFire];
		}
		else
		{
			if (!blm.InUmbralIce)
			{
				goto IL_0065;
			}
			num = potency * 0.7;
		}
		goto IL_0067;
		IL_0067:
		double aspected = num;
		if (!blm.InAstralFire && !blm.InUmbralIce)
		{
			return aspected;
		}
		return aspected * 1.27;
		IL_0065:
		num = potency;
		goto IL_0067;
	}

	public void OnExecuted(ActionDef action, SimState state, HitRecorder recordHit)
	{
		BlackMageState blm = (BlackMageState)state;
		blm.AdvanceResources(blm.Time);
		blm.Mp -= MpCost(action, blm);
		if (blm.Mp < 0)
		{
			blm.Mp = 0;
		}
		if (action.IsGcd && action.CastTime > 0.0)
		{
			if (blm.HasStatus("Swiftcast"))
			{
				blm.RemoveStatus("Swiftcast");
			}
			else if (blm.HasStatus("Triplecast"))
			{
				blm.ConsumeStack("Triplecast");
			}
		}
		string name = action.Name;
		if (name == null)
		{
			return;
		}
		switch (name.Length)
		{
		default:
			return;
		case 8:
			switch (name[0])
			{
			case 'F':
				if (name == "Fire III")
				{
					blm.RemoveStatus("Firestarter");
					GrantThunderheadOnEntry(blm, blm.InAstralFire);
					blm.EnterAstralFire(3);
				}
				break;
			case 'M':
				if (name == "Manafont")
				{
					blm.Mp = 10000;
					blm.EnterAstralFire(3);
					blm.UmbralHearts = 3;
					blm.ParadoxReady = true;
					blm.ApplyStatus("Thunderhead", 30.0);
				}
				break;
			}
			return;
		case 7:
			switch (name[0])
			{
			case 'F':
				if (name == "Fire IV")
				{
					if (blm.UmbralHearts > 0)
					{
						blm.UmbralHearts--;
					}
					blm.GainAstralSoul();
				}
				break;
			case 'D':
				if (name == "Despair")
				{
					blm.Mp = 0;
				}
				break;
			case 'P':
				if (name == "Paradox")
				{
					blm.ParadoxReady = false;
					if (blm.InAstralFire)
					{
						blm.ApplyStatus("Firestarter", 30.0);
					}
				}
				break;
			}
			return;
		case 10:
			switch (name[0])
			{
			default:
				return;
			case 'F':
				if (name == "Flare Star")
				{
					blm.AstralSoul = 0;
				}
				return;
			case 'X':
				break;
			case 'T':
				if (name == "Triplecast")
				{
					blm.ApplyStatus("Triplecast", 15.0, 3);
				}
				return;
			}
			if (!(name == "Xenoglossy"))
			{
				return;
			}
			goto IL_038d;
		case 12:
			switch (name[0])
			{
			default:
				return;
			case 'B':
				if (name == "Blizzard III")
				{
					GrantThunderheadOnEntry(blm, blm.InAstralFire);
					blm.EnterUmbralIce(3);
				}
				return;
			case 'H':
				break;
			}
			if (!(name == "High Thunder"))
			{
				return;
			}
			break;
		case 9:
			switch (name[0])
			{
			case 'T':
				if (name == "Transpose")
				{
					if (blm.InAstralFire)
					{
						blm.EnterUmbralIce(1);
					}
					else if (blm.InUmbralIce)
					{
						blm.EnterAstralFire(1);
					}
					blm.ApplyStatus("Thunderhead", 30.0);
				}
				break;
			case 'A':
				if (name == "Amplifier")
				{
					blm.GainPolyglot();
				}
				break;
			case 'L':
				if (name == "Ley Lines")
				{
					blm.ApplyStatus("Ley Lines", 30.0);
				}
				break;
			case 'S':
				if (name == "Swiftcast")
				{
					blm.ApplyStatus("Swiftcast", 10.0);
				}
				break;
			}
			return;
		case 5:
			if (name == "Flare")
			{
				blm.UmbralHearts = 0;
				for (int i = 0; i < 3; i++)
				{
					blm.GainAstralSoul();
				}
				blm.EnterAstralFire(3);
			}
			return;
		case 11:
			if (name == "Blizzard IV")
			{
				blm.UmbralHearts = 3;
			}
			return;
		case 6:
			if (name == "Freeze")
			{
				blm.UmbralHearts = 3;
			}
			return;
		case 4:
			if (!(name == "Foul"))
			{
				return;
			}
			goto IL_038d;
		case 15:
			if (!(name == "High Thunder II"))
			{
				return;
			}
			break;
		case 13:
		case 14:
			return;
			IL_038d:
			blm.Polyglot--;
			return;
		}
		blm.RemoveStatus("Thunderhead");
		ApplyDot(blm, recordHit, action);
	}

	private static void GrantThunderheadOnEntry(BlackMageState blm, bool wasInFire)
	{
		blm.ApplyStatus("Thunderhead", 30.0);
	}

	private static void ApplyDot(BlackMageState blm, HitRecorder recordHit, ActionDef action)
	{
		double remaining = Math.Max(0.0, blm.DotExpiresAt - blm.Time);
		double fresh = 30.0 - remaining;
		blm.DotExpiresAt = blm.Time + 30.0;
		if (remaining > 0.0)
		{
			blm.Count("dot.clipped", remaining);
		}
		if (!(fresh <= 0.0))
		{
			double ticks = fresh / 3.0;
			string source = ((action.Name == "High Thunder II") ? "High Thunder II (DOT)" : "High Thunder (DOT)");
			recordHit(source, ticks * 60.0 * action.TargetMultiplier(blm.Targets));
		}
	}
}
