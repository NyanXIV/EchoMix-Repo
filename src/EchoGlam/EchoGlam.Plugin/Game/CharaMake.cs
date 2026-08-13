using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Game;
using Lumina.Excel;
using Lumina.Excel.Sheets;

namespace EchoGlam.Game;

public static class CharaMake
{
	private static readonly Dictionary<(byte Race, byte Tribe, byte Sex), IReadOnlyList<CharaMakeMenu>> Cache = new Dictionary<(byte, byte, byte), IReadOnlyList<CharaMakeMenu>>();

	public static IReadOnlyList<CharaMakeMenu> For(byte race, byte tribe, byte sex)
	{
		(byte, byte, byte) key = (race, tribe, sex);
		if (Cache.TryGetValue(key, out IReadOnlyList<CharaMakeMenu> cached))
		{
			return cached;
		}
		IReadOnlyList<CharaMakeMenu> menus = Read(race, tribe, sex);
		Cache[key] = menus;
		return menus;
	}

	private static IReadOnlyList<CharaMakeMenu> Read(byte race, byte tribe, byte sex)
	{
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_005b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0060: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		//IL_0087: Unknown result type (might be due to invalid IL or missing references)
		//IL_008c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0095: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ef: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f8: Unknown result type (might be due to invalid IL or missing references)
		List<CharaMakeMenu> menus = new List<CharaMakeMenu>();
		try
		{
			ExcelSheet<CharaMakeCustomize> customise = Plugin.DataManager.GetExcelSheet<CharaMakeCustomize>((ClientLanguage?)null, (string)null);
			Enumerator<CharaMakeType> enumerator = Plugin.DataManager.GetExcelSheet<CharaMakeType>((ClientLanguage?)null, (string)null).GetEnumerator();
			try
			{
				CharaMakeCustomize entry = default(CharaMakeCustomize);
				while (enumerator.MoveNext())
				{
					CharaMakeType row = enumerator.Current;
					if (((CharaMakeType)(ref row)).Race.RowId != race || ((CharaMakeType)(ref row)).Tribe.RowId != tribe || ((CharaMakeType)(ref row)).Gender != sex)
					{
						continue;
					}
					Enumerator<CharaMakeStructStruct> enumerator2 = ((CharaMakeType)(ref row)).CharaMakeStruct.GetEnumerator();
					try
					{
						while (enumerator2.MoveNext())
						{
							CharaMakeStructStruct menu = enumerator2.Current;
							byte count = ((CharaMakeStructStruct)(ref menu)).SubMenuNum;
							if (count <= 0 || ((CharaMakeStructStruct)(ref menu)).Customize >= 26)
							{
								continue;
							}
							CharaMakeKind kind = (CharaMakeKind)((CharaMakeStructStruct)(ref menu)).SubMenuType;
							CustomizeIndex index = (CustomizeIndex)((CharaMakeStructStruct)(ref menu)).Customize;
							List<CharaMakeOption> options = new List<CharaMakeOption>();
							if ((uint)kind <= 1u)
							{
								Collection<uint> param = ((CharaMakeStructStruct)(ref menu)).SubMenuParam;
								Collection<byte> graphic = ((CharaMakeStructStruct)(ref menu)).SubMenuGraphic;
								for (int i = 0; i < count && i < param.Count; i++)
								{
									uint p = param[i];
									if (p != 0)
									{
										if (p >= 100000)
										{
											byte value = ((i < graphic.Count) ? graphic[i] : ((byte)i));
											options.Add(new CharaMakeOption(value, p));
										}
										else if (customise.TryGetRow(p, ref entry))
										{
											options.Add(new CharaMakeOption(((CharaMakeCustomize)(ref entry)).FeatureID, ((CharaMakeCustomize)(ref entry)).Icon));
										}
										else
										{
											byte value2 = ((i < graphic.Count) ? graphic[i] : ((byte)i));
											options.Add(new CharaMakeOption(value2, 0u));
										}
									}
								}
							}
							menus.Add(new CharaMakeMenu(index, kind, options, count, ((CharaMakeStructStruct)(ref menu)).InitVal));
						}
					}
					finally
					{
						((IDisposable)enumerator2/*cast due to constrained. prefix*/).Dispose();
					}
					break;
				}
			}
			finally
			{
				((IDisposable)enumerator/*cast due to constrained. prefix*/).Dispose();
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.Error(ex, "[EchoGlam] Could not read the character-creation menus", Array.Empty<object>());
		}
		return menus;
	}

	public static CharaMakeMenu? Menu(IReadOnlyList<CharaMakeMenu> menus, CustomizeIndex index)
	{
		return menus.FirstOrDefault((CharaMakeMenu m) => m.Index == index);
	}

	public static int FacialFeatureCount(IReadOnlyList<CharaMakeMenu> menus)
	{
		int total = menus.Where((CharaMakeMenu m) => m.Index == CustomizeIndex.FacialFeatures && m.Kind == CharaMakeKind.Toggles).Sum((CharaMakeMenu m) => m.Count);
		if (total <= 0 || total > 8)
		{
			return 7;
		}
		return total;
	}
}
