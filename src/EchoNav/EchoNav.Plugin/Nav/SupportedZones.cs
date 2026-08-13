namespace EchoNav.Nav;

public static class SupportedZones
{
	public const uint NorthHorn = 1346u;

	public const string SupportedName = "Occult Crescent: North Horn";

	public static bool Supports(uint territory)
	{
		return territory == 1346;
	}
}
