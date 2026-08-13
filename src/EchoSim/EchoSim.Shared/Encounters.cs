using System.Linq;

namespace EchoSim.Shared;

public static class Encounters
{
	public static readonly EncounterDef[] All = new EncounterDef[8]
	{
		new EncounterDef("fru", "Futures Rewritten (Ultimate)", "FRU", 1238u, "Ultimate"),
		new EncounterDef("dm", "Dancing Mad (Ultimate)", "UMAD", 1363u, "Ultimate"),
		new EncounterDef("unmaking", "The Unmaking (Extreme)", "Unmaking EX", 1362u, "Extreme"),
		new EncounterDef("m9s", "AAC Heavyweight M1 (Savage)", "M9S", 1321u, "Savage"),
		new EncounterDef("m10s", "AAC Heavyweight M2 (Savage)", "M10S", 1323u, "Savage"),
		new EncounterDef("m11s", "AAC Heavyweight M3 (Savage)", "M11S", 1325u, "Savage"),
		new EncounterDef("m12s-p1", "AAC Heavyweight M4 (Savage) - Phase 1", "M12S P1", 1327u, "Savage", 1),
		new EncounterDef("m12s-p2", "AAC Heavyweight M4 (Savage) - Phase 2", "M12S P2", 1327u, "Savage", 2)
	};

	public static EncounterDef[] InTerritory(uint territory)
	{
		return (from e in All
			where e.TerritoryId == territory
			orderby e.Phase
			select e).ToArray();
	}

	public static EncounterDef? ByKey(string? key)
	{
		if (key != null)
		{
			return All.FirstOrDefault((EncounterDef e) => e.Key == key);
		}
		return null;
	}
}
