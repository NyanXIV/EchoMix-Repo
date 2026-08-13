using System.Numerics;

namespace EchoNav.Nav;

public sealed class KnownAetheryte
{
	public uint DataId { get; set; }

	public string Name { get; set; } = string.Empty;

	public string AethernetName { get; set; } = string.Empty;

	public Vector3 Position { get; set; }

	public string DisplayName
	{
		get
		{
			if (!string.IsNullOrEmpty(AethernetName))
			{
				return AethernetName;
			}
			return Name;
		}
	}
}
