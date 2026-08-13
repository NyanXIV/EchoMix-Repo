using System;
using System.Collections.Generic;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Samurai;

public sealed class SamuraiSim : IJobSim
{
	public string JobName => "Samurai";

	public MainAttribute MainAttribute => MainAttribute.Strength;

	public CombatRole Role => CombatRole.Melee;

	public int MainStatModifier { get; init; } = 112;

	public int HastePercent => 13;

	public int AutoAttackPotency => 90;

	public IReadOnlyDictionary<string, ActionDef> Actions => SamuraiData.Actions;

	public SimState CreateState()
	{
		SamuraiState state = new SamuraiState();
		foreach (var (name, action) in SamuraiData.Actions)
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
		SamuraiState sam = (SamuraiState)state;
		switch (action.Name)
		{
		case "Higanbana":
			return sam.SenCount >= 1;
		case "Midare Setsugekka":
			return sam.SenCount == 3 && !sam.HasStatus("Tendo");
		case "Tendo Setsugekka":
			return sam.SenCount == 3 && sam.HasStatus("Tendo");
		case "Kaeshi: Setsugekka":
			return sam.HasStatus("Tsubame-gaeshi Ready");
		case "Tendo Kaeshi Setsugekka":
			return sam.HasStatus("Tendo Kaeshi Ready");
		case "Tenka Goken":
			return sam.SenCount == 2 && !sam.HasStatus("Tendo");
		case "Tendo Goken":
			return sam.SenCount == 2 && sam.HasStatus("Tendo");
		case "Kaeshi: Goken":
			return sam.HasStatus("Tsubame-gaeshi Ready");
		case "Tendo Kaeshi Goken":
			return sam.HasStatus("Tendo Kaeshi Ready");
		case "Ogi Namikiri":
			return sam.HasStatus("Ogi Namikiri Ready");
		case "Kaeshi: Namikiri":
			return sam.HasStatus("Kaeshi Namikiri Ready");
		case "Hissatsu: Shinten":
			return sam.Kenki >= 25;
		case "Hissatsu: Gyoten":
			return sam.Kenki >= 10;
		case "Hissatsu: Senei":
			return sam.Kenki >= 25;
		case "Hissatsu: Kyuten":
			return sam.Kenki >= 25;
		case "Hissatsu: Guren":
			return sam.Kenki >= 25;
		case "Zanshin":
			return sam.HasStatus("Zanshin Ready") && sam.Kenki >= 50;
		case "Shoha":
			return sam.Meditation >= 3;
		default:
			if (action.ComboFrom != null)
			{
				return sam.IsComboReady(action) || sam.HasStatus("Meikyo Shisui");
			}
			return true;
		}
	}

	public double EffectivePotency(ActionDef action, SimState state)
	{
		SamuraiState sam = (SamuraiState)state;
		if (action.ComboFrom == null)
		{
			return action.Potency;
		}
		return (sam.IsComboReady(action) || sam.HasStatus("Meikyo Shisui")) ? action.ComboPotency : action.Potency;
	}

	public bool IsAutoCrit(ActionDef action, SimState state)
	{
		switch (action.Name)
		{
		case "Midare Setsugekka":
		case "Kaeshi: Setsugekka":
		case "Tendo Setsugekka":
		case "Tendo Kaeshi Setsugekka":
		case "Ogi Namikiri":
		case "Kaeshi: Namikiri":
			return true;
		default:
			return false;
		}
	}

