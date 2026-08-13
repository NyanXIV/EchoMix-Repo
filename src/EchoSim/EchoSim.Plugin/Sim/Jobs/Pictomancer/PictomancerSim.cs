using System;
using System.Collections.Generic;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Pictomancer;

public sealed class PictomancerSim : IJobSim
{
	public string JobName => "Pictomancer";

	public MainAttribute MainAttribute => MainAttribute.Intelligence;

	public CombatRole Role => CombatRole.Caster;

	public int MainStatModifier { get; init; } = 115;

	public int HastePercent => 0;

	public int AutoAttackPotency => 0;

	public double TraitMultiplier => 1.3;

	public IReadOnlyDictionary<string, ActionDef> Actions => PictomancerData.Actions;

	public SimState CreateState()
	{
		PictomancerState state = new PictomancerState();
		foreach (var (name, action) in PictomancerData.Actions)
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
		if (!state.HasStatus("Inspiration"))
		{
			return 0;
		}
		return 25;
	}

	public double CastTimeOf(ActionDef action, SimState state)
	{
		if (!(action.Name == "Rainbow Drip") || !state.HasStatus("Rainbow Bright"))
		{
			return action.CastTime;
		}
		return 0.0;
	}

	public bool IsAutoCrit(ActionDef action, SimState state)
	{
		return PictomancerData.HammerChain.Contains(action.Name);
	}

	public bool IsAutoDirectHit(ActionDef action, SimState state)
	{
		return PictomancerData.HammerChain.Contains(action.Name);
	}

	public bool CanUse(ActionDef action, SimState state)
	{
		PictomancerState pct = (PictomancerState)state;
		switch (action.Name)
		{
		case "Fire in Red":
		case "Fire II in Red":
			return !pct.HasStatus("Subtractive Palette") && pct.AetherhueIndex == 0;
		case "Aero in Green":
		case "Aero II in Green":
			return !pct.HasStatus("Subtractive Palette") && pct.AetherhueIndex == 1;
		case "Water in Blue":
		case "Water II in Blue":
			return !pct.HasStatus("Subtractive Palette") && pct.AetherhueIndex == 2;
		case "Blizzard in Cyan":
		case "Blizzard II in Cyan":
			return pct.HasStatus("Subtractive Palette") && pct.SubtractiveIndex == 0;
		case "Stone in Yellow":
		case "Stone II in Yellow":
			return pct.HasStatus("Subtractive Palette") && pct.SubtractiveIndex == 1;
		case "Thunder in Magenta":
		case "Thunder II in Magenta":
			return pct.HasStatus("Subtractive Palette") && pct.SubtractiveIndex == 2;
		case "Comet in Black":
			return pct.BlackPaint > 0;
		case "Holy in White":
			return pct.WhitePaint > 0 && !pct.HasStatus("Monochrome Tones");
		case "Hammer Stamp":
			return pct.HasStatus("Hammer Time") && pct.HammerIndex == 0;
		case "Hammer Brush":
			return pct.HasStatus("Hammer Time") && pct.HammerIndex == 1;
		case "Polishing Hammer":
			return pct.HasStatus("Hammer Time") && pct.HammerIndex == 2;
		case "Star Prism":
			return pct.HasStatus("Starstruck");
		case "Creature Motif":
			return !pct.CreatureCanvas;
		case "Weapon Motif":
			return !pct.WeaponCanvas;
		case "Landscape Motif":
			return !pct.LandscapeCanvas;
		case "Living Muse":
			return pct.CreatureCanvas;
		case "Striking Muse":
			return pct.WeaponCanvas;
		case "Starry Muse":
			return pct.LandscapeCanvas;
		case "Mog of the Ages":
			return pct.MoogleReady;
		case "Retribution of the Madeen":
			return pct.MadeenReady;
		case "Subtractive Palette":
			return !pct.HasStatus("Subtractive Palette") && (pct.HasStatus("Subtractive Spectrum") || pct.PaletteGauge >= 50);
		default:
			return true;
		}
	}

	public double EffectivePotency(ActionDef action, SimState state)
	{
		return action.Potency;
	}

