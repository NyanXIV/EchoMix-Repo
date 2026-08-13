using System;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Warrior;

public sealed class WarriorState : SimState
{
	public int Beast { get; set; }

	public void GainBeast(int amount)
	{
		int wasted = Math.Max(0, Beast + amount - 100);
		if (wasted > 0)
		{
			Count("beast.overcapped", wasted);
		}
		Beast = Math.Min(100, Beast + amount);
	}

	public override SimState Clone()
	{
		WarriorState copy = new WarriorState
		{
			Beast = Beast
		};
		CopyInto(copy);
		return copy;
	}
}