	public void OnExecuted(ActionDef action, SimState state, HitRecorder recordHit)
	{
		SamuraiState sam = (SamuraiState)state;
		if (action.IsGcd && action.ComboFrom != null && !sam.IsComboReady(action) && sam.HasStatus("Meikyo Shisui"))
		{
			sam.ConsumeStack("Meikyo Shisui");
			sam.Count("meikyo.spent." + action.Name);
		}
		string name = action.Name;
		if (name == null)
		{
			return;
		}
		switch (name.Length)
		{
		case 5:
			switch (name[1])
			{
			case 'y':
				if (name == "Gyofu")
				{
					sam.GainKenki(5);
					sam.AdvanceCombo(action);
				}
				break;
			case 'i':
				if (name == "Jinpu")
				{
					sam.GainKenki(5);
					sam.TrackBuff("fugetsu", sam.FugetsuExpiresAt);
					sam.FugetsuExpiresAt = sam.Time + 40.0;
					sam.ApplyStatus("Fugetsu", 40.0, 1, 1.13);
					sam.AdvanceCombo(action);
				}
				break;
			case 'h':
				if (!(name == "Shifu"))
				{
					if (name == "Shoha")
					{
						sam.Meditation = 0;
					}
				}
				else
				{
					sam.GainKenki(5);
					sam.TrackBuff("fuka", sam.FukaExpiresAt);
					sam.FukaExpiresAt = sam.Time + 40.0;
					sam.ApplyStatus("Fuka", 40.0);
					sam.AdvanceCombo(action);
				}
				break;
			case 'e':
				if (name == "Gekko")
				{
					sam.GainKenki(10);
					sam.OpenSen("Getsu");
					if (sam.HasStatus("Meikyo Shisui"))
					{
						sam.TrackBuff("fugetsu", sam.FugetsuExpiresAt);
						sam.FugetsuExpiresAt = sam.Time + 40.0;
						sam.ApplyStatus("Fugetsu", 40.0, 1, 1.13);
					}
					sam.AdvanceCombo(action);
				}
				break;
			case 'a':
				if (name == "Kasha")
				{
					sam.GainKenki(10);
					sam.OpenSen("Ka");
					if (sam.HasStatus("Meikyo Shisui"))
					{
						sam.TrackBuff("fuka", sam.FukaExpiresAt);
						sam.FukaExpiresAt = sam.Time + 40.0;
						sam.ApplyStatus("Fuka", 40.0);
					}
					sam.AdvanceCombo(action);
				}
				break;
			}
			break;
		case 8:
			switch (name[0])
			{
			case 'Y':
				if (name == "Yukikaze")
				{
					sam.GainKenki(15);
					sam.OpenSen("Setsu");
					sam.AdvanceCombo(action);
				}
				break;
			case 'M':
				if (name == "Mangetsu")
				{
					sam.GainKenki(5);
					sam.Getsu = true;
					sam.TrackBuff("fugetsu", sam.FugetsuExpiresAt);
					sam.FugetsuExpiresAt = sam.Time + 40.0;
					sam.ApplyStatus("Fugetsu", 40.0, 1, 1.13);
					sam.AdvanceCombo(action);
				}
				break;
			}
			break;
		case 11:
			switch (name[3])
			{
			case 'k':
				if (name == "Tenka Goken")
				{
					sam.ClearSen();
					sam.GainMeditation();
					sam.ApplyStatus("Tsubame-gaeshi Ready", 30.0);
					sam.BreakCombo();
				}
				break;
			case 'd':
				if (name == "Tendo Goken")
				{
					sam.ClearSen();
					sam.GainMeditation();
					sam.ApplyStatus("Tendo Kaeshi Ready", 30.0);
					sam.RemoveStatus("Tendo");
					sam.BreakCombo();
				}
				break;
			}
			break;
		case 13:
			switch (name[0])
			{
			case 'K':
				if (name == "Kaeshi: Goken")
				{
					sam.RemoveStatus("Tsubame-gaeshi Ready");
					sam.BreakCombo();
				}
				break;
			case 'M':
				if (name == "Meikyo Shisui")
				{
					sam.ApplyStatus("Meikyo Shisui", 20.0, 3);
					sam.ApplyStatus("Tendo", 30.0);
				}
				break;
			}
			break;
		case 18:
			switch (name[0])
			{
			case 'T':
				if (name == "Tendo Kaeshi Goken")
				{
					sam.RemoveStatus("Tendo Kaeshi Ready");
					sam.BreakCombo();
				}
				break;
			case 'K':
				if (name == "Kaeshi: Setsugekka")
				{
					sam.RemoveStatus("Tsubame-gaeshi Ready");
					sam.BreakCombo();
				}
				break;
			}
			break;
		case 9:
			switch (name[0])
			{
			case 'H':
				if (name == "Higanbana")
				{
					sam.ClearSen();
					sam.GainMeditation();
					sam.BreakCombo();
					int alreadyPaid = (int)Math.Round(Math.Max(0.0, sam.HiganbanaExpiresAt - sam.Time) / 3.0);
					int ticks = Math.Max(0, 20 - alreadyPaid);
					recordHit("Higanbana (DOT)", 50 * ticks);
					sam.HiganbanaExpiresAt = sam.Time + 60.0;
				}
				break;
			case 'I':
				if (name == "Ikishoten")
				{
					sam.GainKenki(50);
					sam.ApplyStatus("Ogi Namikiri Ready", 30.0);
					sam.ApplyStatus("Zanshin Ready", 30.0);
				}
				break;
			}
			break;
		case 17:
			switch (name[0])
			{
			case 'M':
				if (name == "Midare Setsugekka")
				{
					sam.ClearSen();
					sam.GainMeditation();
					sam.ApplyStatus("Tsubame-gaeshi Ready", 30.0);
					sam.BreakCombo();
				}
				break;
			case 'H':
				if (name == "Hissatsu: Shinten")
				{
					sam.Kenki -= 25;
				}
				break;
			}
			break;
		case 16:
			switch (name[0])
			{
			case 'T':
				if (name == "Tendo Setsugekka")
				{
					sam.ClearSen();
					sam.GainMeditation();
					sam.ApplyStatus("Tendo Kaeshi Ready", 30.0);
					sam.RemoveStatus("Tendo");
					sam.BreakCombo();
				}
				break;
			case 'K':
				if (name == "Kaeshi: Namikiri")
				{
					sam.RemoveStatus("Kaeshi Namikiri Ready");
					sam.BreakCombo();
				}
				break;
			case 'H':
				if (name == "Hissatsu: Gyoten")
				{
					sam.Kenki -= 10;
				}
				break;
			}
			break;
		case 4:
			if (name == "Fuko")
			{
				sam.GainKenki(10);
				sam.AdvanceCombo(action);
			}
			break;
		case 3:
			if (name == "Oka")
			{
				sam.GainKenki(5);
				sam.Ka = true;
				sam.TrackBuff("fuka", sam.FukaExpiresAt);
				sam.FukaExpiresAt = sam.Time + 40.0;
				sam.ApplyStatus("Fuka", 40.0);
				sam.AdvanceCombo(action);
			}
			break;
		case 23:
			if (name == "Tendo Kaeshi Setsugekka")
			{
				sam.RemoveStatus("Tendo Kaeshi Ready");
				sam.BreakCombo();
			}
			break;
		case 12:
			if (name == "Ogi Namikiri")
			{
				sam.RemoveStatus("Ogi Namikiri Ready");
				sam.GainMeditation();
				sam.ApplyStatus("Kaeshi Namikiri Ready", 30.0);
				sam.BreakCombo();
			}
			break;
		case 15:
			if (name == "Hissatsu: Senei")
			{
				sam.Kenki -= 25;
			}
			break;
		case 7:
			if (name == "Zanshin")
			{
				sam.Kenki -= 50;
				sam.RemoveStatus("Zanshin Ready");
			}
			break;
		case 6:
		case 10:
		case 14:
		case 19:
		case 20:
		case 21:
		case 22:
			break;
		}
	}
}
