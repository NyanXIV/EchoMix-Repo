using System;

namespace EchoSim.Sim.Engine;

public sealed class CooldownState
{
	private double nextChargeAt;

	private double fullSince;

	public int MaxCharges { get; }

	public double Recast { get; }

	public int Charges { get; private set; }

	public double CappedSeconds { get; private set; }

	public CooldownState(double recast, int maxCharges)
	{
		Recast = recast;
		MaxCharges = maxCharges;
		Charges = maxCharges;
		nextChargeAt = 0.0;
		fullSince = 0.0;
	}

	private CooldownState(CooldownState other)
	{
		Recast = other.Recast;
		MaxCharges = other.MaxCharges;
		Charges = other.Charges;
		nextChargeAt = other.nextChargeAt;
		fullSince = other.fullSince;
		CappedSeconds = other.CappedSeconds;
	}

	public CooldownState Clone()
	{
		return new CooldownState(this);
	}

	private void Refresh(double time)
	{
		while (Charges < MaxCharges && time >= nextChargeAt - 1E-09)
		{
			if (Charges + 1 == MaxCharges)
			{
				fullSince = nextChargeAt;
			}
			Charges++;
			nextChargeAt += Recast;
		}
	}

	public double ReadyAt(double time)
	{
		Refresh(time);
		if (Charges <= 0)
		{
			return nextChargeAt;
		}
		return time;
	}

	public int ChargesAt(double time)
	{
		Refresh(time);
		return Charges;
	}

	public void Use(double time)
	{
		Refresh(time);
		if (Charges == MaxCharges)
		{
			CappedSeconds += Math.Max(0.0, time - fullSince);
			nextChargeAt = time + Recast;
		}
		Charges--;
	}

	public void Reduce(double seconds, double time)
	{
		Refresh(time);
		if (Charges < MaxCharges)
		{
			nextChargeAt -= seconds;
			Refresh(time);
			if (Charges >= MaxCharges && nextChargeAt < time)
			{
				nextChargeAt = time;
			}
		}
	}

	public void Reset()
	{
		Charges = MaxCharges;
		nextChargeAt = 0.0;
	}
}
