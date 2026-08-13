using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Game;
using EchoSim.Sim;
using Lumina.Excel;
using Lumina.Excel.Sheets;
using Lumina.Text.ReadOnly;

namespace EchoSim.Game;

public static class MateriaCatalog
{
	private const int GradesOffered = 2;

	private static readonly Dictionary<uint, SubStat> ParamToSubStat = new Dictionary<uint, SubStat>
	{
		[6u] = SubStat.Piety,
		[19u] = SubStat.Tenacity,
		[22u] = SubStat.DirectHit,
		[27u] = SubStat.Crit,
		[44u] = SubStat.Determination,
		[45u] = SubStat.Speed,
		[46u] = SubStat.Speed
	};

	private static readonly uint[] SpeedParams = new uint[2] { 45u, 46u };

	private static List<MateriaOption>? cache;

	private static uint cachedFor;

	public static IReadOnlyList<MateriaOption> All()
	{
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_0040: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0052: Unknown result type (might be due to invalid IL or missing references)
		//IL_0073: Unknown result type (might be due to invalid IL or missing references)
		//IL_0078: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ac: Unknown result type (might be due to invalid IL or missing references)
		//IL_008a: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c2: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00cd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00da: Unknown result type (might be due to invalid IL or missing references)
		//IL_00df: Unknown result type (might be due to invalid IL or missing references)
		//IL_0111: Unknown result type (might be due to invalid IL or missing references)
		//IL_0116: Unknown result type (might be due to invalid IL or missing references)
		//IL_011c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0121: Unknown result type (might be due to invalid IL or missing references)
		//IL_012e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0133: Unknown result type (might be due to invalid IL or missing references)
		//IL_0143: Unknown result type (might be due to invalid IL or missing references)
		//IL_0148: Unknown result type (might be due to invalid IL or missing references)
		//IL_014e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0153: Unknown result type (might be due to invalid IL or missing references)
		//IL_0157: Unknown result type (might be due to invalid IL or missing references)
		//IL_015c: Unknown result type (might be due to invalid IL or missing references)
		//IL_016c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0171: Unknown result type (might be due to invalid IL or missing references)
		//IL_017e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0183: Unknown result type (might be due to invalid IL or missing references)
		if (cache != null && cachedFor == GearCatalog.ActiveJob)
		{
			return cache;
		}
		List<MateriaOption> options = new List<MateriaOption>();
		try
		{
			Enumerator<Materia> enumerator = Plugin.DataManager.GetExcelSheet<Materia>((ClientLanguage?)null, (string)null).GetEnumerator();
			try
			{
				while (enumerator.MoveNext())
				{
					Materia row = enumerator.Current;
					if (!ParamToSubStat.TryGetValue(((Materia)(ref row)).BaseParam.RowId, out var stat) || (SpeedParams.Contains(((Materia)(ref row)).BaseParam.RowId) && ((Materia)(ref row)).BaseParam.RowId != GearCatalog.SpeedParam))
					{
						continue;
					}
					int top = -1;
					for (int g = ((Materia)(ref row)).Item.Count - 1; g >= 0; g--)
					{
						if (((Materia)(ref row)).Item[g].RowId != 0 && ((Materia)(ref row)).Value[g] > 0)
						{
							top = g;
							break;
						}
					}
					if (top < 0)
					{
						continue;
					}
					int g2 = top;
					while (g2 > top - 2 && g2 >= 0)
					{
						if (((Materia)(ref row)).Item[g2].RowId != 0 && ((Materia)(ref row)).Value[g2] > 0)
						{
							Item item = ((Materia)(ref row)).Item[g2].Value;
							uint rowId = ((Materia)(ref row)).RowId;
							int grade = g2;
							SubStat stat2 = stat;
							short value = ((Materia)(ref row)).Value[g2];
							ReadOnlySeString name = ((Item)(ref item)).Name;
							options.Add(new MateriaOption(rowId, grade, stat2, value, ((ReadOnlySeString)(ref name)).ExtractText(), ((Item)(ref item)).Icon));
						}
						g2--;
					}
				}
			}
			finally
			{
				((IDisposable)enumerator/*cast due to constrained. prefix*/).Dispose();
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.Error(ex, "Could not read the materia list", Array.Empty<object>());
		}
		cache = (from o in options
			orderby o.Stat, o.Value descending
			select o).ToList();
		cachedFor = GearCatalog.ActiveJob;
		Plugin.Log.Information($"EchoSim: {cache.Count} materia options loaded.", Array.Empty<object>());
		return cache;
	}

	public static MateriaOption? Decode(int encoded)
	{
		var (rowId, grade) = MateriaOption.Decode(encoded);
		foreach (MateriaOption option in All())
		{
			if (option.MateriaRowId == rowId && option.Grade == grade)
			{
				return option;
			}
		}
		return null;
	}

	public static (SubStat Stat, int Value)? RelicSubstat(ushort materiaId, byte grade)
	{
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_007e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0083: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			Materia row = default(Materia);
			if (!Plugin.DataManager.GetExcelSheet<Materia>((ClientLanguage?)null, (string)null).TryGetRow((uint)materiaId, ref row))
			{
				return null;
			}
			if (!ParamToSubStat.TryGetValue(((Materia)(ref row)).BaseParam.RowId, out var stat))
			{
				return null;
			}
			if (grade >= ((Materia)(ref row)).Value.Count)
			{
				return null;
			}
			short value = ((Materia)(ref row)).Value[(int)grade];
			return (value > 0) ? new(SubStat, int)?((stat, value)) : (((SubStat, int)?)null);
		}
		catch
		{
			return null;
		}
	}

