namespace EchoNav.UI;

public static class ChangelogData
{
	public static readonly ChangelogEntry[] Entries = new ChangelogEntry[1]
	{
		new ChangelogEntry("1.0.0.1", new string[3] { "EchoNav now follows Dalamud's UI scale. At anything above 100% the window kept its original size while the text inside it grew, so labels were cut off mid-word, the distance on a card printed over the encounter's name, and the settings ran out through the side of their own panels. Every part of the plugin is measured against your scale now - the window, the cards, the tabs, the sliders and the bug report box.", "Buttons take their size from what is written on them rather than from a fixed number, so a label can no longer be wider than the button holding it.", "Icons sitting next to a label were very slightly right of centre. They are centred now, which is worth a line here only because it is the sort of thing that reads as sloppy without ever being obvious enough to report." })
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
