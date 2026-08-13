using System;
using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Pictomancer;

public sealed class PictomancerState : SimState
{
	public int PaletteGauge { get; set; }

	public int WhitePaint { get; set; }

	public int BlackPaint { get; set; }

	public int AetherhueIndex { get; set; }

	public int SubtractiveIndex { get; set; }

	public int HammerIndex { get; set; }

	public bool CreatureCanvas { get; set; }

	public bool WeaponCanvas { get; set; }

	public bool LandscapeCanvas { get; set; }

	public int MusesSpent { get; set; }

	public bool MoogleReady { get; set; }

	public bool MadeenReady { get; set; }

	public void GainPalette(int amount)
	{
		int room = 100 - PaletteGauge;
		if (amount > room)
		{
			Count("palette.overcapped", amount - room);
		}
		PaletteGauge = Math.Min(100, PaletteGauge + amount);
	}

	public void GainWhitePaint()
	{
		if (WhitePaint >= 5)
		{
			Count("whitepaint.overcapped");
		}
		else
		{
			WhitePaint++;
		}
	}

	public override SimState Clone()
	{
		PictomancerState copy = new PictomancerState
		{
			PaletteGauge = PaletteGauge,
			WhitePaint = WhitePaint,
			BlackPaint = BlackPaint,
			AetherhueIndex = AetherhueIndex,
			SubtractiveIndex = SubtractiveIndex,
			HammerIndex = HammerIndex,
			CreatureCanvas = CreatureCanvas,
			WeaponCanvas = WeaponCanvas,
			LandscapeCanvas = LandscapeCanvas,
			MusesSpent = MusesSpent,
			MoogleReady = MoogleReady,
			MadeenReady = MadeenReady
		};
		CopyInto(copy);
		return copy;
	}
}
