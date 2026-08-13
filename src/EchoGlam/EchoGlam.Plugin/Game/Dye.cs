using System.Numerics;

namespace EchoGlam.Game;

public sealed record Dye(byte Id, string Name, Vector4 Colour)
{
	public static readonly Dye None = new Dye(0, "No dye", new Vector4(0.3f, 0.3f, 0.34f, 1f));
}
