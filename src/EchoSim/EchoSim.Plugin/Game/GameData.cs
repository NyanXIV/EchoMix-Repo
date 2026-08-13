using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Dalamud.Game;
using Dalamud.Interface.Textures;
using Dalamud.Interface.Textures.TextureWraps;
using Dalamud.Plugin.Services;
using EchoSim.Sim;
using EchoSim.Sim.Analysis;
using EchoSim.Sim.Engine;
using EchoSim.Sim.Jobs;
using Lumina.Excel;
using Lumina.Excel.Sheets;
using Lumina.Text.ReadOnly;

namespace EchoSim.Game;

public static class GameData
{
	private static readonly Dictionary<uint, SubStat> ParamToSubStat = new Dictionary<uint, SubStat>
	{
		[19u] = SubStat.Tenacity,
		[22u] = SubStat.DirectHit,
		[27u] = SubStat.Crit,
		[44u] = SubStat.Determination,
		[45u] = SubStat.Speed
	};

	private const uint MealCategory = 46u;

	private static List<FoodDef>? foodCache;

	private static volatile bool foodsLoading;

	private static Dictionary<string, uint>? actionIconCache;

	private static volatile bool actionIconsLoading;

	private const byte GlobalCooldownGroup = 58;

	private const ushort MinGcdRecast = 10;

	private static readonly HashSet<uint> Mudras = new HashSet<uint> { 2259u, 2261u, 2263u, 18805u, 18806u, 18807u };

	public static void WarmFoods()
	{
		if (foodCache != null || foodsLoading)
		{
			return;
		}
		foodsLoading = true;
		Task.Run(delegate
		{
			try
			{
				LoadFoods();
			}
			catch (Exception ex)
			{
				Plugin.Log.Error(ex, "EchoSim: could not load food data", Array.Empty<object>());
			}
			finally
			{
				foodsLoading = false;
			}
		});
	}

	public static IReadOnlyList<FoodDef> Foods()
	{
		if (foodCache != null)
		{
			return foodCache;
		}
		WarmFoods();
		return [FoodDef.None];
	}

