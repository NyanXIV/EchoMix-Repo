using EchoSim.Sim.Engine;

namespace EchoSim.Sim.Jobs.Dragoon;

public sealed class DragoonState : SimState
{
	public int Focus { get; set; }

	public bool NextLineIsBuff { get; set; } = true;

	public void GainFocus()
	{
		if (Focus >= 2)
		{
			Count("focus.overcapped");
		}
		else
		{
			Focus++;
		}
	}

	public override SimState Clone()
	{
		DragoonState copy = new DragoonState
		{
			Focus = Focus,
			NextLineIsBuff = NextLineIsBuff
		};
		CopyInto(copy);
		return copy;
	}
}
