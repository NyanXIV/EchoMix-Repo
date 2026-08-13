using System;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Machinist;

public sealed class MachinistState : SimState
{
	public int Heat { get; set; }

	public int Battery { get; set; }

	public int WildfireStacks { get; set; }

	public double WildfireEndsAt { get; set; }

	public void GainHeat(int amount)
	{
		int room = 100 - Heat;
		if (amount > room)
		{
			Count("heat.overcapped", amount - room);
		}
		Heat = Math.Min(100, Heat + amount);
	}

	public void GainBattery(int amount)
	{
		int room = 100 - Battery;
		if (amount > room)
		{
			Count("battery.overcapped", amount - room);
		}
		Battery = Math.Min(100, Battery + amount);
	}

	public override SimState Clone()
	{
		MachinistState copy = new MachinistState
		{
			Heat = Heat,
			Battery = Battery,
			WildfireStacks = WildfireStacks,
			WildfireEndsAt = WildfireEndsAt
		};
		CopyInto(copy);
		return copy;
	}
}
