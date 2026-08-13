using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Numerics;
using DotRecast.Core.Numerics;
using DotRecast.Detour;

namespace EchoNav.Nav;

public sealed class MeshRoutePlanner(INavMeshSource provider)
{
	public sealed record Obstacle(Vector3 Position, float Radius, bool OnlyInTheOpen = false);

	private static readonly RcVec3f SearchBox = new RcVec3f(4f, 6f, 4f);

	private static readonly RcVec3f SettleBox = new RcVec3f(0.6f, 2f, 0.6f);

	private const int MaxPolygons = 2048;

	private const int MaxRoutePoints = 512;

	private DtNavMeshQuery? query;

	private DtNavMesh? queryFor;

	private readonly DtQueryDefaultFilter filter = new DtQueryDefaultFilter();

	private const float WallClearance = 1.2f;

	private const float ObjectMargin = 1.5f;

	private const float OpenGroundClearance = 2f;

	private const float MaxBypassCorrection = 2f;

	private static readonly RcVec3f OpenGroundBox = new RcVec3f(1f, 8f, 1f);

	public Action<string>? Log { get; set; }

	public bool IsReady => provider.IsReady;

	public bool LastPlanReachedGoal { get; private set; } = true;

	public double LastPlanMs { get; private set; }

	public int LastPlanPoints { get; private set; }

	public double LastSearchMs { get; private set; }

	public IReadOnlyList<Obstacle> SolidObjects { get; set; } = Array.Empty<Obstacle>();

	private DtNavMeshQuery? Query()
	{
		DtNavMesh navMesh = provider.Mesh;
		if (navMesh == null)
		{
			return null;
		}
		if (navMesh != queryFor)
		{
			query = new DtNavMeshQuery(navMesh);
			queryFor = navMesh;
		}
		return query;
	}

	public IReadOnlyList<Vector3> Plan(Vector3 from, Vector3 destination)
	{
		Vector3[] direct = new Vector3[1] { destination };
		LastPlanReachedGoal = false;
		DtNavMeshQuery query = Query();
		if (query == null)
		{
			return direct;
		}
		Stopwatch clock = Stopwatch.StartNew();
		try
		{
			if (!Locate(query, filter, from, out var startRef, out var startPoint) || !Locate(query, filter, destination, out var endRef, out var endPoint))
			{
				return direct;
			}
			long[] polygons = new long[2048];
			int polygonCount;
			DtStatus status = query.FindPath(startRef, endRef, startPoint, endPoint, filter, polygons, out polygonCount, 2048);
			LastSearchMs = clock.Elapsed.TotalMilliseconds;
			if (!status.Succeeded() || polygonCount == 0)
			{
				return direct;
			}
			DtStraightPath[] straight = new DtStraightPath[512];
			if (!query.FindStraightPath(startPoint, endPoint, polygons, polygonCount, straight, out var pointCount, 512, 0).Succeeded() || pointCount == 0)
			{
				return direct;
			}
			List<Vector3> route = new List<Vector3>(pointCount);
			for (int i = 0; i < pointCount; i++)
			{
				RcVec3f point = straight[i].pos;
				route.Add(new Vector3(point.X, point.Y, point.Z));
			}
			LastPlanReachedGoal = polygons[polygonCount - 1] == endRef;
			if (!LastPlanReachedGoal)
			{
				route.Add(destination);
			}
			else if (route.Count > 0)
			{
				route[route.Count - 1] = destination;
			}
			EaseOffWalls(query, route);
			AvoidSolidObjects(query, route);
			LastPlanMs = clock.Elapsed.TotalMilliseconds;
			LastPlanPoints = route.Count;
			IReadOnlyList<Vector3> result;
			if (route.Count <= 0)
			{
				IReadOnlyList<Vector3> readOnlyList = direct;
				result = readOnlyList;
			}
			else
			{
				IReadOnlyList<Vector3> readOnlyList = route;
				result = readOnlyList;
			}
			return result;
		}
		catch (Exception ex)
		{
			Log?.Invoke("route planning failed, falling back to a straight line: " + ex.Message);
			return direct;
		}
	}

