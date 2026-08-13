using System;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.DarkKnight;

public sealed class DarkKnightState : SimState
{
	private double mp = 10000.0;

	private double mpSettledAt;

	public int Blood { get; set; }

	public string? LastDeliriumAction { get; set; }

	public double DeliriumChainExpiresAt { get; set; }

	public bool IsDeliriumReady(ActionDef action)
	{
		if (action.ComboFrom != null && LastDeliriumAction == action.ComboFrom)
		{
			return DeliriumChainExpiresAt > base.Time + 1E-09;
		}
		return false;
	}

	public void AdvanceDeliriumChain(ActionDef action)
	{
		LastDeliriumAction = action.Name;
		DeliriumChainExpiresAt = base.Time + 30.0;
	}

	public void BreakDeliriumChain()
	{
		LastDeliriumAction = null;
		DeliriumChainExpiresAt = 0.0;
	}

	public double MpAt(double time)
	{
		return Math.Min(10000.0, mp + Math.Max(0.0, time - mpSettledAt) * 66.66666666666667);
	}

	public void SpendMp(double amount, double time)
	{
		double available = MpAt(time);
		double uncapped = mp + Math.Max(0.0, time - mpSettledAt) * 66.66666666666667;
		if (uncapped > 10000.0)
		{
			Count("mp.overcapped", uncapped - 10000.0);
		}
		mp = available - amount;
		mpSettledAt = time;
	}

	public void GainMp(int amount, double time)
	{
		SpendMp(-amount, time);
	}

	public void GainBlood(int amount)
	{
		int wasted = Math.Max(0, Blood + amount - 100);
		if (wasted > 0)
		{
			Count("blood.overcapped", wasted);
		}
		Blood = Math.Min(100, Blood + amount);
	}

	public override SimState Clone()
	{
		DarkKnightState copy = new DarkKnightState
		{
			Blood = Blood,
			mp = mp,
			mpSettledAt = mpSettledAt
		};
		CopyInto(copy);
		copy.LastDeliriumAction = LastDeliriumAction;
		copy.DeliriumChainExpiresAt = DeliriumChainExpiresAt;
		return copy;
	}
}