	public static string WhyUnresolved(ushort materiaId, byte grade)
	{
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c9: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		//IL_0099: Unknown result type (might be due to invalid IL or missing references)
		//IL_0102: Unknown result type (might be due to invalid IL or missing references)
		//IL_0107: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			ExcelSheet<Materia> sheet = Plugin.DataManager.GetExcelSheet<Materia>((ClientLanguage?)null, (string)null);
			Materia row = default(Materia);
			if (sheet.TryGetRow((uint)materiaId, ref row))
			{
				if (ParamToSubStat.TryGetValue(((Materia)(ref row)).BaseParam.RowId, out var _))
				{
					if (grade < ((Materia)(ref row)).Value.Count)
					{
						return $"Grade {grade} on that row has no item behind it.";
					}
					return $"Grade {grade} is past the {((Materia)(ref row)).Value.Count} grades that row defines.";
				}
				return $"It maps to BaseParam {((Materia)(ref row)).BaseParam.RowId}, which is not a substat this sim models.";
			}
			return $"No such row in the Materia sheet (it holds {sheet.Count} rows), so this is not a materia id.";
		}
		catch (Exception ex)
		{
			return "The Materia sheet could not be read (" + ex.GetType().Name + ").";
		}
	}

	public static MateriaOption? FromEquipped(ushort materiaId, byte grade)
	{
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0084: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ca: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e4: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e9: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ee: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f7: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fc: Unknown result type (might be due to invalid IL or missing references)
		//IL_0104: Unknown result type (might be due to invalid IL or missing references)
		//IL_0109: Unknown result type (might be due to invalid IL or missing references)
		//IL_0115: Unknown result type (might be due to invalid IL or missing references)
		//IL_011a: Unknown result type (might be due to invalid IL or missing references)
		foreach (MateriaOption option in All())
		{
			if (option.MateriaRowId == materiaId && option.Grade == grade)
			{
				return option;
			}
		}
		try
		{
			Materia row = default(Materia);
			if (!Plugin.DataManager.GetExcelSheet<Materia>((ClientLanguage?)null, (string)null).TryGetRow((uint)materiaId, ref row))
			{
				return null;
			}
			if (!ParamToSubStat.TryGetValue(((Materia)(ref row)).BaseParam.RowId, out var stat))
			{
				return null;
			}
			if (grade >= ((Materia)(ref row)).Value.Count || ((Materia)(ref row)).Item[(int)grade].RowId == 0)
			{
				return null;
			}
			Item item = ((Materia)(ref row)).Item[(int)grade].Value;
			SubStat stat2 = stat;
			short value = ((Materia)(ref row)).Value[(int)grade];
			ReadOnlySeString name = ((Item)(ref item)).Name;
			return new MateriaOption(materiaId, grade, stat2, value, ((ReadOnlySeString)(ref name)).ExtractText(), ((Item)(ref item)).Icon);
		}
		catch
		{
			return null;
		}
	}
}
