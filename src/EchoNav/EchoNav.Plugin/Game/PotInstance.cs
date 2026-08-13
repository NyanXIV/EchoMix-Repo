namespace EchoNav.Game;

public readonly record struct PotInstance(int Visit)
{
	public bool Matches(Configuration configuration)
	{
		return configuration.PotLastSpawnVisit == Visit;
	}

	public void StampOnto(Configuration configuration)
	{
		configuration.PotLastSpawnVisit = Visit;
	}
}
