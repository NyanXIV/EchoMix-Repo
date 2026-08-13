using System;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.BlackMage;

public sealed class BlackMageState : SimState
{
	public int Mp { get; set; } = 10000;

	public int AstralFire { get; set; }

	public int UmbralIce { get; set; }

	public int UmbralHearts { get; set; }

	public int AstralSoul { get; set; }

	public int Polyglot { get; set; }

	public bool ParadoxReady { get; set; }

	public double NextMpTickAt { get; set; } = 3.0;

	public double NextPolyglotAt { get; set; } = 30.0;

	public double DotExpiresAt { get; set; }

	public bool InAstralFire => AstralFire > 0;

	public bool InUmbralIce => UmbralIce > 0;

	public void AdvanceResources(double time)
	{
		while (NextMpTickAt <= time + 1E-09)
		{
			int perTick = ((!InAstralFire) ? BlackMageData.UmbralIceMpPerTick[UmbralIce] : 0);
			GainMp(perTick);
			NextMpTickAt += 3.0;
		}
		while (NextPolyglotAt <= time + 1E-09)
		{
			if (InAstralFire || InUmbralIce)
			{
				GainPolyglot();
			}
			NextPolyglotAt += 30.0;
		}
	}

	public void GainMp(int amount)
	{
		int room = 10000 - Mp;
		if (amount > room)
		{
			Count("mp.overcapped", amount - room);
		}
		Mp = Math.Min(10000, Mp + amount);
	}

	public void GainPolyglot()
	{
		if (Polyglot >= 3)
		{
			Count("polyglot.overcapped");
		}
		else
		{
			Polyglot++;
		}
	}

	public void GainAstralSoul()
	{
		if (AstralSoul >= 6)
		{
			Count("astralsoul.overcapped");
		}
		else
		{
			AstralSoul++;
		}
	}

	public void EnterAstralFire(int stacks)
	{
		bool num = UmbralIce >= 3 && UmbralHearts >= 3;
		UmbralIce = 0;
		AstralFire = Math.Min(3, stacks);
		if (num)
		{
			ParadoxReady = true;
		}
	}

	public void EnterUmbralIce(int stacks)
	{
		if (AstralFire > 0 && AstralSoul > 0)
		{
			Count("astralsoul.lost", AstralSoul);
		}
		bool num = AstralFire >= 3;
		AstralFire = 0;
		AstralSoul = 0;
		UmbralIce = Math.Min(3, stacks);
		if (num)
		{
			ParadoxReady = true;
		}
	}

	public override SimState Clone()
	{
		BlackMageState copy = new BlackMageState
		{
			Mp = Mp,
			AstralFire = AstralFire,
			UmbralIce = UmbralIce,
			UmbralHearts = UmbralHearts,
			AstralSoul = AstralSoul,
			Polyglot = Polyglot,
			ParadoxReady = ParadoxReady,
			NextMpTickAt = NextMpTickAt,
			NextPolyglotAt = NextPolyglotAt,
			DotExpiresAt = DotExpiresAt
		};
		CopyInto(copy);
		return copy;
	}
}
