using System.Collections.Generic;
using System.Numerics;

namespace EchoNav.Nav.Mesh;

public sealed class TriangleMesh
{
	private readonly List<Vector3> vertices = new List<Vector3>();

	private readonly List<(int A, int B, int C)> triangles = new List<(int, int, int)>();

	public int VertexCount => vertices.Count;

	public int TriangleCount => triangles.Count;

	public IReadOnlyList<Vector3> Vertices => vertices;

	public IReadOnlyList<(int A, int B, int C)> Triangles => triangles;

	public Vector3 Min { get; private set; } = new Vector3(float.MaxValue);

	public Vector3 Max { get; private set; } = new Vector3(float.MinValue);

	public string Extent
	{
		get
		{
			if (VertexCount != 0)
			{
				return $"x {Min.X,9:F1}..{Max.X,-9:F1} y {Min.Y,8:F1}..{Max.Y,-8:F1} z {Min.Z,9:F1}..{Max.Z,-9:F1}";
			}
			return "empty";
		}
	}

	public void AddVertex(Vector3 vertex)
	{
		vertices.Add(vertex);
		Min = Vector3.Min(Min, vertex);
		Max = Vector3.Max(Max, vertex);
	}

	public void AddTriangle(int a, int b, int c)
	{
		triangles.Add((a, b, c));
	}

	public TriangleMesh Clip(Vector3 min, Vector3 max)
	{
		TriangleMesh clipped = new TriangleMesh();
		Dictionary<int, int> remapped = new Dictionary<int, int>();
		foreach (var (a, b, c) in triangles)
		{
			if (Inside(vertices[a], min, max) || Inside(vertices[b], min, max) || Inside(vertices[c], min, max))
			{
				clipped.AddTriangle(Remap(a), Remap(b), Remap(c));
			}
		}
		return clipped;
		int Remap(int index)
		{
			if (remapped.TryGetValue(index, out var existing))
			{
				return existing;
			}
			int added = clipped.VertexCount;
			clipped.AddVertex(vertices[index]);
			remapped[index] = added;
			return added;
		}
	}

	private static bool Inside(Vector3 point, Vector3 min, Vector3 max)
	{
		if (point.X >= min.X && point.X <= max.X && point.Y >= min.Y && point.Y <= max.Y && point.Z >= min.Z)
		{
			return point.Z <= max.Z;
		}
		return false;
	}
}
