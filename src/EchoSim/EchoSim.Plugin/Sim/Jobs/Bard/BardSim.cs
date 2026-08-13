using System;
using System.Collections.Generic;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Bard;

public sealed class BardSim : IJobSim
{
	public string JobName => "Bard";

	public MainAttribute MainAttribute => MainAttribute.Dexterity;

	public CombatRole Role => CombatRole.PhysicalRanged;

	public int MainStatModifier { get; init; } = 115;

	public int HastePercent => 0;

	public int AutoAttackPotency => 80;

	public double TraitMultiplier => 1.2;

	public IReadOnlyDictionary<string, ActionDef> Actions => BardData.Actions;

	public int TransientHastePercent(SimState state)
	{
		BardState brd = (BardState)state;
		int num = brd.PaeonStacks * 4;
		int muse = (brd.HasStatus("Army's Muse") ? brd.MuseHaste : 0);
		return num + muse;
	}

	public double AutoAttackInterval(SimState state, PlayerStats stats)
	{
		return stats.AutoAttackIntervalWith(TransientHastePercent(state));
	}

	public SimState CreateState()
	{
		BardState state = new BardState();
		foreach (var (name, action) in BardData.Actions)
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
		BardState brd = (BardState)state;
		return action.Name switch
		{
			"Refulgent Arrow" => brd.HasStatus("Hawk's Eye") || brd.HasStatus("Barrage"), 
			"Blast Arrow" => brd.HasStatus("Blast Arrow Ready"), 
			"Resonant Arrow" => brd.HasStatus("Resonant Arrow Ready"), 
			"Radiant Encore" => brd.HasStatus("Radiant Encore Ready"), 
			"Apex Arrow" => brd.SoulVoice >= 20, 
			"Pitch Perfect" => brd.CurrentSong == Song.Minuet && brd.PitchPerfectStacks > 0, 
			"Radiant Finale" => brd.Coda.Count > 0, 
			_ => true, 
		};
	}

	public double EffectivePotency(ActionDef action, SimState state)
	{
		BardState brd = (BardState)state;
		switch (action.Name)
		{
		case "Apex Arrow":
			return BardData.ApexArrowPotency(brd.SoulVoice);
		case "Radiant Encore":
			return BardData.RadiantEncorePotency(brd.EncoreCoda);
		case "Pitch Perfect":
		{
			int pitchPerfectStacks = brd.PitchPerfectStacks;
			int num = ((pitchPerfectStacks >= 3) ? 360 : ((pitchPerfectStacks != 2) ? 100 : 220));
			return num;
		}
		case "Refulgent Arrow":
			if (brd.HasStatus("Barrage"))
			{
				return action.Potency * 3;
			}
			break;
		}
		return action.Potency;
	}

	public void OnExecuted(ActionDef action, SimState state, HitRecorder recordHit)
	{
		BardState brd = (BardState)state;
		AdvanceSong(brd);
		string name = action.Name;
		if (name == null)
		{
			return;
		}
		switch (name.Length)
		{
		case 10:
		{
			char c = name[0];
			if ((uint)c <= 66u)
			{
				switch (c)
				{
				default:
					return;
				case 'B':
					break;
				case 'A':
					if (name == "Apex Arrow")
					{
						if (brd.SoulVoice >= 80)
						{
							brd.ApplyStatus("Blast Arrow Ready", 10.0);
						}
						brd.SoulVoice = 0;
					}
					return;
				}
				if (!(name == "Burst Shot"))
				{
					break;
				}
			}
			else
			{
				if (c != 'L')
				{
					if (c != 'S' || !(name == "Shadowbite"))
					{
						break;
					}
					goto IL_026e;
				}
				if (!(name == "Ladonsbite"))
				{
					break;
				}
			}
			RollHawksEye(brd);
			break;
		}
		case 12:
			switch (name[0])
			{
			case 'C':
				if (name == "Caustic Bite")
				{
					ApplyDot(brd, recordHit, caustic: true);
					RollHawksEye(brd);
				}
				break;
			case 'B':
				if (name == "Battle Voice")
				{
					brd.ApplyStatus("Battle Voice", 20.0, 1, 1.0, 0.0, 0.2);
				}
				break;
			case 'A':
				if (name == "Army's Paeon")
				{
					StartSong(brd, Song.Paeon);
				}
				break;
			}
			break;
		case 9:
			switch (name[0])
			{
			case 'S':
				if (name == "Stormbite")
				{
					ApplyDot(brd, recordHit, caustic: false);
					RollHawksEye(brd);
				}
				break;
			case 'I':
				if (name == "Iron Jaws")
				{
					ApplyDot(brd, recordHit, caustic: true);
					ApplyDot(brd, recordHit, caustic: false);
					RollHawksEye(brd);
				}
				break;
			}
			break;
		case 14:
			switch (name[2])
			{
			case 's':
				if (name == "Resonant Arrow")
				{
					brd.RemoveStatus("Resonant Arrow Ready");
				}
				break;
			case 'd':
				if (!(name == "Radiant Encore"))
				{
					if (name == "Radiant Finale")
					{
						brd.EncoreCoda = brd.Coda.Count;
						brd.Coda.Clear();
						brd.ApplyStatus("Radiant Finale", 20.0, 1, BardData.RadiantFinaleMulti(brd.EncoreCoda));
						brd.ApplyStatus("Radiant Encore Ready", 30.0);
					}
				}
				else
				{
					brd.RemoveStatus("Radiant Encore Ready");
				}
				break;
			case 'p':
				if (name == "Empyreal Arrow" && brd.CurrentSong != Song.None)
				{
					GrantRepertoire(brd);
				}
				break;
			case 'g':
				if (name == "Raging Strikes")
				{
					brd.ApplyStatus("Raging Strikes", 20.0, 1, 1.15);
				}
				break;
			}
			break;
		case 13:
			switch (name[0])
			{
			case 'P':
				if (name == "Pitch Perfect")
				{
					brd.PitchPerfectStacks = 0;
				}
				break;
			case 'M':
				if (name == "Mage's Ballad")
				{
					StartSong(brd, Song.Ballad);
				}
				break;
			}
			break;
		case 15:
			if (!(name == "Refulgent Arrow"))
			{
				break;
			}
			goto IL_026e;
		case 11:
			if (name == "Blast Arrow")
			{
				brd.RemoveStatus("Blast Arrow Ready");
			}
			break;
		case 7:
			if (name == "Barrage")
			{
				brd.ApplyStatus("Barrage", 10.0);
				brd.ApplyStatus("Resonant Arrow Ready", 30.0);
			}
			break;
		case 21:
			if (name == "The Wanderer's Minuet")
			{
				StartSong(brd, Song.Minuet);
			}
			break;
		case 8:
		case 16:
		case 17:
		case 18:
		case 19:
		case 20:
			break;
			IL_026e:
			if (brd.HasStatus("Barrage"))
			{
				brd.RemoveStatus("Barrage");
			}
			else
			{
				brd.RemoveStatus("Hawk's Eye");
			}
			break;
		}
	}

