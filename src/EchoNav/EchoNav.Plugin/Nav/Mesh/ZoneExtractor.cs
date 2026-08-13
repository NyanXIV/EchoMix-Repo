using System;
using System.Collections.Generic;
using System.Numerics;
using Lumina;
using Lumina.Data;
using Lumina.Data.Files;
using Lumina.Data.Files.Pcb;
using Lumina.Data.Parsing;
using Lumina.Data.Parsing.Layer;

namespace EchoNav.Nav.Mesh;

public sealed class ZoneExtractor(GameData data)
{
	private readonly Dictionary<string, PcbResourceFile?> pcbCache = new Dictionary<string, PcbResourceFile>();

	private readonly Dictionary<string, SgbFile?> sgbCache = new Dictionary<string, SgbFile>();

	private readonly Dictionary<string, MdlFile?> modelCache = new Dictionary<string, MdlFile>();

	private const int MaxDepth = 8;

	public int Placements { get; private set; }

	public int SharedGroups { get; private set; }

	public int MissingCollision { get; private set; }

	public int Boxes { get; private set; }

	public int Unreadable { get; private set; }

	private T? TryGet<T>(string path) where T : FileResource
	{
		try
		{
			return data.GetFile<T>(path);
		}
		catch (Exception)
		{
			Unreadable++;
			return default(T);
		}
	}

	public void AppendLayerFile(string path, TriangleMesh mesh)
	{
		//IL_0019: Unknown result type (might be due to invalid IL or missing references)
		//IL_001e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0020: Unknown result type (might be due to invalid IL or missing references)
		LgbFile lgb = TryGet<LgbFile>(path);
		if (lgb != null)
		{
			Layer[] layers = lgb.Layers;
			foreach (Layer layer in layers)
			{
				AppendInstances(layer.InstanceObjects, Matrix4x4.Identity, mesh, 0);
			}
		}
	}

	private void AppendInstances(InstanceObject[] instances, Matrix4x4 parent, TriangleMesh mesh, int depth)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0050: Unknown result type (might be due to invalid IL or missing references)
		//IL_0051: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Invalid comparison between Unknown and I4
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		foreach (InstanceObject val in instances)
		{
			Matrix4x4 transform = ComposeTransform(val.Transform) * parent;
			IInstanceObject val2 = val.Object;
			if (!(val2 is BGInstanceObject bg))
			{
				if (val2 is SharedGroupInstanceObject group)
				{
					AppendSharedGroup(group.AssetPath, transform, mesh, depth);
				}
			}
			else if ((int)bg.CollisionType == 2)
			{
				AppendBox(bg.AssetPath, transform, mesh);
			}
			else
			{
				AppendCollision(bg.CollisionAssetPath, transform, mesh);
			}
		}
	}

	private void AppendCollision(string? path, Matrix4x4 transform, TriangleMesh mesh)
	{
		if (!string.IsNullOrEmpty(path))
		{
			if (!pcbCache.TryGetValue(path, out PcbResourceFile pcb))
			{
				pcb = (pcbCache[path] = TryGet<PcbResourceFile>(path));
			}
			if (pcb == null)
			{
				MissingCollision++;
				return;
			}
			Placements++;
			PcbReader.Append(pcb, transform, mesh);
		}
	}

	private void AppendBox(string? modelPath, Matrix4x4 transform, TriangleMesh mesh)
	{
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_004b: Unknown result type (might be due to invalid IL or missing references)
		//IL_005a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		if (string.IsNullOrEmpty(modelPath))
		{
			return;
		}
		if (!modelCache.TryGetValue(modelPath, out MdlFile model))
		{
			model = (modelCache[modelPath] = TryGet<MdlFile>(modelPath));
		}
		if (model == null)
		{
			return;
		}
		BoundingBoxStruct bounds = model.BoundingBoxes;
		Vector3 min = new Vector3(bounds.Min[0], bounds.Min[1], bounds.Min[2]);
		Vector3 max = new Vector3(bounds.Max[0], bounds.Max[1], bounds.Max[2]);
		if (!(max.X - min.X < 0.01f) || !(max.Y - min.Y < 0.01f) || !(max.Z - min.Z < 0.01f))
		{
			Boxes++;
			Vector3[] corners = new Vector3[8];
			for (int i = 0; i < 8; i++)
			{
				corners[i] = Vector3.Transform(new Vector3(((i & 1) == 0) ? min.X : max.X, ((i & 2) == 0) ? min.Y : max.Y, ((i & 4) == 0) ? min.Z : max.Z), transform);
			}
			int baseIndex = mesh.VertexCount;
			Vector3[] array = corners;
			foreach (Vector3 corner in array)
			{
				mesh.AddVertex(corner);
			}
			int[][] array2 = new int[12][]
			{
				new int[3] { 0, 2, 3 },
				new int[3] { 0, 3, 1 },
				new int[3] { 4, 5, 7 },
				new int[3] { 4, 7, 6 },
				new int[3] { 0, 1, 5 },
				new int[3] { 0, 5, 4 },
				new int[3] { 2, 6, 7 },
				new int[3] { 2, 7, 3 },
				new int[3] { 0, 4, 6 },
				new int[3] { 0, 6, 2 },
				new int[3] { 1, 3, 7 },
				new int[3] { 1, 7, 5 }
			};
			foreach (int[] face in array2)
			{
				mesh.AddTriangle(baseIndex + face[0], baseIndex + face[1], baseIndex + face[2]);
			}
		}
	}

	private void AppendSharedGroup(string? path, Matrix4x4 transform, TriangleMesh mesh, int depth)
	{
		//IL_0054: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		//IL_006c: Unknown result type (might be due to invalid IL or missing references)
		//IL_006f: Unknown result type (might be due to invalid IL or missing references)
		if (string.IsNullOrEmpty(path) || depth >= 8)
		{
			return;
		}
		if (!sgbCache.TryGetValue(path, out SgbFile sgb))
		{
			sgb = (sgbCache[path] = TryGet<SgbFile>(path));
		}
		if (sgb == null)
		{
			return;
		}
		SharedGroups++;
		LayerGroup[] layerGroups = sgb.LayerGroups;
		for (int i = 0; i < layerGroups.Length; i++)
		{
			Layer[] layers = layerGroups[i].Layers;
			foreach (Layer layer in layers)
			{
				AppendInstances(layer.InstanceObjects, transform, mesh, depth + 1);
			}
		}
	}

	private static Matrix4x4 ComposeTransform(Transformation transform)
	{
		//IL_0000: Unknown result type (might be due to invalid IL or missing references)
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0006: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Unknown result type (might be due to invalid IL or missing references)
		//IL_0008: Unknown result type (might be due to invalid IL or missing references)
		//IL_000d: Unknown result type (might be due to invalid IL or missing references)
		//IL_000e: Unknown result type (might be due to invalid IL or missing references)
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0014: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_001b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		Vector3 scale = transform.Scale;
		Vector3 rotation = transform.Rotation;
		Vector3 translation = transform.Translation;
		return Matrix4x4.CreateScale(scale.X, scale.Y, scale.Z) * Matrix4x4.CreateRotationX(rotation.X) * Matrix4x4.CreateRotationY(rotation.Y) * Matrix4x4.CreateRotationZ(rotation.Z) * Matrix4x4.CreateTranslation(translation.X, translation.Y, translation.Z);
	}
}
