using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Newtonsoft.Json;

namespace EchoGlam.Game;

public sealed class OutfitStore
{
	private readonly string path;

	private List<Outfit> outfits = new List<Outfit>();

	private bool readFailed;

	public IReadOnlyList<Outfit> All => outfits;

	public int Count => outfits.Count;

	public bool ReadOnly => readFailed;

	public OutfitStore(string configDirectory)
	{
		path = Path.Combine(configDirectory, "outfits.json");
		Load();
	}

	public bool Exists(string name)
	{
		return outfits.Any((Outfit o) => string.Equals(o.Name, name, StringComparison.OrdinalIgnoreCase));
	}

	public Outfit Save(string name, IReadOnlyDictionary<GlamSlot, GlamEntry> look, CustomizeSet? appearance)
	{
		Outfit outfit = new Outfit
		{
			Name = name.Trim(),
			Slots = look.Select((KeyValuePair<GlamSlot, GlamEntry> kv) => new OutfitSlot
			{
				Slot = kv.Key,
				ItemId = kv.Value.ItemId,
				Stain0 = kv.Value.Stain0,
				Stain1 = kv.Value.Stain1
			}).ToList(),
			Appearance = appearance?.ToBase64()
		};
		outfits.RemoveAll((Outfit o) => string.Equals(o.Name, outfit.Name, StringComparison.OrdinalIgnoreCase));
		outfits.Add(outfit);
		Sort();
		Persist();
		return outfit;
	}

	public void Delete(string name)
	{
		if (outfits.RemoveAll((Outfit o) => string.Equals(o.Name, name, StringComparison.OrdinalIgnoreCase)) > 0)
		{
			Persist();
		}
	}

	private void Sort()
	{
		outfits = outfits.OrderBy<Outfit, string>((Outfit o) => o.Name, StringComparer.OrdinalIgnoreCase).ToList();
	}

	private void Load()
	{
		try
		{
			if (File.Exists(path))
			{
				outfits = JsonConvert.DeserializeObject<List<Outfit>>(File.ReadAllText(path)) ?? new List<Outfit>();
				Sort();
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.Error(ex, "[EchoGlam] Could not read " + path + ". Outfits will not be saved this session.", Array.Empty<object>());
			readFailed = true;
		}
	}

	private void Persist()
	{
		if (readFailed)
		{
			return;
		}
		try
		{
			Directory.CreateDirectory(Path.GetDirectoryName(path));
			File.WriteAllText(path, JsonConvert.SerializeObject((object)outfits, (Formatting)1));
		}
		catch (Exception ex)
		{
			Plugin.Log.Error(ex, "[EchoGlam] Could not write " + path, Array.Empty<object>());
		}
	}
}
