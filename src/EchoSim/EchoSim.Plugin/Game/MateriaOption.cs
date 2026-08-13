using EchoSim.Sim;

namespace EchoSim.Game;

public readonly record struct MateriaOption(uint MateriaRowId, int Grade, SubStat Stat, int Value, string Name, uint IconId)
{
	public int Encoded => (int)(MateriaRowId * 100) + Grade;

	public static (uint RowId, int Grade) Decode(int encoded)
	{
		return (RowId: (uint)(encoded / 100), Grade: encoded % 100);
	}
}
