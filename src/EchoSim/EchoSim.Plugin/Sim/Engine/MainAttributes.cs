namespace EchoSim.Sim.Engine;

public static class MainAttributes
{
	public static bool UsesSpellSpeed(this MainAttribute attribute)
	{
		if ((uint)(attribute - 2) <= 1u)
		{
			return true;
		}
		return false;
	}
}