	public void OnExecuted(ActionDef action, SimState state, HitRecorder recordHit)
	{
		PictomancerState pct = (PictomancerState)state;
		if (PictomancerData.SpendsHyperphantasia(action.Name) && pct.HasStatus("Hyperphantasia"))
		{
			pct.ConsumeStack("Hyperphantasia");
			if (!pct.HasStatus("Hyperphantasia"))
			{
				pct.ApplyStatus("Rainbow Bright", 30.0);
			}
		}
		string name = action.Name;
		if (name == null)
		{
			return;
		}
		switch (name.Length)
		{
		case 11:
			switch (name[0])
			{
			default:
				return;
			case 'F':
				break;
			case 'L':
				if (name == "Living Muse")
				{
					pct.CreatureCanvas = false;
					pct.MusesSpent++;
					if (pct.MusesSpent % 4 == 2)
					{
						pct.MoogleReady = true;
					}
					else if (pct.MusesSpent % 4 == 0)
					{
						pct.MadeenReady = true;
					}
				}
				return;
			case 'S':
				if (name == "Starry Muse")
				{
					pct.LandscapeCanvas = false;
					pct.ApplyStatus("Starry Muse", 20.0, 1, 1.05);
					pct.ApplyStatus("Inspiration", 20.0);
					pct.ApplyStatus("Hyperphantasia", 30.0, 5);
					pct.ApplyStatus("Subtractive Spectrum", 30.0);
					pct.ApplyStatus("Starstruck", 20.0);
				}
				return;
			}
			if (!(name == "Fire in Red"))
			{
				break;
			}
			goto IL_03c5;
		case 13:
		{
			char c = name[0];
			if ((uint)c <= 72u)
			{
				switch (c)
				{
				default:
					return;
				case 'A':
					break;
				case 'H':
					if (name == "Holy in White")
					{
						pct.WhitePaint--;
					}
					return;
				}
				if (!(name == "Aero in Green"))
				{
					break;
				}
				goto IL_03c5;
			}
			switch (c)
			{
			default:
				return;
			case 'W':
				break;
			case 'S':
				if (name == "Striking Muse")
				{
					pct.WeaponCanvas = false;
					pct.HammerIndex = 0;
					pct.ApplyStatus("Hammer Time", 30.0, 3);
				}
				return;
			}
			if (!(name == "Water in Blue"))
			{
				break;
			}
			goto IL_03d6;
		}
		case 14:
			switch (name[1])
			{
			default:
				return;
			case 'i':
				break;
			case 'o':
				if (name == "Comet in Black")
				{
					pct.BlackPaint--;
				}
				return;
			case 'r':
				if (name == "Creature Motif")
				{
					pct.CreatureCanvas = true;
				}
				return;
			}
			if (!(name == "Fire II in Red"))
			{
				break;
			}
			goto IL_03c5;
		case 16:
		{
			char c = name[0];
			if ((uint)c <= 66u)
			{
				if (c != 'A')
				{
					if (c != 'B' || !(name == "Blizzard in Cyan"))
					{
						break;
					}
					goto IL_03ec;
				}
				if (!(name == "Aero II in Green"))
				{
					break;
				}
				goto IL_03c5;
			}
			switch (c)
			{
			default:
				return;
			case 'W':
				break;
			case 'P':
				if (name == "Polishing Hammer")
				{
					pct.HammerIndex = 0;
					pct.ConsumeStack("Hammer Time");
				}
				return;
			}
			if (!(name == "Water II in Blue"))
			{
				break;
			}
			goto IL_03d6;
		}
		case 15:
			switch (name[0])
			{
			default:
				return;
			case 'S':
				break;
			case 'L':
				if (name == "Landscape Motif")
				{
					pct.LandscapeCanvas = true;
				}
				return;
			case 'M':
				if (name == "Mog of the Ages")
				{
					pct.MoogleReady = false;
				}
				return;
			}
			if (!(name == "Stone in Yellow"))
			{
				break;
			}
			goto IL_03ec;
		case 19:
			switch (name[0])
			{
			default:
				return;
			case 'B':
				break;
			case 'S':
				if (name == "Subtractive Palette")
				{
					if (pct.HasStatus("Subtractive Spectrum"))
					{
						pct.RemoveStatus("Subtractive Spectrum");
					}
					else
					{
						pct.PaletteGauge -= 50;
					}
					pct.SubtractiveIndex = 0;
					pct.ApplyStatus("Subtractive Palette", 3600.0, 3);
					if (pct.WhitePaint > 0)
					{
						pct.WhitePaint--;
						pct.BlackPaint++;
					}
				}
				return;
			}
			if (!(name == "Blizzard II in Cyan"))
			{
				break;
			}
			goto IL_03ec;
		case 18:
		{
			char c = name[0];
			if (c != 'S')
			{
				if (c != 'T' || !(name == "Thunder in Magenta"))
				{
					break;
				}
				goto IL_0408;
			}
			if (!(name == "Stone II in Yellow"))
			{
				break;
			}
			goto IL_03ec;
		}
		case 12:
			switch (name[7])
			{
			case 'S':
				if (!(name == "Hammer Stamp"))
				{
					break;
				}
				goto IL_0443;
			case 'B':
				if (!(name == "Hammer Brush"))
				{
					break;
				}
				goto IL_0443;
			case ' ':
				if (name == "Rainbow Drip")
				{
					pct.GainWhitePaint();
					pct.RemoveStatus("Rainbow Bright");
				}
				break;
			case 'M':
				{
					if (name == "Weapon Motif")
					{
						pct.WeaponCanvas = true;
					}
					break;
				}
				IL_0443:
				pct.HammerIndex++;
				pct.ConsumeStack("Hammer Time");
				break;
			}
			break;
		case 21:
			if (!(name == "Thunder II in Magenta"))
			{
				break;
			}
			goto IL_0408;
		case 10:
			if (name == "Star Prism")
			{
				pct.RemoveStatus("Starstruck");
			}
			break;
		case 25:
			if (name == "Retribution of the Madeen")
			{
				pct.MadeenReady = false;
			}
			break;
		case 17:
		case 20:
		case 22:
		case 23:
		case 24:
			break;
			IL_03d6:
			pct.AetherhueIndex = 0;
			pct.GainPalette(25);
			pct.GainWhitePaint();
			break;
			IL_03ec:
			pct.SubtractiveIndex++;
			pct.ConsumeStack("Subtractive Palette");
			break;
			IL_0408:
			pct.SubtractiveIndex = 0;
			pct.ConsumeStack("Subtractive Palette");
			pct.GainWhitePaint();
			break;
			IL_03c5:
			pct.AetherhueIndex++;
			break;
		}
	}
}
