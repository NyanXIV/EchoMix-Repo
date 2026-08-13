using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Plugin.Services;
using Newtonsoft.Json;

namespace EchoNav.Nav;

public sealed class AetheryteRegistry(IObjectTable objectTable, IClientState clientState, string configDirectory)
{
	private const float SamePlaceDistance = 5f;

	private readonly Dictionary<uint, List<KnownAetheryte>> byTerritory = new Dictionary<uint, List<KnownAetheryte>>();

	private uint loadedTerritory;

	private bool dirty;

	public IReadOnlyList<KnownAetheryte> Current
	{
		get
		{
			if (!byTerritory.TryGetValue(loadedTerritory, out List<KnownAetheryte> list))
			{
				return new List<KnownAetheryte>();
			}
			return list;
		}
	}

	public IReadOnlyList<string> NearbyDiagnostic { get; private set; } = Array.Empty<string>();

	public KnownAetheryte? MainAetheryte
	{
		get
		{
			Dictionary<string, List<KnownAetheryte>> byName = new Dictionary<string, List<KnownAetheryte>>();
			foreach (KnownAetheryte shard in Current)
			{
				if (!byName.TryGetValue(shard.Name, out var group))
				{
					group = (byName[shard.Name] = new List<KnownAetheryte>());
				}
				group.Add(shard);
			}
			if (byName.Count < 2)
			{
				return null;
			}
			KnownAetheryte only = null;
			foreach (List<KnownAetheryte> group2 in byName.Values)
			{
				if (group2.Count == 1)
				{
					if (only != null)
					{
						return null;
					}
					only = group2[0];
				}
			}
			return only;
		}
	}

	public static bool LooksLikeAetheryte(IGameObject obj)
	{
		//IL_0001: Unknown result type (might be due to invalid IL or missing references)
		//IL_0007: Invalid comparison between Unknown and I4
		//IL_000c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0012: Invalid comparison between Unknown and I4
		if ((int)obj.ObjectKind == 5)
		{
			return true;
		}
		if ((int)obj.ObjectKind != 7)
		{
			return false;
		}
		string name = obj.Name.TextValue;
		if (!name.Contains("aetheryte", StringComparison.OrdinalIgnoreCase))
		{
			return name.Contains("aethernet", StringComparison.OrdinalIgnoreCase);
		}
		return true;
	}

	public void Tick()
	{
		uint territory = clientState.TerritoryType;
		if (territory != loadedTerritory)
		{
			SaveNow();
			loadedTerritory = territory;
			if (!byTerritory.ContainsKey(territory))
			{
				byTerritory[territory] = Load(configDirectory, territory);
			}
		}
		if (!byTerritory.TryGetValue(territory, out List<KnownAetheryte> known))
		{
			known = (byTerritory[territory] = new List<KnownAetheryte>());
		}
		RefreshDiagnostic();
		foreach (IGameObject obj in (IEnumerable<IGameObject>)objectTable)
		{
			if (LooksLikeAetheryte(obj))
			{
				Vector3 position = obj.Position;
				if (!known.Any((KnownAetheryte a) => Vector3.Distance(a.Position, position) <= 5f))
				{
					known.Add(new KnownAetheryte
					{
						DataId = obj.BaseId,
						Name = obj.Name.TextValue,
						Position = position
					});
					dirty = true;
				}
			}
		}
	}

	private void RefreshDiagnostic()
	{
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Invalid comparison between Unknown and I4
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Invalid comparison between Unknown and I4
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		IPlayerCharacter player = objectTable.LocalPlayer;
		if (player == null)
		{
			return;
		}
		List<(float, string)> entries = new List<(float, string)>();
		foreach (IGameObject obj in (IEnumerable<IGameObject>)objectTable)
		{
			ObjectKind objectKind = obj.ObjectKind;
			if ((objectKind - 1 > 1 && (int)objectKind != 9) || 1 == 0)
			{
				float distance = Vector3.Distance(obj.Position, ((IGameObject)player).Position);
				if (!(distance > 60f))
				{
					string name = obj.Name.TextValue;
					entries.Add((distance, $"{obj.ObjectKind} \"{(string.IsNullOrEmpty(name) ? "-" : name)}\" id={obj.BaseId} {distance:F0}y"));
				}
			}
		}
		entries.Sort(((float Distance, string Text) a, (float Distance, string Text) b) => a.Distance.CompareTo(b.Distance));
		NearbyDiagnostic = (from e in entries.Take(20)
			select e.Text).ToList();
	}

	public void LearnName(Vector3 playerPosition, string aethernetName)
	{
		if (!string.IsNullOrWhiteSpace(aethernetName))
		{
			KnownAetheryte shard = Nearest(playerPosition);
			if (shard != null && !(Vector3.Distance(shard.Position, playerPosition) > 20f) && !(shard.AethernetName == aethernetName))
			{
				shard.AethernetName = aethernetName;
				dirty = true;
				SaveNow();
			}
		}
	}

	public KnownAetheryte? Nearest(Vector3 to)
	{
		KnownAetheryte best = null;
		float bestDistance = float.MaxValue;
		foreach (KnownAetheryte shard in Current)
		{
			float distance = Vector3.Distance(shard.Position, to);
			if (distance < bestDistance)
			{
				bestDistance = distance;
				best = shard;
			}
		}
		return best;
	}

	private static string PathFor(string directory, uint territory)
	{
		return Path.Combine(directory, "aetherytes", $"{territory}.json");
	}

	private static List<KnownAetheryte> Load(string directory, uint territory)
	{
		try
		{
			string file = PathFor(directory, territory);
			if (File.Exists(file))
			{
				return JsonConvert.DeserializeObject<List<KnownAetheryte>>(File.ReadAllText(file)) ?? new List<KnownAetheryte>();
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.Warning(ex, $"[EchoNav] Could not load aetherytes for territory {territory}", Array.Empty<object>());
		}
		return new List<KnownAetheryte>();
	}

	public void SaveNow()
	{
		if (!dirty || !byTerritory.TryGetValue(loadedTerritory, out List<KnownAetheryte> known))
		{
			return;
		}
		try
		{
			string path = PathFor(configDirectory, loadedTerritory);
			Directory.CreateDirectory(Path.GetDirectoryName(path));
			File.WriteAllText(path, JsonConvert.SerializeObject((object)known));
			dirty = false;
		}
		catch (Exception ex)
		{
			Plugin.Log.Warning(ex, $"[EchoNav] Could not save aetherytes for territory {loadedTerritory}", Array.Empty<object>());
		}
	}
}
