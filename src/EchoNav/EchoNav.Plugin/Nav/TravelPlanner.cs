using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace EchoNav.Nav;

public static class TravelPlanner
{
	private const float TeleportCostInYalms = 250f;

	private const int VerifiedArrivals = 3;

	public static TravelPlan Plan(MeshRoutePlanner planner, IReadOnlyList<KnownAetheryte> shards, Vector3 from, Vector3 destination, KnownAetheryte? baseCamp = null, bool returnAvailable = false)
	{
		IReadOnlyList<Vector3> direct = planner.Plan(from, destination);
		float directCost = Length(from, direct);
		float asCrowFlies = Vector3.Distance(from, destination);
		float detourFactor = ((asCrowFlies > 1f) ? Math.Clamp(directCost / asCrowFlies, 1f, 3f) : 1.5f);
		TravelPlan best = new TravelPlan
		{
			Route = direct,
			Cost = directCost,
			FinalDestination = destination
		};
		if (shards.Count < 2)
		{
			return best;
		}
		(KnownAetheryte, float) departure = Nearest(shards, from, detourFactor);
		(KnownAetheryte, float) arrival = BestArrival(planner, shards, destination, detourFactor);
		if (arrival.Item1 == null)
		{
			return best;
		}
		if (departure.Item1 != null && departure.Item1.Position != arrival.Item1.Position)
		{
			float viaCost = departure.Item2 + 250f + arrival.Item2;
			if (viaCost < best.Cost)
			{
				best = new TravelPlan
				{
					Route = planner.Plan(from, departure.Item1.Position),
					Cost = viaCost,
					FromShard = departure.Item1,
					ToShard = arrival.Item1,
					FinalDestination = destination
				};
			}
		}
		if (returnAvailable && baseCamp != null)
		{
			bool needsHop = baseCamp.Position != arrival.Item1.Position;
			float afterArrival = (needsHop ? (250f + arrival.Item2) : (Vector3.Distance(baseCamp.Position, destination) * detourFactor));
			float returnCost = 200f + afterArrival;
			if (returnCost < best.Cost)
			{
				TravelPlan obj = new TravelPlan
				{
					Route = [destination],
					Cost = returnCost,
					UsesReturn = true,
					FromShard = baseCamp
				};
				object toShard;
				if (needsHop)
				{
					(toShard, _) = arrival;
				}
				else
				{
					toShard = null;
				}
				obj.ToShard = (KnownAetheryte?)toShard;
				obj.FinalDestination = destination;
				best = obj;
			}
		}
		return best;
	}

	private static (KnownAetheryte? Shard, float Cost) BestArrival(MeshRoutePlanner planner, IReadOnlyList<KnownAetheryte> shards, Vector3 destination, float detourFactor)
	{
		IEnumerable<(KnownAetheryte Shard, float Estimate)> enumerable = (from knownAetheryte in shards
			select (Shard: knownAetheryte, Estimate: Vector3.Distance(knownAetheryte.Position, destination) * detourFactor) into entry
			orderby entry.Estimate
			select entry).Take(3);
		KnownAetheryte best = null;
		float bestCost = float.MaxValue;
		foreach (var item in enumerable)
		{
			KnownAetheryte shard = item.Shard;
			float cost = Length(shard.Position, planner.Plan(shard.Position, destination));
			if (!(cost >= bestCost))
			{
				bestCost = cost;
				best = shard;
			}
		}
		return (Shard: best, Cost: bestCost);
	}

	private static (KnownAetheryte? Shard, float Cost) Nearest(IReadOnlyList<KnownAetheryte> shards, Vector3 point, float detourFactor)
	{
		KnownAetheryte best = null;
		float bestDistance = float.MaxValue;
		foreach (KnownAetheryte shard in shards)
		{
			float distance = Vector3.Distance(shard.Position, point);
			if (!(distance >= bestDistance))
			{
				bestDistance = distance;
				best = shard;
			}
		}
		return (Shard: best, Cost: bestDistance * detourFactor);
	}

	private static float Length(Vector3 from, IReadOnlyList<Vector3> route)
	{
		float total = 0f;
		Vector3 previous = from;
		foreach (Vector3 point in route)
		{
			total += Vector3.Distance(previous, point);
			previous = point;
		}
		return total;
	}
}
