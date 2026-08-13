using System;
using System.Collections.Generic;

namespace EchoSim.UI;

public static class PodiumTitles
{
	private static readonly string[] Fallback = new string[3] { "Undisputed Champion", "Prime Contender", "Rising Challenger" };

	private static readonly Dictionary<uint, string[]> Titles = new Dictionary<uint, string[]>
	{
		[19u] = new string[3] { "Undisputed Oath", "Bulwark Contender", "Rising Squire" },
		[21u] = new string[3] { "Undisputed Fury", "Savage Contender", "Rising Warbeast" },
		[32u] = new string[3] { "Undisputed Darkness", "Shadowed Contender", "Rising Abyss" },
		[37u] = new string[3] { "Undisputed Gunblade", "Powder Contender", "Rising Gunhand" },
		[20u] = new string[3] { "Undisputed Fist", "Ironfist Contender", "Rising Chakra" },
		[22u] = new string[3] { "Undisputed Lance", "Azure Contender", "Rising Wyrm" },
		[30u] = new string[3] { "Undisputed Shinobi", "Silent Contender", "Rising Shadow" },
		[34u] = new string[3] { "Undisputed Blade", "Bushido Contender", "Rising Ronin" },
		[39u] = new string[3] { "Undisputed Scythe", "Voidbound Contender", "Rising Wraith" },
		[41u] = new string[3] { "Undisputed Fangs", "Venomous Contender", "Rising Serpent" },
		[23u] = new string[3] { "Undisputed Muse", "Ringside Contender", "Rising Minstrel" },
		[31u] = new string[3] { "Undisputed Deadeye", "Brass Contender", "Rising Gunsmith" },
		[38u] = new string[3] { "Undisputed Footwork", "Feather Contender", "Rising Encore" },
		[25u] = new string[3] { "Undisputed Elements", "Umbral Contender", "Rising Ember" },
		[27u] = new string[3] { "Undisputed Primal", "Titan Contender", "Rising Carbuncle" },
		[35u] = new string[3] { "Undisputed Balance", "Duelist Contender", "Rising Rapier" },
		[42u] = new string[3] { "Undisputed Canvas", "Palette Contender", "Rising Brush" },
		[24u] = new string[3] { "Undisputed Grace", "Sacred Contender", "Rising Lily" },
		[28u] = new string[3] { "Undisputed Tactics", "Nymian Contender", "Rising Grimoire" },
		[33u] = new string[3] { "Undisputed Stars", "Fortune Contender", "Rising Diviner" },
		[40u] = new string[3] { "Undisputed Noulith", "Aether Contender", "Rising Physician" }
	};

	public static string For(uint jobId, int rank)
	{
		int index = Math.Clamp(rank, 1, 3) - 1;
		if (!Titles.TryGetValue(jobId, out string[] set))
		{
			return Fallback[index];
		}
		return set[index];
	}
}