	private void EaseOffWalls(DtNavMeshQuery query, List<Vector3> route)
	{
		for (int i = 1; i < route.Count - 1; i++)
		{
			Vector3 point = route[i];
			if (Locate(query, filter, point, out var reference, out var onMesh) && query.FindDistanceToWall(reference, onMesh, 2.4f, filter, out var distance, out var hitPos, out var normal).Succeeded() && !(distance >= 1.2f) && !(distance <= 0f))
			{
				float push = 1.2f - distance;
				RcVec3f moved = new RcVec3f(onMesh.X + normal.X * push, onMesh.Y, onMesh.Z + normal.Z * push);
				if (query.FindNearestPoly(moved, SettleBox, filter, out var settledRef, out var settled, out var _).Succeeded() && settledRef != 0L && query.FindDistanceToWall(settledRef, settled, 2.4f, filter, out var newDistance, out hitPos, out var _).Succeeded() && newDistance > distance)
				{
					route[i] = new Vector3(settled.X, settled.Y, settled.Z);
				}
			}
		}
	}

	private void AvoidSolidObjects(DtNavMeshQuery query, List<Vector3> route)
	{
		if (SolidObjects.Count == 0)
		{
			return;
		}
		foreach (Obstacle solidObject in SolidObjects)
		{
			solidObject.Deconstruct(out var Position, out var Radius, out var OnlyInTheOpen);
			Vector3 centre = Position;
			float radius = Radius;
			bool onlyInTheOpen = OnlyInTheOpen;
			for (int i = 0; i < route.Count - 1; i++)
			{
				Vector3 from = route[i];
				Vector3 to = route[i + 1];
				float clearance = radius + 1.5f;
				Vector3 closest = ClosestPointOnSegment(from, to, centre);
				Vector2 offset = new Vector2(closest.X - centre.X, closest.Z - centre.Z);
				if (!(offset.Length() >= clearance))
				{
					Vector2 across = Perpendicular(Vector2.Normalize(new Vector2(to.X - from.X, to.Z - from.Z)));
					if (Vector2.Dot(across, offset) < 0f)
					{
						across = -across;
					}
					RcVec3f bypass = new RcVec3f(centre.X + across.X * clearance, closest.Y, centre.Z + across.Y * clearance);
					if (query.FindNearestPoly(bypass, SearchBox, filter, out var reference, out var onMesh, out OnlyInTheOpen).Succeeded() && reference != 0L && (!onlyInTheOpen || (!(Vector3.Distance(new Vector3(bypass.X, bypass.Y, bypass.Z), new Vector3(onMesh.X, onMesh.Y, onMesh.Z)) > 2f) && query.FindDistanceToWall(reference, onMesh, 4f, filter, out var toWall, out var _, out var _).Succeeded() && !(toWall < 2f))))
					{
						route.Insert(i + 1, new Vector3(onMesh.X, onMesh.Y, onMesh.Z));
						break;
					}
				}
			}
		}
	}

	private static Vector2 Perpendicular(Vector2 direction)
	{
		if (!(direction.LengthSquared() < 0.01f))
		{
			return Vector2.Normalize(new Vector2(0f - direction.Y, direction.X));
		}
		return Vector2.UnitX;
	}

	private static Vector3 ClosestPointOnSegment(Vector3 from, Vector3 to, Vector3 point)
	{
		Vector2 segment = new Vector2(to.X - from.X, to.Z - from.Z);
		float lengthSquared = segment.LengthSquared();
		if (lengthSquared < 0.01f)
		{
			return from;
		}
		float along = Vector2.Dot(new Vector2(point.X - from.X, point.Z - from.Z), segment) / lengthSquared;
		along = Math.Clamp(along, 0f, 1f);
		return Vector3.Lerp(from, to, along);
	}

	public bool IsOpenGround(Vector3 position, float clearance)
	{
		DtNavMeshQuery query = Query();
		if (query == null)
		{
			return false;
		}
		if (!query.FindNearestPoly(new RcVec3f(position.X, position.Y, position.Z), OpenGroundBox, filter, out var reference, out var onMesh, out var _).Succeeded() || reference == 0L)
		{
			return false;
		}
		if (new Vector2(position.X - onMesh.X, position.Z - onMesh.Z).Length() > clearance)
		{
			return false;
		}
		if (query.FindDistanceToWall(reference, onMesh, clearance * 2f, filter, out var toWall, out var _, out var _).Succeeded())
		{
			return toWall >= clearance;
		}
		return false;
	}

	public bool IsReachable(Vector3 position)
	{
		DtNavMeshQuery query = Query();
		long reference;
		RcVec3f onMesh;
		if (query != null)
		{
			return Locate(query, filter, position, out reference, out onMesh);
		}
		return false;
	}

	private static bool Locate(DtNavMeshQuery query, IDtQueryFilter filter, Vector3 point, out long reference, out RcVec3f onMesh)
	{
		if (query.FindNearestPoly(new RcVec3f(point.X, point.Y, point.Z), SearchBox, filter, out reference, out onMesh, out var _).Succeeded())
		{
			return reference != 0;
		}
		return false;
	}
}
