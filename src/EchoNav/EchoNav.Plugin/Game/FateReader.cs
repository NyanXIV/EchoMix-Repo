using System.Collections.Generic;
using Dalamud.Game.ClientState.Fates;
using Dalamud.Plugin.Services;

namespace EchoNav.Game;

public sealed class FateReader(IFateTable fateTable)
{
	public IReadOnlyList<NavTarget> Read()
	{
		//IL_001f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0024: Unknown result type (might be due to invalid IL or missing references)
		//IL_0025: Unknown result type (might be due to invalid IL or missing references)
		//IL_0027: Unknown result type (might be due to invalid IL or missing references)
		//IL_0029: Invalid comparison between Unknown and I4
		//IL_00ae: Unknown result type (might be due to invalid IL or missing references)
		//IL_00b3: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c8: Unknown result type (might be due to invalid IL or missing references)
		//IL_00ce: Invalid comparison between Unknown and I4
		List<NavTarget> results = new List<NavTarget>();
		foreach (IFate fate in (IEnumerable<IFate>)fateTable)
		{
			FateState state = fate.State;
			if (state - 7 > 1)
			{
				results.Add(new NavTarget
				{
					Kind = NavTargetKind.Fate,
					Id = fate.FateId,
					Name = fate.Name.TextValue,
					TypeLabel = "FATE",
					Position = fate.Position,
					Radius = fate.Radius,
					Progress = fate.Progress,
					SecondsRemaining = fate.TimeRemaining,
					StartedAtEpoch = fate.StartTimeEpoch,
					StateLabel = ((object)fate.State/*cast due to constrained. prefix*/).ToString(),
					IsEngageable = ((int)fate.State == 4),
					MapIconId = fate.MapIconId,
					Level = fate.Level
				});
			}
		}
		return results;
	}
}
