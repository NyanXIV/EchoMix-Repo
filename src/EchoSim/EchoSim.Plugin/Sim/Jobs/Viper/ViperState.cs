using System;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Viper;

public sealed class ViperState : SimState
{
	public int SerpentOfferings { get; set; }

	public int RattlingCoil { get; set; }

	public int AnguineTribute { get; set; }

	public int FinisherCycle { get; set; }

	public string? PendingLegacy { get; set; }

	public int CoilStep { get; set; }

	public void GainOfferings(int amount)
	{
		int room = 100 - SerpentOfferings;
		if (amount > room)
		{
			Count("offerings.overcapped", amount - room);
		}
		SerpentOfferings = Math.Min(100, SerpentOfferings + amount);
	}

	public void GainCoil()
	{
		if (RattlingCoil >= 3)
		{
			Count("coil.overcapped");
		}
		else
		{
			RattlingCoil++;
		}
	}

	public override SimState Clone()
	{
		ViperState copy = new ViperState
		{
			SerpentOfferings = SerpentOfferings,
			RattlingCoil = RattlingCoil,
			AnguineTribute = AnguineTribute,
			FinisherCycle = FinisherCycle,
			PendingLegacy = PendingLegacy,
			CoilStep = CoilStep
		};
		CopyInto(copy);
		return copy;
	}
}
