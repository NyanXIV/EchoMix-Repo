using System;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Reaper;

public sealed class ReaperState : SimState
{
	public int Soul { get; set; }

	public int Shroud { get; set; }

	public int LemureShroud { get; set; }

	public int VoidShroud { get; set; }

	public void GainSoul(int amount)
	{
		int room = 100 - Soul;
		if (amount > room)
		{
			Count("soul.overcapped", amount - room);
		}
		Soul = Math.Min(100, Soul + amount);
	}

	public void GainShroud(int amount)
	{
		int room = 100 - Shroud;
		if (amount > room)
		{
			Count("shroud.overcapped", amount - room);
		}
		Shroud = Math.Min(100, Shroud + amount);
	}

	public override SimState Clone()
	{
		ReaperState copy = new ReaperState
		{
			Soul = Soul,
			Shroud = Shroud,
			LemureShroud = LemureShroud,
			VoidShroud = VoidShroud
		};
		CopyInto(copy);
		return copy;
	}
}
