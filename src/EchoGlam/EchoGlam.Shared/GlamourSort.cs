using System;

namespace EchoGlam.Shared;

public static class GlamourSort
{
	public const string Trending = "trending";

	public const string Top = "top";

	public const string Newest = "newest";

	public const string Favourites = "favourites";

	public static readonly string[] All = new string[4] { "trending", "top", "newest", "favourites" };

	public static bool IsValid(string? sort)
	{
		if (sort != null)
		{
			return Array.IndexOf<string>(All, sort) >= 0;
		}
		return false;
	}
}
