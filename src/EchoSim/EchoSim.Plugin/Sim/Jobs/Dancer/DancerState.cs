using System;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Dancer;

public sealed class DancerState : SimState
{
	public double SymmetryCharge;

	public double FlowCharge;

	public double FeatherCharge;

	public double FanDanceCharge;

	public int Esprit { get; set; }

	public int Feathers { get; set; }

	public int StepsRemaining { get; set; }

	public bool DancingTechnical { get; set; }

	public bool FinishReady { get; set; }

	public double ExternalEsprit { get; set; }

	public double ExternalEspritCollectedAt { get; set; }

	public void GainEsprit(int amount)
	{
		int room = 100 - Esprit;
		if (amount > room)
		{
			Count("esprit.overcapped", amount - room);
		}
		Esprit = Math.Min(100, Esprit + amount);
	}

	public void GainFeather()
	{
		if (Feathers >= 4)
		{
			Count("feather.overcapped");
		}
		else
		{
			Feathers++;
		}
	}

	public override SimState Clone()
	{
		DancerState copy = new DancerState
		{
			Esprit = Esprit,
			Feathers = Feathers,
			StepsRemaining = StepsRemaining,
			DancingTechnical = DancingTechnical,
			FinishReady = FinishReady,
			SymmetryCharge = SymmetryCharge,
			FlowCharge = FlowCharge,
			FeatherCharge = FeatherCharge,
			FanDanceCharge = FanDanceCharge,
			ExternalEsprit = ExternalEsprit,
			ExternalEspritCollectedAt = ExternalEspritCollectedAt
		};
		CopyInto(copy);
		return copy;
	}
}
