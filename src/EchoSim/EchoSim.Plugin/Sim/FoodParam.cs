using System;

namespace EchoSim.Sim;

public readonly record struct FoodParam(SubStat Stat, int Percent, int Cap)
{
	public int BonusFor(int gearStat)
	{
		return Math.Min(Cap, (int)Math.Floor((double)gearStat * ((double)Percent / 100.0)));
	}
}
