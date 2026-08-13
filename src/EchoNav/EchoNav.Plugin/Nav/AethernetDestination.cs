using System.Numerics;

namespace EchoNav.Nav;

public sealed record AethernetDestination(uint RowId, string Name, Vector3 Position, bool IsMainAetheryte, uint AetheryteTerritory, uint LevelTerritory);
