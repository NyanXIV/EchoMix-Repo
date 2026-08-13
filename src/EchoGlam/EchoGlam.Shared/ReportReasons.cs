using System;

namespace EchoGlam.Shared;

public static class ReportReasons
{
	public const string NotAGlamour = "Not a Glamour";

	public const string Offensive = "Offensive or Hateful";

	public const string Sexual = "Sexual Content";

	public const string Modded = "Modded Clothing";

	public const string Spam = "Spam or Advertising";

	public static readonly string[] All = new string[5] { "Not a Glamour", "Offensive or Hateful", "Sexual Content", "Modded Clothing", "Spam or Advertising" };

	public const int MaximumNoteLength = 300;

	public static bool IsValid(string? reason)
	{
		if (reason != null)
		{
			return Array.IndexOf<string>(All, reason) >= 0;
		}
		return false;
	}
}