	private static void LoadFoods()
	{
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Unknown result type (might be due to invalid IL or missing references)
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_004a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_007f: Unknown result type (might be due to invalid IL or missing references)
		//IL_008f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0094: Unknown result type (might be due to invalid IL or missing references)
		//IL_0098: Unknown result type (might be due to invalid IL or missing references)
		//IL_009d: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00a6: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00bd: Unknown result type (might be due to invalid IL or missing references)
		//IL_00dc: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e1: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ea: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f0: Unknown result type (might be due to invalid IL or missing references)
		//IL_00f5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00fe: Unknown result type (might be due to invalid IL or missing references)
		//IL_0103: Unknown result type (might be due to invalid IL or missing references)
		//IL_0171: Unknown result type (might be due to invalid IL or missing references)
		//IL_0176: Unknown result type (might be due to invalid IL or missing references)
		List<(int, FoodDef)> found = new List<(int, FoodDef)>();
		try
		{
			ExcelSheet<Item> excelSheet = Plugin.DataManager.GetExcelSheet<Item>((ClientLanguage?)null, (string)null);
			ExcelSheet<ItemFood> foods = Plugin.DataManager.GetExcelSheet<ItemFood>((ClientLanguage?)null, (string)null);
			Enumerator<Item> enumerator = excelSheet.GetEnumerator();
			try
			{
				ItemFood foodRow = default(ItemFood);
				while (enumerator.MoveNext())
				{
					Item item = enumerator.Current;
					int itemLevel = (int)((Item)(ref item)).LevelItem.RowId;
					if (itemLevel < 640 || ((Item)(ref item)).ItemUICategory.RowId != 46 || !((Item)(ref item)).ItemAction.IsValid)
					{
						continue;
					}
					ItemAction itemAction = ((Item)(ref item)).ItemAction.Value;
					if (((ItemAction)(ref itemAction)).Data.Count < 2 || !foods.TryGetRow((uint)((ItemAction)(ref itemAction)).Data[1], ref foodRow))
					{
						continue;
					}
					List<FoodParam> stats = new List<FoodParam>();
					Enumerator<ParamsStruct> enumerator2 = ((ItemFood)(ref foodRow)).Params.GetEnumerator();
					try
					{
						while (enumerator2.MoveNext())
						{
							ParamsStruct p = enumerator2.Current;
							if (ParamToSubStat.TryGetValue(((ParamsStruct)(ref p)).BaseParam.RowId, out var stat) && ((ParamsStruct)(ref p)).IsRelative && ((ParamsStruct)(ref p)).ValueHQ > 0)
							{
								stats.Add(new FoodParam(stat, ((ParamsStruct)(ref p)).ValueHQ, ((ParamsStruct)(ref p)).MaxHQ));
							}
						}
					}
					finally
					{
						((IDisposable)enumerator2/*cast due to constrained. prefix*/).Dispose();
					}
					if (stats.Count != 0)
					{
						FoodDef foodDef = new FoodDef();
						ReadOnlySeString name = ((Item)(ref item)).Name;
						foodDef.Name = ((ReadOnlySeString)(ref name)).ExtractText();
						foodDef.ItemId = ((Item)(ref item)).RowId;
						foodDef.IconId = ((Item)(ref item)).Icon;
						foodDef.Params = stats;
						found.Add((itemLevel, foodDef));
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
			Plugin.Log.Error(ex, "Could not read the food list from game data", Array.Empty<object>());
		}
		List<FoodDef> list = new List<FoodDef>();
		list.Add(FoodDef.None);
		list.AddRange(from x in found
			orderby x.ItemLevel descending, x.Food.Name
			select x.Food);
		foodCache = list;
		Plugin.Log.Information($"EchoSim: loaded {foodCache.Count - 1} foods from game data.", Array.Empty<object>());
	}

	public static FoodDef FoodById(uint itemId)
	{
		return Foods().FirstOrDefault((FoodDef f) => f.ItemId == itemId) ?? FoodDef.None;
	}

	public static uint ActionIcon(string simActionName)
	{
		if (actionIconCache == null)
		{
			WarmActionIcons();
			return 0u;
		}
		string name = Normalise(simActionName);
		return actionIconCache.GetValueOrDefault(name);
	}

	public static void WarmActionIcons()
	{
		if (actionIconCache != null || actionIconsLoading)
		{
			return;
		}
		actionIconsLoading = true;
		Task.Run(delegate
		{
			try
			{
				actionIconCache = BuildActionIcons();
			}
			catch (Exception ex)
			{
				Plugin.Log.Error(ex, "EchoSim: could not build the action icon map", Array.Empty<object>());
			}
			finally
			{
				actionIconsLoading = false;
			}
		});
	}

	private static string Normalise(string simActionName)
	{
		string name = simActionName;
		int suffix = name.LastIndexOf(" (", StringComparison.Ordinal);
		if (suffix > 0 && name.EndsWith(')'))
		{
			name = name.Substring(0, suffix);
		}
		return name switch
		{
			"Gemdraught" => "Gemdraught", 
			"Auto-attack" => "Attack", 
			"Dance Step" => "Emboite", 
			_ => name, 
		};
	}

	private static int Rank(Action action)
	{
		//IL_0012: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		int score = 0;
		if (((Action)(ref action)).ClassJobLevel > 0)
		{
			score += 4;
		}
		if (((Action)(ref action)).ClassJob.RowId != uint.MaxValue)
		{
			score += 2;
		}
		if (((Action)(ref action)).IsPlayerAction)
		{
			score += 2;
		}
		if (!((Action)(ref action)).IsPvP)
		{
			score++;
		}
		return score;
	}

	private static Dictionary<string, uint> BuildActionIcons()
	{
		//IL_002a: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0034: Unknown result type (might be due to invalid IL or missing references)
		//IL_0039: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0125: Unknown result type (might be due to invalid IL or missing references)
		//IL_012a: Unknown result type (might be due to invalid IL or missing references)
		//IL_005f: Unknown result type (might be due to invalid IL or missing references)
		Dictionary<string, uint> map = new Dictionary<string, uint>(StringComparer.OrdinalIgnoreCase);
		Dictionary<string, int> scores = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
		try
		{
			Enumerator<Action> enumerator = Plugin.DataManager.GetExcelSheet<Action>((ClientLanguage?)null, (string)null).GetEnumerator();
			try
			{
				while (enumerator.MoveNext())
				{
					Action action = enumerator.Current;
					ReadOnlySeString name = ((Action)(ref action)).Name;
					string name2 = ((ReadOnlySeString)(ref name)).ExtractText();
					if (!string.IsNullOrEmpty(name2) && ((Action)(ref action)).Icon != 0)
					{
						int score = Rank(action);
						if (!scores.TryGetValue(name2, out var best) || best < score)
						{
							scores[name2] = score;
							map[name2] = ((Action)(ref action)).Icon;
						}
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
			Plugin.Log.Error(ex, "Could not read action icons from game data", Array.Empty<object>());
		}
		try
		{
			Item gemdraught = (from i in ((IEnumerable<Item>)Plugin.DataManager.GetExcelSheet<Item>((ClientLanguage?)null, (string)null)).Where(delegate(Item i)
				{
					//IL_0002: Unknown result type (might be due to invalid IL or missing references)
					//IL_0007: Unknown result type (might be due to invalid IL or missing references)
					ReadOnlySeString name3 = ((Item)(ref i)).Name;
					return ((ReadOnlySeString)(ref name3)).ExtractText().Contains("Gemdraught", StringComparison.OrdinalIgnoreCase);
				})
				orderby ((Item)(ref i)).LevelItem.RowId descending
				select i).FirstOrDefault();
			if (((Item)(ref gemdraught)).Icon != 0)
			{
				map["Gemdraught"] = ((Item)(ref gemdraught)).Icon;
			}
		}
		catch (Exception ex2)
		{
			Plugin.Log.Error(ex2, "Could not resolve the Gemdraught icon", Array.Empty<object>());
		}
		return map;
	}

	public static void LogMissingIcons(IEnumerable<string> simActionNames)
	{
		List<string> missing = (from n in simActionNames.Distinct()
			where ActionIcon(n) == 0
			select n).ToList();
		if (missing.Count > 0)
		{
			Plugin.Log.Warning("EchoSim: no icon for " + string.Join(", ", missing), Array.Empty<object>());
		}
	}

	public static string ActionName(uint actionId)
	{
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		if (actionId == 0)
		{
			return string.Empty;
		}
		try
		{
			Action action = default(Action);
			string result;
			if (!Plugin.DataManager.GetExcelSheet<Action>((ClientLanguage?)null, (string)null).TryGetRow(actionId, ref action))
			{
				result = string.Empty;
			}
			else
			{
				ReadOnlySeString name = ((Action)(ref action)).Name;
				result = ((ReadOnlySeString)(ref name)).ExtractText();
			}
			return result;
		}
		catch
		{
			return string.Empty;
		}
	}

	public static bool IsGcdAction(uint actionId)
	{
		if (actionId == 0)
		{
			return false;
		}
		if (Mudras.Contains(actionId))
		{
			return false;
		}
		try
		{
			Action action = default(Action);
			if (!Plugin.DataManager.GetExcelSheet<Action>((ClientLanguage?)null, (string)null).TryGetRow(actionId, ref action))
			{
				return false;
			}
			return (((Action)(ref action)).CooldownGroup == 58 || ((Action)(ref action)).AdditionalCooldownGroup == 58) && ((Action)(ref action)).Recast100ms >= 10;
		}
		catch
		{
			return false;
		}
	}

	public static void VerifyJobModifiers()
	{
		try
		{
			ExcelSheet<ClassJob> sheet = Plugin.DataManager.GetExcelSheet<ClassJob>((ClientLanguage?)null, (string)null);
			ClassJob row = default(ClassJob);
			foreach (uint jobId in JobRegistry.Implemented)
			{
				JobDefinition definition = JobRegistry.For(jobId);
				if (sheet.TryGetRow(jobId, ref row))
				{
					IJobSim sim = definition.CreateSim();
					ushort actual = sim.MainAttribute switch
					{
						MainAttribute.Strength => ((ClassJob)(ref row)).ModifierStrength, 
						MainAttribute.Dexterity => ((ClassJob)(ref row)).ModifierDexterity, 
						MainAttribute.Intelligence => ((ClassJob)(ref row)).ModifierIntelligence, 
						MainAttribute.Mind => ((ClassJob)(ref row)).ModifierMind, 
						_ => ((ClassJob)(ref row)).ModifierStrength, 
					};
					int modelled = sim.MainStatModifier;
					if (actual != modelled)
					{
						double perPoint = (double)LevelStats.Lv100.BaseMainStat / 1000.0;
						Plugin.Log.Warning($"EchoSim: {definition.Name}'s main-stat modifier is {modelled} in the sim but {actual} in game data. Damage for this job is off by roughly {(double)Math.Abs(actual - modelled) * perPoint:F1} weapon-damage points.", Array.Empty<object>());
					}
				}
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.Error(ex, "Could not verify job main-stat modifiers against game data", Array.Empty<object>());
		}
	}

	public static void VerifyAnalysisActions()
	{
		try
		{
			if (actionIconCache == null)
			{
				actionIconCache = BuildActionIcons();
			}
			List<string> unresolved = new List<string>();
			foreach (uint jobId in JobRegistry.Implemented)
			{
				JobDefinition definition = JobRegistry.For(jobId);
				foreach (ActionDef action in RotationAnalysis.AuditedCooldowns(definition.CreateSim()))
				{
					if (ActionIcon(action.Name) == 0)
					{
						unresolved.Add(definition.Name + ": " + action.Name);
					}
					unresolved.AddRange(from alias in action.LogAliases
						where ActionIcon(alias) == 0
						select $"{definition.Name}: {action.Name} -> {alias}");
				}
			}
			if (unresolved.Count > 0)
			{
				Plugin.Log.Warning("EchoSim: the log analysis audits these cooldowns but the game's Action sheet has no row by that name, so a parse can never match them - " + string.Join(", ", unresolved), Array.Empty<object>());
			}
			WarnOnUndeclaredTransformations();
		}
		catch (Exception ex)
		{
			Plugin.Log.Error(ex, "Could not verify the analysed cooldown names against game data", Array.Empty<object>());
		}
	}

	private static void WarnOnUndeclaredTransformations()
	{
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0021: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_005d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0062: Unknown result type (might be due to invalid IL or missing references)
		//IL_009a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0181: Unknown result type (might be due to invalid IL or missing references)
		//IL_0186: Unknown result type (might be due to invalid IL or missing references)
		ExcelSheet<Action> sheet = Plugin.DataManager.GetExcelSheet<Action>((ClientLanguage?)null, (string)null);
		Dictionary<byte, List<Action>> transformed = new Dictionary<byte, List<Action>>();
		Enumerator<Action> enumerator = sheet.GetEnumerator();
		try
		{
			while (enumerator.MoveNext())
			{
				Action row = enumerator.Current;
				if (((Action)(ref row)).ClassJob.RowId != 0 || ((Action)(ref row)).CooldownGroup == 0 || ((Action)(ref row)).IsPlayerAction || ((Action)(ref row)).IsPvP)
				{
					continue;
				}
				ReadOnlySeString name = ((Action)(ref row)).Name;
				if (!string.IsNullOrEmpty(((ReadOnlySeString)(ref name)).ExtractText()))
				{
					if (!transformed.TryGetValue(((Action)(ref row)).CooldownGroup, out var list))
					{
						list = (transformed[((Action)(ref row)).CooldownGroup] = new List<Action>());
					}
					list.Add(row);
				}
			}
		}
		finally
		{
			((IDisposable)enumerator/*cast due to constrained. prefix*/).Dispose();
		}
		List<string> undeclared = new List<string>();
		foreach (uint jobId in JobRegistry.Implemented)
		{
			JobDefinition definition = JobRegistry.For(jobId);
			IReadOnlyDictionary<string, ActionDef> modelled = definition.CreateSim().Actions;
			foreach (ActionDef action in RotationAnalysis.AuditedCooldowns(definition.CreateSim()))
			{
				if (action.LogAliases.Length != 0)
				{
					continue;
				}
				Action own = ((IEnumerable<Action>)sheet).FirstOrDefault(delegate(Action r)
				{
					//IL_0002: Unknown result type (might be due to invalid IL or missing references)
					//IL_0007: Unknown result type (might be due to invalid IL or missing references)
					//IL_001e: Unknown result type (might be due to invalid IL or missing references)
					//IL_0023: Unknown result type (might be due to invalid IL or missing references)
					if (((Action)(ref r)).ClassJob.RowId == jobId)
					{
						ReadOnlySeString name2 = ((Action)(ref r)).Name;
						return ((ReadOnlySeString)(ref name2)).ExtractText() == action.Name;
					}
					return false;
				});
				if (((Action)(ref own)).RowId == 0 || !transformed.TryGetValue(((Action)(ref own)).CooldownGroup, out var siblings))
				{
					continue;
				}
				List<string> names = siblings.Where(delegate(Action s)
				{
					//IL_0002: Unknown result type (might be due to invalid IL or missing references)
					//IL_0007: Unknown result type (might be due to invalid IL or missing references)
					//IL_0015: Unknown result type (might be due to invalid IL or missing references)
					//IL_001a: Unknown result type (might be due to invalid IL or missing references)
					//IL_0062: Unknown result type (might be due to invalid IL or missing references)
					//IL_0067: Unknown result type (might be due to invalid IL or missing references)
					if (((Action)(ref s)).ClassJobCategory.RowId == ((Action)(ref own)).ClassJobCategory.RowId && ((Action)(ref s)).AdditionalCooldownGroup == ((Action)(ref own)).AdditionalCooldownGroup && ((Action)(ref s)).Recast100ms == ((Action)(ref own)).Recast100ms && ((Action)(ref s)).MaxCharges == ((Action)(ref own)).MaxCharges)
					{
						ReadOnlySeString name2 = ((Action)(ref s)).Name;
						return ((ReadOnlySeString)(ref name2)).ExtractText() != action.Name;
					}
					return false;
				}).Select(delegate(Action s)
				{
					//IL_0002: Unknown result type (might be due to invalid IL or missing references)
					//IL_0007: Unknown result type (might be due to invalid IL or missing references)
					ReadOnlySeString name2 = ((Action)(ref s)).Name;
					return ((ReadOnlySeString)(ref name2)).ExtractText();
				}).Distinct()
					.ToList();
				if (names.Count > 0 && !names.Any(modelled.ContainsKey))
				{
					undeclared.Add($"{definition.Name}: {action.Name} logs as {string.Join("/", names)}");
				}
			}
		}
		if (undeclared.Count > 0)
		{
			Plugin.Log.Warning("EchoSim: these audited cooldowns transform into another action, so a parse never records them under the modelled name and the analysis will report them as unused. They need ActionDef.LogAliases - " + string.Join("; ", undeclared), Array.Empty<object>());
		}
	}

	public static IDalamudTextureWrap? Icon(uint iconId)
	{
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_001c: Unknown result type (might be due to invalid IL or missing references)
		if (iconId == 0)
		{
			return null;
		}
		try
		{
			ITextureProvider textureProvider = Plugin.TextureProvider;
			GameIconLookup val = new GameIconLookup(iconId, false, true, (ClientLanguage?)null);
			return textureProvider.GetFromGameIcon(ref val).GetWrapOrDefault((IDalamudTextureWrap)null);
		}
		catch
		{
			return null;
		}
	}
}
