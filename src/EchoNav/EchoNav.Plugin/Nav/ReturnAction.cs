using System;
using Dalamud.Game;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.Game;
using Lumina.Excel;
using Lumina.Excel.Sheets;
using Lumina.Text.ReadOnly;

namespace EchoNav.Nav;

public sealed class ReturnAction(IDataManager dataManager, ICondition condition)
{
	private const string ActionName = "Occult Return";

	public const float CostInYalms = 200f;

	private uint? actionId;

	private bool searched;

	public uint? ActionId
	{
		get
		{
			//IL_0030: Unknown result type (might be due to invalid IL or missing references)
			//IL_0035: Unknown result type (might be due to invalid IL or missing references)
			//IL_003a: Unknown result type (might be due to invalid IL or missing references)
			//IL_003f: Unknown result type (might be due to invalid IL or missing references)
			//IL_0042: Unknown result type (might be due to invalid IL or missing references)
			//IL_0047: Unknown result type (might be due to invalid IL or missing references)
			if (searched)
			{
				return actionId;
			}
			searched = true;
			try
			{
				ExcelSheet<Action> sheet = dataManager.GetExcelSheet<Action>((ClientLanguage?)null, (string)null);
				if (sheet != null)
				{
					Enumerator<Action> enumerator = sheet.GetEnumerator();
					try
					{
						while (enumerator.MoveNext())
						{
							Action row = enumerator.Current;
							ReadOnlySeString name = ((Action)(ref row)).Name;
							if (string.Equals(((ReadOnlySeString)(ref name)).ExtractText(), "Occult Return", StringComparison.OrdinalIgnoreCase))
							{
								actionId = ((Action)(ref row)).RowId;
								break;
							}
						}
					}
					finally
					{
						((IDisposable)enumerator/*cast due to constrained. prefix*/).Dispose();
					}
				}
			}
			catch (Exception ex)
			{
				Plugin.Log.Warning(ex, "[EchoNav] Could not look up the Return action", Array.Empty<object>());
			}
			return actionId;
		}
	}

	public uint LastStatus { get; private set; }

	public unsafe bool IsAvailable
	{
		get
		{
			uint? num = ActionId;
			if (num.HasValue)
			{
				uint id = num.GetValueOrDefault();
				if (condition[(ConditionFlag)26] || condition[(ConditionFlag)45])
				{
					return false;
				}
				try
				{
					ActionManager* manager = ActionManager.Instance();
					if (manager == null)
					{
						return false;
					}
					LastStatus = ((ActionManager)manager).GetActionStatus((ActionType)1, id, 3758096384uL, true, true, (uint*)null);
					return LastStatus == 0;
				}
				catch (Exception ex)
				{
					Plugin.Log.Warning(ex, "[EchoNav] Could not check the Return action", Array.Empty<object>());
					return false;
				}
			}
			return false;
		}
	}

	public unsafe bool Use()
	{
		uint? num = ActionId;
		if (num.HasValue)
		{
			uint id = num.GetValueOrDefault();
			try
			{
				ActionManager* manager = ActionManager.Instance();
				return manager != null && ((ActionManager)manager).UseAction((ActionType)1, id, 3758096384uL, 0u, (UseActionMode)0, 0u, (bool*)null);
			}
			catch (Exception ex)
			{
				Plugin.Log.Warning(ex, "[EchoNav] Could not use the Return action", Array.Empty<object>());
				return false;
			}
		}
		return false;
	}
}
