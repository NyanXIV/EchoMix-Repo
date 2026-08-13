using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Game;
using Dalamud.Plugin.Services;
using Lumina.Excel;
using Lumina.Excel.Sheets;
using Lumina.Text.ReadOnly;

namespace EchoNav.Nav;

public sealed class AethernetDirectory(IDataManager dataManager)
{
	private const float MatchDistance = 25f;

	private List<AethernetDestination>? all;

	public IReadOnlyList<AethernetDestination> All()
	{
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0056: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0070: Unknown result type (might be due to invalid IL or missing references)
		//IL_0075: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00de: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ec: Unknown result type (might be due to invalid IL or missing references)
		//IL_0165: Unknown result type (might be due to invalid IL or missing references)
		//IL_016a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0175: Unknown result type (might be due to invalid IL or missing references)
		//IL_017a: Unknown result type (might be due to invalid IL or missing references)
		//IL_010b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0110: Unknown result type (might be due to invalid IL or missing references)
		//IL_0129: Unknown result type (might be due to invalid IL or missing references)
		//IL_012e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0132: Unknown result type (might be due to invalid IL or missing references)
		//IL_0137: Unknown result type (might be due to invalid IL or missing references)
		if (all != null)
		{
			return all;
		}
		all = new List<AethernetDestination>();
		try
		{
			ExcelSheet<Aetheryte> sheet = dataManager.GetExcelSheet<Aetheryte>((ClientLanguage?)null, (string)null);
			if (sheet == null)
			{
				return all;
			}
			Enumerator<Aetheryte> enumerator = sheet.GetEnumerator();
			try
			{
				while (enumerator.MoveNext())
				{
					Aetheryte row = enumerator.Current;
					if (((Aetheryte)(ref row)).Level.Count == 0)
					{
						continue;
					}
					RowRef<Level> levelRef = ((Aetheryte)(ref row)).Level[0];
					if (!levelRef.IsValid)
					{
						continue;
					}
					Level level = levelRef.Value;
					Vector3 position = new Vector3(((Level)(ref level)).X, ((Level)(ref level)).Y, ((Level)(ref level)).Z);
					if (position == Vector3.Zero)
					{
						continue;
					}
					PlaceName? valueNullable = ((Aetheryte)(ref row)).AethernetName.ValueNullable;
					object obj;
					PlaceName valueOrDefault;
					ReadOnlySeString name;
					if (!valueNullable.HasValue)
					{
						obj = null;
					}
					else
					{
						valueOrDefault = valueNullable.GetValueOrDefault();
						name = ((PlaceName)(ref valueOrDefault)).Name;
						obj = ((ReadOnlySeString)(ref name)).ExtractText();
					}
					if (obj == null)
					{
						obj = string.Empty;
					}
					string name2 = (string)obj;
					if (string.IsNullOrWhiteSpace(name2))
					{
						valueNullable = ((Aetheryte)(ref row)).PlaceName.ValueNullable;
						object obj2;
						if (!valueNullable.HasValue)
						{
							obj2 = null;
						}
						else
						{
							valueOrDefault = valueNullable.GetValueOrDefault();
							name = ((PlaceName)(ref valueOrDefault)).Name;
							obj2 = ((ReadOnlySeString)(ref name)).ExtractText();
						}
						if (obj2 == null)
						{
							obj2 = string.Empty;
						}
						name2 = (string)obj2;
					}
					all.Add(new AethernetDestination(((Aetheryte)(ref row)).RowId, name2, position, ((Aetheryte)(ref row)).IsAetheryte, ((Aetheryte)(ref row)).Territory.RowId, ((Level)(ref level)).Territory.RowId));
				}
			}
			finally
			{
				((IDisposable)enumerator/*cast due to constrained. prefix*/).Dispose();
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.Warning(ex, "[EchoNav] Could not read aethernet destinations", Array.Empty<object>());
		}
		return all;
	}

	public IReadOnlyList<AethernetDestination> For(uint territory)
	{
		List<AethernetDestination> result = new List<AethernetDestination>();
		foreach (AethernetDestination destination in All())
		{
			if (destination.AetheryteTerritory == territory || destination.LevelTerritory == territory)
			{
				result.Add(destination);
			}
		}
		return result;
	}

	public IReadOnlyList<(AethernetDestination Destination, float Distance)> NearestAnywhere(Vector3 to, int count)
	{
		List<(AethernetDestination, float)> scored = new List<(AethernetDestination, float)>();
		foreach (AethernetDestination destination in All())
		{
			scored.Add((destination, Vector3.Distance(destination.Position, to)));
		}
		scored.Sort(((AethernetDestination, float) a, (AethernetDestination, float) b) => a.Item2.CompareTo(b.Item2));
		if (scored.Count <= count)
		{
			return scored;
		}
		return scored.GetRange(0, count);
	}

	public AethernetDestination? Match(uint territory, Vector3 shardPosition)
	{
		AethernetDestination best = null;
		float bestDistance = 25f;
		foreach (AethernetDestination destination in For(territory))
		{
			float distance = Vector3.Distance(destination.Position, shardPosition);
			if (distance <= bestDistance)
			{
				bestDistance = distance;
				best = destination;
			}
		}
		return best;
	}
}
