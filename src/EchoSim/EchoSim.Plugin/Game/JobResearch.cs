using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Dalamud.Game;
using Lumina.Excel;
using Lumina.Excel.Sheets;
using Lumina.Text.ReadOnly;

namespace EchoSim.Game;

public static class JobResearch
{
	public static string Dump(uint classJobId, string jobName)
	{
		//IL_00cb: Unknown result type (might be due to invalid IL or missing references)
		//IL_00d0: Unknown result type (might be due to invalid IL or missing references)
		//IL_0186: Unknown result type (might be due to invalid IL or missing references)
		//IL_018b: Unknown result type (might be due to invalid IL or missing references)
		//IL_01a8: Unknown result type (might be due to invalid IL or missing references)
		//IL_01ad: Unknown result type (might be due to invalid IL or missing references)
		//IL_022b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0230: Unknown result type (might be due to invalid IL or missing references)
		//IL_0277: Unknown result type (might be due to invalid IL or missing references)
		//IL_027c: Unknown result type (might be due to invalid IL or missing references)
		StringBuilder text = new StringBuilder();
		StringBuilder stringBuilder = text;
		StringBuilder stringBuilder2 = stringBuilder;
		StringBuilder.AppendInterpolatedStringHandler handler = new StringBuilder.AppendInterpolatedStringHandler(46, 2, stringBuilder);
		handler.AppendLiteral("# ");
		handler.AppendFormatted(jobName);
		handler.AppendLiteral(" actions (ClassJob ");
		handler.AppendFormatted(classJobId);
		handler.AppendLiteral(") - dumped from game data");
		stringBuilder2.AppendLine(ref handler);
		text.AppendLine("# columns: id | name | lvl | category | cdGroup/alt | cast | recast | mp | charges | range | potency text");
		text.AppendLine();
		try
		{
			ExcelSheet<Action> excelSheet = Plugin.DataManager.GetExcelSheet<Action>((ClientLanguage?)null, (string)null);
			ExcelSheet<ActionTransient> transients = Plugin.DataManager.GetExcelSheet<ActionTransient>((ClientLanguage?)null, (string)null);
			ClassJob job = default(ClassJob);
			uint parent = (Plugin.DataManager.GetExcelSheet<ClassJob>((ClientLanguage?)null, (string)null).TryGetRow(classJobId, ref job) ? ((ClassJob)(ref job)).ClassJobParent.RowId : 0u);
			stringBuilder = text;
			StringBuilder stringBuilder3 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(39, 1, stringBuilder);
			handler.AppendLiteral("# includes base class ");
			handler.AppendFormatted(parent);
			handler.AppendLiteral(" where one exists");
			stringBuilder3.AppendLine(ref handler);
			text.AppendLine();
			ActionTransient transient = default(ActionTransient);
			foreach (Action item in from a in ((IEnumerable<Action>)excelSheet).Where(delegate(Action a)
				{
					//IL_0002: Unknown result type (might be due to invalid IL or missing references)
					//IL_0007: Unknown result type (might be due to invalid IL or missing references)
					//IL_0041: Unknown result type (might be due to invalid IL or missing references)
					//IL_0046: Unknown result type (might be due to invalid IL or missing references)
					//IL_0021: Unknown result type (might be due to invalid IL or missing references)
					//IL_0026: Unknown result type (might be due to invalid IL or missing references)
					if ((((Action)(ref a)).ClassJob.RowId == classJobId || (parent != 0 && ((Action)(ref a)).ClassJob.RowId == parent)) && !((Action)(ref a)).IsPvP)
					{
						ReadOnlySeString name = ((Action)(ref a)).Name;
						return !string.IsNullOrEmpty(((ReadOnlySeString)(ref name)).ExtractText());
					}
					return false;
				})
				orderby ((Action)(ref a)).ClassJobLevel, ((Action)(ref a)).RowId
				select a)
			{
				Action action = item;
				string text2;
				ReadOnlySeString val;
				if (!transients.TryGetRow(((Action)(ref action)).RowId, ref transient))
				{
					text2 = string.Empty;
				}
				else
				{
					val = ((ActionTransient)(ref transient)).Description;
					text2 = Summarise(((ReadOnlySeString)(ref val)).ExtractText());
				}
				string potency = text2;
				string cost = ((((Action)(ref action)).PrimaryCostType == 3) ? $"mp {((Action)(ref action)).PrimaryCostValue * 100,5}" : "mp     -");
				stringBuilder = text;
				StringBuilder stringBuilder4 = stringBuilder;
				handler = new StringBuilder.AppendInterpolatedStringHandler(60, 12, stringBuilder);
				handler.AppendFormatted(((Action)(ref action)).RowId, 6);
				handler.AppendLiteral(" | ");
				val = ((Action)(ref action)).Name;
				handler.AppendFormatted<string>(((ReadOnlySeString)(ref val)).ExtractText(), -28);
				handler.AppendLiteral(" | ");
				handler.AppendFormatted(((Action)(ref action)).ClassJobLevel, 3);
				handler.AppendLiteral(" | ");
				handler.AppendLiteral("cat ");
				handler.AppendFormatted(((Action)(ref action)).ActionCategory.RowId, 2);
				handler.AppendLiteral(" | cd ");
				handler.AppendFormatted(((Action)(ref action)).CooldownGroup, 3);
				handler.AppendLiteral("/");
				handler.AppendFormatted(((Action)(ref action)).AdditionalCooldownGroup, 3);
				handler.AppendLiteral(" | ");
				handler.AppendLiteral("cast ");
				handler.AppendFormatted((float)(int)((Action)(ref action)).Cast100ms * 0.1f, 4, "F1");
				handler.AppendLiteral("s | recast ");
				handler.AppendFormatted((float)(int)((Action)(ref action)).Recast100ms * 0.1f, 5, "F1");
				handler.AppendLiteral("s | ");
				handler.AppendFormatted(cost);
				handler.AppendLiteral(" | ");
				handler.AppendLiteral("chg ");
				handler.AppendFormatted(((Action)(ref action)).MaxCharges, 2);
				handler.AppendLiteral(" | rng ");
				handler.AppendFormatted(((Action)(ref action)).Range, 3);
				handler.AppendLiteral(" | ");
				handler.AppendFormatted(potency);
				stringBuilder4.AppendLine(ref handler);
			}
		}
		catch (Exception value)
		{
			stringBuilder = text;
			StringBuilder stringBuilder5 = stringBuilder;
			handler = new StringBuilder.AppendInterpolatedStringHandler(10, 1, stringBuilder);
			handler.AppendLiteral("# FAILED: ");
			handler.AppendFormatted(value);
			stringBuilder5.AppendLine(ref handler);
		}
		return text.ToString();
	}

	private static string Summarise(string description)
	{
		if (string.IsNullOrWhiteSpace(description))
		{
			return string.Empty;
		}
		IEnumerable<string> kept = (from sentence in description.Replace('\n', ' ').Replace("\r", string.Empty).Split('.', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
			where sentence.Contains("otency", StringComparison.OrdinalIgnoreCase) || sentence.Contains("Duration", StringComparison.OrdinalIgnoreCase) || sentence.Contains("Combo", StringComparison.OrdinalIgnoreCase)
			select sentence).Take(4);
		return string.Join(" | ", kept).Replace("potency of  ", "potency of <?> ", StringComparison.OrdinalIgnoreCase).Replace("Potency:  ", "Potency: <?> ", StringComparison.OrdinalIgnoreCase);
	}
}
