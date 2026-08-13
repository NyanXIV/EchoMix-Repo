using System;
using System.Collections.Generic;
using Dalamud.Game;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using Lumina.Excel;
using Lumina.Excel.Sheets;
using Lumina.Text.ReadOnly;

namespace EchoNav.Game;

public sealed class MountRoster(IDataManager dataManager)
{
	private const long RefreshIntervalMs = 30000L;

	private const long RetryIntervalMs = 2000L;

	private long lastRefreshTick;

	private static readonly HashSet<string> LowercaseWords = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
	{
		"of", "the", "a", "an", "and", "in", "on", "at", "to", "for",
		"de"
	};

	public IReadOnlyList<OwnedMount> Owned { get; private set; } = Array.Empty<OwnedMount>();

	public string? NameOf(uint id)
	{
		foreach (OwnedMount mount in Owned)
		{
			if (mount.Id == id)
			{
				return mount.Name;
			}
		}
		return null;
	}

	public void Tick()
	{
		long now = Environment.TickCount64;
		long interval = ((Owned.Count > 0) ? 30000 : 2000);
		if (lastRefreshTick == 0L || now - lastRefreshTick >= interval)
		{
			lastRefreshTick = now;
			Refresh();
		}
	}

	private static string TitleCase(string name)
	{
		char[] characters = name.ToCharArray();
		bool startOfWord = true;
		int wordStart = 0;
		for (int i = 0; i < characters.Length; i++)
		{
			char c = characters[i];
			bool flag;
			switch (c)
			{
			case ' ':
			case '\'':
			case '(':
			case '-':
				flag = true;
				break;
			default:
				flag = false;
				break;
			}
			if (flag)
			{
				startOfWord = c != '\'';
				if (startOfWord)
				{
					wordStart = i + 1;
				}
			}
			else if (startOfWord)
			{
				startOfWord = false;
				if (wordStart <= 0 || !IsLowercaseWord(name, wordStart))
				{
					characters[i] = char.ToUpperInvariant(c);
				}
			}
		}
		return new string(characters);
	}

	private static bool IsLowercaseWord(string name, int start)
	{
		int end = name.IndexOf(' ', start);
		if (end < 0)
		{
			end = name.Length;
		}
		return LowercaseWords.Contains(name.Substring(start, end - start));
	}

	private unsafe void Refresh()
	{
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0061: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			PlayerState* state = PlayerState.Instance();
			if (state == null)
			{
				return;
			}
			ExcelSheet<Mount> sheet = dataManager.GetExcelSheet<Mount>((ClientLanguage?)null, (string)null);
			if (sheet == null)
			{
				return;
			}
			List<OwnedMount> owned = new List<OwnedMount>();
			Enumerator<Mount> enumerator = sheet.GetEnumerator();
			try
			{
				while (enumerator.MoveNext())
				{
					Mount row = enumerator.Current;
					if (((Mount)(ref row)).RowId != 0 && ((Mount)(ref row)).Order >= 0)
					{
						ReadOnlySeString singular = ((Mount)(ref row)).Singular;
						string name = ((ReadOnlySeString)(ref singular)).ExtractText();
						if (!string.IsNullOrWhiteSpace(name) && ((PlayerState)state).IsMountUnlocked(((Mount)(ref row)).RowId))
						{
							owned.Add(new OwnedMount(((Mount)(ref row)).RowId, TitleCase(name)));
						}
					}
				}
			}
			finally
			{
				((IDisposable)enumerator/*cast due to constrained. prefix*/).Dispose();
			}
			owned.Sort((OwnedMount a, OwnedMount b) => string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase));
			Owned = owned;
		}
		catch (Exception ex)
		{
			Plugin.Log.Warning(ex, "[EchoNav] Could not read the mount collection", Array.Empty<object>());
		}
	}
}
