using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using Dalamud.Game;
using Dalamud.Game.ClientState.Objects.SubKinds;
using Dalamud.Game.ClientState.Objects.Types;
using Dalamud.Game.Inventory;
using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using Lumina.Excel;
using Lumina.Excel.Sheets;
using Lumina.Text.ReadOnly;
using Newtonsoft.Json;

namespace EchoGlam.Game;

public sealed class OwnedItems
{
	private static readonly TimeSpan ScanInterval = TimeSpan.FromSeconds(2L);

	private const uint HighQualityOffset = 1000000u;

	private static readonly GameInventoryType[] AlwaysReadable;

	private static readonly GameInventoryType[] Saddlebag;

	private static readonly GameInventoryType[] RetainerPages;

	public const string CarriedKey = "carried";

	public const string SaddlebagKey = "saddlebag";

	public const string ArmoireKey = "armoire";

	public const string DresserKey = "dresser";

	private readonly string path;

	private readonly Dictionary<string, OwnedRecord> byCharacter = new Dictionary<string, OwnedRecord>();

	private HashSet<uint> flattened = new HashSet<uint>();

	private string currentCharacter = string.Empty;

	private DateTime lastScan = DateTime.MinValue;

	private bool dirty;

	public int Count => flattened.Count;

	public IReadOnlyList<OwnedSourceRecord> Sources => Current()?.Sources.Values.OrderByDescending((OwnedSourceRecord s) => s.SeenUtc).ToList() ?? new List<OwnedSourceRecord>();

	public bool Ready => flattened.Count > 0;

	public OwnedItems(string configDirectory)
	{
		path = Path.Combine(configDirectory, "owned.json");
		Load();
	}

	public bool Contains(uint itemId)
	{
		return flattened.Contains(Normalise(itemId));
	}

	public void Tick()
	{
		string player = CharacterKey();
		if (player.Length == 0)
		{
			return;
		}
		if (player != currentCharacter)
		{
			currentCharacter = player;
			Rebuild();
		}
		DateTime now = DateTime.UtcNow;
		if (!(now - lastScan < ScanInterval))
		{
			lastScan = now;
			if (!(ScanCarried() | ScanSaddlebag() | ScanArmoire() | ScanDresser() | ScanRetainer()))
			{
				FlushIfDirty();
				return;
			}
			Rebuild();
			dirty = true;
			FlushIfDirty();
		}
	}

	private bool ScanCarried()
	{
		return Record("carried", "Inventory, armoury and equipped", Read(AlwaysReadable), replaceWhenEmpty: true);
	}

	private bool ScanSaddlebag()
	{
		return Record("saddlebag", "Chocobo saddlebag", Read(Saddlebag), replaceWhenEmpty: false);
	}

