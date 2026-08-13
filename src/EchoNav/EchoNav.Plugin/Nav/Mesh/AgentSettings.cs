namespace EchoNav.Nav.Mesh;

public sealed record AgentSettings
{
	public float CellSize { get; init; } = 0.3f;

	public float CellHeight { get; init; } = 0.2f;

	public float AgentHeight { get; init; } = 2f;

	public float AgentRadius { get; init; } = 0.5f;

	public float AgentMaxClimb { get; init; } = 0.8f;

	public float AgentMaxSlope { get; init; } = 55f;

	public int TileSize { get; init; } = 128;

	public int VertsPerPolygon { get; init; } = 6;

	public bool FilterLedgeSpans { get; init; } = true;

	public override string ToString()
	{
		return $"cell {CellSize}, radius {AgentRadius}, climb {AgentMaxClimb}, slope {AgentMaxSlope:F0}deg, ledge filter {(FilterLedgeSpans ? "on" : "off")}";
	}
}
