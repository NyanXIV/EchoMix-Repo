using System.Numerics;
using Lumina.Data.Files.Pcb;
using Lumina.Data.Parsing;

namespace EchoNav.Nav.Mesh;

public static class PcbReader
{
	public static void Append(PcbResourceFile file, Matrix4x4 transform, TriangleMesh mesh)
	{
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		foreach (ResourceNode child in file.Nodes.Children)
		{
			Append(child, transform, mesh);
		}
	}

	private static void Append(ResourceNode node, Matrix4x4 transform, TriangleMesh mesh)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d6: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_004f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_0077: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_0089: Unknown result type (might be due to invalid IL or missing references)
		//IL_008d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a3: Unknown result type (might be due to invalid IL or missing references)
		Vector3[] vertices = node.Vertices;
		if (vertices != null && vertices.Length > 0)
		{
			Polygon[] polygons = node.Polygons;
			if (polygons != null && polygons.Length > 0)
			{
				int baseIndex = mesh.VertexCount;
				vertices = node.Vertices;
				foreach (Vector3 vertex in vertices)
				{
					mesh.AddVertex(Vector3.Transform(new Vector3(vertex.X, vertex.Y, vertex.Z), transform));
				}
				polygons = node.Polygons;
				foreach (Polygon polygon in polygons)
				{
					mesh.AddTriangle(baseIndex + polygon.VertexIndex[0], baseIndex + polygon.VertexIndex[1], baseIndex + polygon.VertexIndex[2]);
				}
			}
		}
		if (node.Children == null)
		{
			return;
		}
		foreach (ResourceNode child in node.Children)
		{
			Append(child, transform, mesh);
		}
	}
}
