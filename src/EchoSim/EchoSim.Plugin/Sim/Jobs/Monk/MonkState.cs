using System;
using System.Collections.Generic;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Monk;

public sealed class MonkState : SimState
{
	public int Chakra { get; set; }

	public List<BeastChakra> Beast { get; } = new List<BeastChakra>();

	public bool LunarNadi { get; set; }

	public bool SolarNadi { get; set; }

	public int ChakraCap
	{
		get
		{
			if (!HasStatus("Brotherhood"))
			{
				return 5;
			}
			return 10;
		}
	}

	public void GainChakra(int amount = 1)
	{
		int wasted = Math.Max(0, Chakra + amount - ChakraCap);
		if (wasted > 0)
		{
			Count("chakra.overcapped", wasted);
		}
		Chakra = Math.Min(ChakraCap, Chakra + amount);
	}

	public void SpendChakra(int amount)
	{
		Chakra = Math.Max(0, Chakra - amount);
	}

	public override SimState Clone()
	{
		MonkState copy = new MonkState
		{
			Chakra = Chakra,
			LunarNadi = LunarNadi,
			SolarNadi = SolarNadi
		};
		copy.Beast.AddRange(Beast);
		CopyInto(copy);
		return copy;
	}
}
