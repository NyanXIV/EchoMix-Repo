using System;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Ninja;

public sealed class NinjaState : SimState
{
	public int Ninki { get; set; }

	public int Kazematoi { get; set; }

	public int TcjStep { get; set; }

	public void GainNinki(int amount)
	{
		int wasted = Math.Max(0, Ninki + amount - 100);
		if (wasted > 0)
		{
			Count("ninki.overcapped", wasted);
		}
		Ninki = Math.Min(100, Ninki + amount);
	}

	public void SpendNinki(int amount)
	{
		Ninki = Math.Max(0, Ninki - amount);
	}

	public void GainKazematoi(int amount)
	{
		int wasted = Math.Max(0, Kazematoi + amount - 5);
		if (wasted > 0)
		{
			Count("kazematoi.overcapped", wasted);
		}
		Kazematoi = Math.Min(5, Kazematoi + amount);
	}

	public override SimState Clone()
	{
		NinjaState copy = new NinjaState
		{
			Ninki = Ninki,
			Kazematoi = Kazematoi,
			TcjStep = TcjStep
		};
		CopyInto(copy);
		return copy;
	}
}