	private static void ApplyDot(BardState brd, HitRecorder recordHit, bool caustic)
	{
		double expiresAt = (caustic ? brd.CausticExpiresAt : brd.StormExpiresAt);
		double num = Math.Max(0.0, expiresAt - brd.Time);
		int alreadyPaid = (int)Math.Round(num / 3.0);
		int ticks = Math.Max(0, 15 - alreadyPaid);
		if (caustic)
		{
			brd.CausticExpiresAt = brd.Time + 45.0;
			recordHit("Caustic Bite (DOT)", ticks * 20);
		}
		else
		{
			brd.StormExpiresAt = brd.Time + 45.0;
			recordHit("Stormbite (DOT)", ticks * 25);
		}
		if (num <= 1E-09)
		{
			brd.Count("dot.applied");
		}
	}

	private static void RollHawksEye(BardState brd)
	{
		brd.HawksEyeCharge += 0.35;
		if (!(brd.HawksEyeCharge < 1.0))
		{
			brd.HawksEyeCharge -= 1.0;
			if (brd.HasStatus("Hawk's Eye"))
			{
				brd.Count("hawkseye.overwritten");
			}
			brd.ApplyStatus("Hawk's Eye", 30.0);
		}
	}

	private static void StartSong(BardState brd, Song song)
	{
		Song currentSong = brd.CurrentSong;
		brd.CurrentSong = song;
		brd.SongStartedAt = brd.Time;
		brd.NextRepertoireAt = brd.Time + 3.75;
		brd.Coda.Add(song);
		if (currentSong == Song.Paeon && brd.PaeonStacks > 0)
		{
			brd.MuseHaste = BardData.MuseHasteFor(brd.PaeonStacks);
			brd.ApplyStatus("Army's Muse", 10.0);
		}
		brd.PitchPerfectStacks = ((song == Song.Minuet) ? brd.PitchPerfectStacks : 0);
		brd.PaeonStacks = 0;
	}

	private static void AdvanceSong(BardState brd)
	{
		if (brd.CurrentSong == Song.None)
		{
			return;
		}
		if (brd.Time >= brd.SongStartedAt + 45.0)
		{
			brd.CurrentSong = Song.None;
			brd.NextRepertoireAt = double.PositiveInfinity;
			brd.PaeonStacks = 0;
			brd.PitchPerfectStacks = 0;
		}
		else
		{
			while (brd.Time + 1E-09 >= brd.NextRepertoireAt)
			{
				GrantRepertoire(brd);
				brd.NextRepertoireAt += 3.75;
			}
		}
	}

	private static void GrantRepertoire(BardState brd)
	{
		brd.GainSoulVoice();
		brd.Count("repertoire");
		switch (brd.CurrentSong)
		{
		case Song.Minuet:
			if (brd.PitchPerfectStacks >= 3)
			{
				brd.Count("pitchperfect.overcapped");
			}
			else
			{
				brd.PitchPerfectStacks++;
			}
			break;
		case Song.Ballad:
			brd.Cooldown("Heartbreak Shot").Reduce(7.5, brd.Time);
			break;
		case Song.Paeon:
			if (brd.PaeonStacks < 4)
			{
				brd.PaeonStacks++;
			}
			break;
		}
	}
}
