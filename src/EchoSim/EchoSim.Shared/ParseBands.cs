namespace EchoSim.Shared;

public static class ParseBands
{
	public static readonly (double Min, string Name, byte R, byte G, byte B)[] Bands = new(double, string, byte, byte, byte)[7]
	{
		(100.0, "Gold", 229, 204, 128),
		(99.0, "Pink", 226, 104, 168),
		(95.0, "Orange", byte.MaxValue, 128, 0),
		(75.0, "Purple", 163, 53, 238),
		(50.0, "Blue", 0, 112, 221),
		(25.0, "Green", 30, byte.MaxValue, 0),
		(0.0, "Grey", 102, 102, 102)
	};

	public static (double Min, string Name, byte R, byte G, byte B) For(double percent)
	{
		(double, string, byte, byte, byte)[] bands = Bands;
		for (int i = 0; i < bands.Length; i++)
		{
			(double, string, byte, byte, byte) band = bands[i];
			if (percent >= band.Item1)
			{
				return band;
			}
		}
		return Bands[^1];
	}
}
