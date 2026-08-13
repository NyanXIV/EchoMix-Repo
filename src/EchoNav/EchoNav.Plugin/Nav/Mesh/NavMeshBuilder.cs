using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using DotRecast.Core.Numerics;
using DotRecast.Detour;
using DotRecast.Recast;
using DotRecast.Recast.Geom;

namespace EchoNav.Nav.Mesh;

public static class NavMeshBuilder
{
	public static DtNavMesh Build(TriangleMesh mesh, AgentSettings settings, out int tileCount, IReadOnlyList<OffMeshConnection>? connections = null, Action<string>? log = null)
	{
		if (connections == null)
		{
			connections = Array.Empty<OffMeshConnection>();
		}
		IRcInputGeomProvider geometry = ToGeometry(mesh);
		RcConfig config = Configure(settings);
		List<RcBuilderResult> list = new RcBuilder().BuildTiles(geometry, config, keepInterResults: false, buildAll: true, Environment.ProcessorCount, Task.Factory);
		RcVec3f bounds = geometry.GetMeshBoundsMin();
		RcVec3f meshBoundsMax = geometry.GetMeshBoundsMax();
		float tileWidth = (float)settings.TileSize * settings.CellSize;
		int tilesX = (int)MathF.Ceiling((meshBoundsMax.X - bounds.X) / tileWidth);
		int tilesZ = (int)MathF.Ceiling((meshBoundsMax.Z - bounds.Z) / tileWidth);
		DtNavMesh navMesh = new DtNavMesh();
		DtNavMeshParams navMeshParams = new DtNavMeshParams
		{
			orig = bounds,
			tileWidth = tileWidth,
			tileHeight = tileWidth,
			maxTiles = Math.Max(1, tilesX * tilesZ),
			maxPolys = 32768
		};
		navMesh.Init(in navMeshParams, settings.VertsPerPolygon);
		tileCount = 0;
		int rejected = 0;
		foreach (RcBuilderResult item in list)
		{
			DtMeshData data = ToTileData(item, settings, connections);
			if (data != null)
			{
				if (navMesh.AddTile(data, 0, 0L, out var _).Succeeded())
				{
					tileCount++;
				}
				else
				{
					rejected++;
				}
			}
		}
		if (rejected > 0)
		{
			log?.Invoke($"{rejected} tiles refused by the navmesh (limits: {navMeshParams.maxTiles} tiles, {navMeshParams.maxPolys} polygons)");
		}
		return navMesh;
	}

	private static RcConfig Configure(AgentSettings settings)
	{
		return new RcConfig(useTiles: true, settings.TileSize, settings.TileSize, RcConfig.CalcBorder(settings.AgentRadius, settings.CellSize), RcPartition.WATERSHED, settings.CellSize, settings.CellHeight, settings.AgentMaxSlope, settings.AgentHeight, settings.AgentRadius, settings.AgentMaxClimb, 64f * settings.CellSize * settings.CellSize, 400f * settings.CellSize * settings.CellSize, 12f, 1.3f, settings.VertsPerPolygon, 6f, 1f, filterLowHangingObstacles: true, settings.FilterLedgeSpans, filterWalkableLowHeightSpans: true, new RcAreaModification(63), buildMeshDetail: true);
	}

	private static IRcInputGeomProvider ToGeometry(TriangleMesh mesh)
	{
		float[] vertices = new float[mesh.VertexCount * 3];
		for (int i = 0; i < mesh.VertexCount; i++)
		{
			Vector3 vertex = mesh.Vertices[i];
			vertices[i * 3] = vertex.X;
			vertices[i * 3 + 1] = vertex.Y;
			vertices[i * 3 + 2] = vertex.Z;
		}
		int[] faces = new int[mesh.TriangleCount * 3];
		for (int j = 0; j < mesh.TriangleCount; j++)
		{
			var (a, b, c) = mesh.Triangles[j];
			faces[j * 3] = a;
			faces[j * 3 + 1] = b;
			faces[j * 3 + 2] = c;
		}
		return new RcSampleInputGeomProvider(vertices, faces);
	}

	private static DtMeshData? ToTileData(RcBuilderResult result, AgentSettings settings, IReadOnlyList<OffMeshConnection> connections)
	{
		RcPolyMesh polyMesh = result.Mesh;
		if (polyMesh == null || polyMesh.npolys == 0)
		{
			return null;
		}
		for (int i = 0; i < polyMesh.npolys; i++)
		{
			polyMesh.flags[i] = 1;
		}
		List<OffMeshConnection> mine = connections.Where((OffMeshConnection c) => c.From.X >= polyMesh.bmin.X && c.From.X <= polyMesh.bmax.X && c.From.Z >= polyMesh.bmin.Z && c.From.Z <= polyMesh.bmax.Z).ToList();
		return DtNavMeshBuilder.CreateNavMeshData(new DtNavMeshCreateParams
		{
			offMeshConVerts = mine.SelectMany((OffMeshConnection c) => new float[6]
			{
				c.From.X,
				c.From.Y,
				c.From.Z,
				c.To.X,
				c.To.Y,
				c.To.Z
			}).ToArray(),
			offMeshConRad = mine.Select((OffMeshConnection c) => c.Radius).ToArray(),
			offMeshConDir = mine.Select((OffMeshConnection c) => c.Bidirectional ? 1 : 0).ToArray(),
			offMeshConAreas = mine.Select((OffMeshConnection _) => 63).ToArray(),
			offMeshConFlags = mine.Select((OffMeshConnection _) => 1).ToArray(),
			offMeshConUserID = mine.Select((OffMeshConnection _, int result2) => result2).ToArray(),
			offMeshConCount = mine.Count,
			verts = polyMesh.verts,
			vertCount = polyMesh.nverts,
			polys = polyMesh.polys,
			polyAreas = polyMesh.areas,
			polyFlags = polyMesh.flags,
			polyCount = polyMesh.npolys,
			nvp = polyMesh.nvp,
			detailMeshes = result.MeshDetail?.meshes,
			detailVerts = result.MeshDetail?.verts,
			detailVertsCount = (result.MeshDetail?.nverts ?? 0),
			detailTris = result.MeshDetail?.tris,
			detailTriCount = (result.MeshDetail?.ntris ?? 0),
			walkableHeight = settings.AgentHeight,
			walkableRadius = settings.AgentRadius,
			walkableClimb = settings.AgentMaxClimb,
			bmin = polyMesh.bmin,
			bmax = polyMesh.bmax,
			cs = settings.CellSize,
			ch = settings.CellHeight,
			tileX = result.TileX,
			tileZ = result.TileZ,
			buildBvTree = true
		});
	}

	public static RcVec3f ToRc(Vector3 value)
	{
		return new RcVec3f(value.X, value.Y, value.Z);
	}
}