	private unsafe bool ScanArmoire()
	{
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_004c: Unknown result type (might be due to invalid IL or missing references)
		UIState* ui = UIState.Instance();
		if (ui == null || !((Cabinet)(&((UIState)ui).Cabinet)).IsCabinetLoaded())
		{
			return false;
		}
		HashSet<uint> ids = new HashSet<uint>();
		Enumerator<Cabinet> enumerator = Plugin.DataManager.GetExcelSheet<Cabinet>((ClientLanguage?)null, (string)null).GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				Cabinet row = enumerator.Current;
				uint item = ((Cabinet)(ref row)).Item.RowId;
				if (item != 0 && ((Cabinet)(&((UIState)ui).Cabinet)).IsItemInCabinet(((Cabinet)(ref row)).RowId))
				{
					ids.Add(item);
				}
			}
		}
		finally
		{
			((IDisposable)enumerator/*cast due to constrained. prefix*/).Dispose();
		}
		return Record("armoire", "Armoire", ids, replaceWhenEmpty: true);
	}

	private unsafe bool ScanDresser()
	{
		MirageManager* mirage = MirageManager.Instance();
		if (mirage == null || !((MirageManager)mirage).PrismBoxLoaded)
		{
			return false;
		}
		HashSet<uint> ids = new HashSet<uint>();
		Span<uint> prismBoxItemIds = ((MirageManager)mirage).PrismBoxItemIds;
		for (int i = 0; i < prismBoxItemIds.Length; i++)
		{
			uint id = prismBoxItemIds[i];
			if (id != 0)
			{
				ids.Add(Normalise(id));
			}
		}
		return Record("dresser", "Glamour dresser", ids, replaceWhenEmpty: true);
	}

	private unsafe bool ScanRetainer()
	{
		RetainerManager* manager = RetainerManager.Instance();
		if (manager == null || !((RetainerManager)manager).IsReady)
		{
			return false;
		}
		Retainer* retainer = ((RetainerManager)manager).GetActiveRetainer();
		if (retainer == null || ((Retainer)retainer).RetainerId == 0L)
		{
			return false;
		}
		string name = ((Retainer)retainer).NameString;
		string label = (string.IsNullOrWhiteSpace(name) ? "Retainer" : ("Retainer: " + name));
		return Record($"retainer:{((Retainer)retainer).RetainerId}", label, Read(RetainerPages), replaceWhenEmpty: false);
	}

	private static HashSet<uint> Read(GameInventoryType[] containers)
	{
		//IL_000f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0015: Unknown result type (might be due to invalid IL or missing references)
		//IL_002b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		HashSet<uint> ids = new HashSet<uint>();
		foreach (GameInventoryType container in containers)
		{
			ReadOnlySpan<GameInventoryItem> inventoryItems = Plugin.GameInventory.GetInventoryItems(container);
			for (int j = 0; j < inventoryItems.Length; j++)
			{
				GameInventoryItem item = inventoryItems[j];
				if (((GameInventoryItem)(ref item)).ItemId != 0)
				{
					ids.Add(Normalise(((GameInventoryItem)(ref item)).ItemId));
				}
			}
		}
		return ids;
	}

	private bool Record(string key, string label, HashSet<uint> ids, bool replaceWhenEmpty)
	{
		if (ids.Count == 0 && !replaceWhenEmpty)
		{
			return false;
		}
		OwnedRecord record = Current();
		if (record == null)
		{
			return false;
		}
		if (record.Sources.TryGetValue(key, out OwnedSourceRecord existing) && existing.ItemIds.Count == ids.Count && ids.SetEquals(existing.ItemIds))
		{
			existing.SeenUtc = DateTime.UtcNow;
			existing.Label = label;
			dirty = true;
			return false;
		}
		record.Sources[key] = new OwnedSourceRecord
		{
			Label = label,
			SeenUtc = DateTime.UtcNow,
			ItemIds = ids.ToList()
		};
		return true;
	}

	private static string CharacterKey()
	{
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0026: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		IPlayerCharacter player = Plugin.ObjectTable.LocalPlayer;
		if (player == null)
		{
			return string.Empty;
		}
		string name = ((IGameObject)player).Name.TextValue;
		World value = player.HomeWorld.Value;
		ReadOnlySeString name2 = ((World)(ref value)).Name;
		string world = ((ReadOnlySeString)(ref name2)).ExtractText();
		if (name.Length != 0)
		{
			return name + "@" + world;
		}
		return string.Empty;
	}

	private OwnedRecord? Current()
	{
		if (currentCharacter.Length == 0)
		{
			return null;
		}
		if (!byCharacter.TryGetValue(currentCharacter, out OwnedRecord record))
		{
			record = new OwnedRecord();
			byCharacter[currentCharacter] = record;
		}
		return record;
	}

	private void Rebuild()
	{
		OwnedRecord record = Current();
		HashSet<uint> set = new HashSet<uint>();
		if (record != null)
		{
			foreach (OwnedSourceRecord source in record.Sources.Values)
			{
				set.UnionWith(source.ItemIds);
			}
		}
		flattened = set;
	}

	public void Forget()
	{
		if (currentCharacter.Length != 0)
		{
			byCharacter.Remove(currentCharacter);
			flattened = new HashSet<uint>();
			dirty = true;
			FlushIfDirty();
		}
	}

	private void FlushIfDirty()
	{
		if (!dirty)
		{
			return;
		}
		dirty = false;
		try
		{
			string json = JsonConvert.SerializeObject((object)byCharacter, (Formatting)1);
			string sourceFileName = path + ".tmp";
			File.WriteAllText(sourceFileName, json);
			File.Copy(sourceFileName, path, overwrite: true);
			File.Delete(sourceFileName);
		}
		catch (Exception ex)
		{
			Plugin.Log.Error(ex, "[EchoGlam] Could not save the owned-item list", Array.Empty<object>());
		}
	}

	private void Load()
	{
		try
		{
			if (!File.Exists(path))
			{
				return;
			}
			Dictionary<string, OwnedRecord> loaded = JsonConvert.DeserializeObject<Dictionary<string, OwnedRecord>>(File.ReadAllText(path));
			if (loaded == null)
			{
				return;
			}
			foreach (var (key, value) in loaded)
			{
				byCharacter[key] = value;
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.Error(ex, "[EchoGlam] Could not read the owned-item list; starting empty", Array.Empty<object>());
		}
	}

	private static uint Normalise(uint itemId)
	{
		if (itemId <= 1000000)
		{
			return itemId;
		}
		return itemId - 1000000;
	}

	static OwnedItems()
	{
		GameInventoryType[] array = new GameInventoryType[17];
		RuntimeHelpers.InitializeArray(array, (RuntimeFieldHandle)/*OpCode not supported: LdMemberToken*/);
		AlwaysReadable = (GameInventoryType[])(object)array;
		GameInventoryType[] array2 = new GameInventoryType[4];
		RuntimeHelpers.InitializeArray(array2, (RuntimeFieldHandle)/*OpCode not supported: LdMemberToken*/);
		Saddlebag = (GameInventoryType[])(object)array2;
		GameInventoryType[] array3 = new GameInventoryType[8];
		RuntimeHelpers.InitializeArray(array3, (RuntimeFieldHandle)/*OpCode not supported: LdMemberToken*/);
		RetainerPages = (GameInventoryType[])(object)array3;
	}
}
