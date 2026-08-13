using System;
using System.Collections.Generic;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Bard;

public sealed class BardState : SimState
{
	public Song CurrentSong { get; set; }

	public double SongStartedAt { get; set; }

	public double NextRepertoireAt { get; set; } = double.PositiveInfinity;

	public int SoulVoice { get; set; }

	public double CausticExpiresAt { get; set; }

	public double StormExpiresAt { get; set; }

	public int PitchPerfectStacks { get; set; }

	public int PaeonStacks { get; set; }

	public int MuseHaste { get; set; }

	public HashSet<Song> Coda { get; } = new HashSet<Song>();

	public int EncoreCoda { get; set; }

	public double HawksEyeCharge { get; set; }

	public void GainSoulVoice()
	{
		if (SoulVoice >= 100)
		{
			Count("soulvoice.overcapped", 5.0);
		}
		else
		{
			SoulVoice = Math.Min(100, SoulVoice + 5);
		}
	}

	public override SimState Clone()
	{
		BardState copy = new BardState
		{
			CurrentSong = CurrentSong,
			SongStartedAt = SongStartedAt,
			NextRepertoireAt = NextRepertoireAt,
			SoulVoice = SoulVoice,
			CausticExpiresAt = CausticExpiresAt,
			StormExpiresAt = StormExpiresAt,
			PitchPerfectStacks = PitchPerfectStacks,
			PaeonStacks = PaeonStacks,
			MuseHaste = MuseHaste,
			EncoreCoda = EncoreCoda,
			HawksEyeCharge = HawksEyeCharge
		};
		foreach (Song coda in Coda)
		{
			copy.Coda.Add(coda);
		}
		CopyInto(copy);
		return copy;
	}
}
