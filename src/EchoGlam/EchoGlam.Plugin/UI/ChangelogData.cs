namespace EchoGlam.UI;

public static class ChangelogData
{
	public static readonly ChangelogEntry[] Entries = new ChangelogEntry[2]
	{
		new ChangelogEntry("1.0.0.2", new string[7] { "Paired weapons like a Ninja's daggers now change and hide as a pair, instead of only the main hand.", "Dyes are grouped by colour family, so similar shades sit together.", "Right-click an item in the picker to wear it and open its dyes.", "The dye you pick carries onto the next item you put on, including past pieces that cannot be dyed.", "Leaving the dye view puts you back where you were in the item list.", "Added a search box to the dye picker.", "The slot name, its buttons, the filters and the search now stay put as you scroll the list." }),
		new ChangelogEntry("1.0.0.1", new string[2] { "Added an Owned filter to the item picker, for gear in your inventory, armoury, saddlebag, armoire, glamour dresser and retainers.", "Fixed right-clicking a piece in the Dressing Room not taking it off after Load Current." })
	};

	public static string LatestVersion
	{
		get
		{
			if (Entries.Length == 0)
			{
				return string.Empty;
			}
			return Entries[0].Version;
		}
	}
}
