namespace EchoSim.Sim;

public readonly record struct AutoCritProfile(double CritShare, double DirectHitShare)
{
	public bool IsEmpty
	{
		get
		{
			if (CritShare <= 0.0)
			{
				return DirectHitShare <= 0.0;
			}
			return false;
		}
	}
}
