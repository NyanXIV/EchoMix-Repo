using System;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Samurai;

public sealed class SamuraiState : SimState
{
	public int Kenki { get; set; }

	public int Meditation { get; set; }

	public bool Setsu { get; set; }

	public bool Getsu { get; set; }

	public bool Ka { get; set; }

	public int SenCount => (Setsu ? 1 : 0) + (Getsu ? 1 : 0) + (Ka ? 1 : 0);

	public double HiganbanaExpiresAt { get; set; }

	public double FugetsuExpiresAt { get; set; }

	public double FukaExpiresAt { get; set; }

	public void TrackBuff(string name, double expiresAt)
	{
		if (expiresAt > 0.0 && base.Time > expiresAt)
		{
			Count(name + ".lapsed", base.Time - expiresAt);
		}
	}

	public void GainKenki(int amount)
	{
		int room = 100 - Kenki;
		if (amount > room)
		{
			Count("kenki.overcapped", amount - room);
		}
		Kenki = Math.Min(100, Kenki + amount);
	}

	public void GainMeditation()
	{
		if (Meditation >= 3)
		{
			Count("meditation.overcapped");
		}
		else
		{
			Meditation++;
		}
	}

	public void OpenSen(string which)
	{
		if ((which == "Setsu") ? Setsu : ((!(which == "Getsu")) ? Ka : Getsu))
		{
			Count("sen.wasted." + which);
		}
		if (!(which == "Setsu"))
		{
			if (which == "Getsu")
			{
				Getsu = true;
			}
			else
			{
				Ka = true;
			}
		}
		else
		{
			Setsu = true;
		}
	}

	public void ClearSen()
	{
		Setsu = false;
		Getsu = false;
		Ka = false;
	}

	public override SimState Clone()
	{
		SamuraiState copy = new SamuraiState
		{
			Kenki = Kenki,
			Meditation = Meditation,
			Setsu = Setsu,
			Getsu = Getsu,
			Ka = Ka,
			HiganbanaExpiresAt = HiganbanaExpiresAt,
			FugetsuExpiresAt = FugetsuExpiresAt,
			FukaExpiresAt = FukaExpiresAt
		};
		CopyInto(copy);
		return copy;
	}
}
