using System;
using System.Collections.Generic;
using Dalamud.Game;
using Lumina.Excel;
using Lumina.Excel.Sheets;
using Lumina.Text.ReadOnly;

namespace EchoGlam.Game;

public static class RaceNames
{
	private static readonly Dictionary<(byte Race, byte Sex), string> RaceCache = new Dictionary<(byte, byte), string>();

	private static readonly Dictionary<(byte Tribe, byte Sex), string> TribeCache = new Dictionary<(byte, byte), string>();

	private static (byte Id, string Name)[]? all;

	public static (byte Id, string Name)[] All
	{
		get
		{
			//IL_0038: Unknown result type (might be due to invalid IL or missing references)
			//IL_003d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0042: Unknown result type (might be due to invalid IL or missing references)
			//IL_0047: Unknown result type (might be due to invalid IL or missing references)
			//IL_006d: Unknown result type (might be due to invalid IL or missing references)
			//IL_0072: Unknown result type (might be due to invalid IL or missing references)
			if (all != null)
			{
				return all;
			}
			ExcelSheet<Race> sheet = Plugin.DataManager.GetExcelSheet<Race>((ClientLanguage?)null, (string)null);
			if (sheet == null)
			{
				return all = Array.Empty<(byte, string)>();
			}
			List<(byte, string)> built = new List<(byte, string)>();
			Enumerator<Race> enumerator = sheet.GetEnumerator();
			try
			{
				while (enumerator.MoveNext())
				{
					Race row = enumerator.Current;
					uint rowId = ((Race)(ref row)).RowId;
					if ((rowId <= 255 && rowId != 0) || 1 == 0)
					{
						ReadOnlySeString masculine = ((Race)(ref row)).Masculine;
						string name = ((ReadOnlySeString)(ref masculine)).ExtractText();
						if (!string.IsNullOrWhiteSpace(name))
						{
							built.Add(((byte)((Race)(ref row)).RowId, name));
						}
					}
				}
			}
			finally
			{
				((IDisposable)enumerator/*cast due to constrained. prefix*/).Dispose();
			}
			return all = built.ToArray();
		}
	}

	public static string Race(byte race, byte sex)
	{
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		if (race == 0)
		{
			return "Any race";
		}
		if (RaceCache.TryGetValue((race, sex), out string cached))
		{
			return cached;
		}
		Race? row = Plugin.DataManager.GetExcelSheet<Race>((ClientLanguage?)null, (string)null)?.GetRowOrDefault((uint)race);
		object obj;
		if (row.HasValue)
		{
			Race r = row.GetValueOrDefault();
			ReadOnlySeString val;
			if (sex != 1)
			{
				val = ((Race)(ref r)).Masculine;
				obj = ((ReadOnlySeString)(ref val)).ExtractText();
			}
			else
			{
				val = ((Race)(ref r)).Feminine;
				obj = ((ReadOnlySeString)(ref val)).ExtractText();
			}
		}
		else
		{
			obj = $"Race {race}";
		}
		string name = (string)obj;
		RaceCache[(race, sex)] = name;
		return name;
	}

	public static string Tribe(byte tribe, byte sex)
	{
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a2: Unknown result type (might be due to invalid IL or missing references)
		//IL_008b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0090: Unknown result type (might be due to invalid IL or missing references)
		if (tribe == 0)
		{
			return string.Empty;
		}
		if (TribeCache.TryGetValue((tribe, sex), out string cached))
		{
			return cached;
		}
		Tribe? row = Plugin.DataManager.GetExcelSheet<Tribe>((ClientLanguage?)null, (string)null)?.GetRowOrDefault((uint)tribe);
		object obj;
		if (row.HasValue)
		{
			Tribe r = row.GetValueOrDefault();
			ReadOnlySeString val;
			if (sex != 1)
			{
				val = ((Tribe)(ref r)).Masculine;
				obj = ((ReadOnlySeString)(ref val)).ExtractText();
			}
			else
			{
				val = ((Tribe)(ref r)).Feminine;
				obj = ((ReadOnlySeString)(ref val)).ExtractText();
			}
		}
		else
		{
			obj = $"Clan {tribe}";
		}
		string name = (string)obj;
		TribeCache[(tribe, sex)] = name;
		return name;
	}

	public static string Describe(byte race, byte tribe, byte sex)
	{
		string raceName = Race(race, sex);
		string tribeName = Tribe(tribe, sex);
		if (!string.IsNullOrEmpty(tribeName) && !(tribeName == raceName))
		{
			return raceName + " " + tribeName;
		}
		return raceName;
	}
}
