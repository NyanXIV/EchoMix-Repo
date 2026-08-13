using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace EchoSim.Game;

public static class Lodestone
{
	private readonly record struct Cached(string? Url, DateTime At, bool Found);

	private const string SearchUrl = "https://na.finalfantasyxiv.com/lodestone/character/";

	private static readonly TimeSpan Freshness = TimeSpan.FromHours(12);

	private static readonly TimeSpan FailureFreshness = TimeSpan.FromMinutes(30L);

	private static readonly SemaphoreSlim Gate = new SemaphoreSlim(1, 1);

	private static readonly HttpClient Http = CreateClient();

	private static readonly Dictionary<string, Cached> Results = new Dictionary<string, Cached>();

	private static readonly object CacheGate = new object();

	private static readonly Regex EntryPattern = new Regex("class=\"entry__link\".*?</a>", RegexOptions.Compiled | RegexOptions.Singleline);

	private static readonly Regex AvatarPattern = new Regex("entry__chara__face\"><img src=\"([^\"]+)", RegexOptions.Compiled);

	private static readonly Regex NamePattern = new Regex("class=\"entry__name\">([^<]+)</p>", RegexOptions.Compiled);

	private static readonly Regex WorldPattern = new Regex("class=\"entry__world\">(?:<i[^>]*></i>)?([^<]+)</p>", RegexOptions.Compiled);

	private static HttpClient CreateClient()
	{
		HttpClient obj = new HttpClient
		{
			Timeout = TimeSpan.FromSeconds(10L)
		};
		string version = Assembly.GetExecutingAssembly().GetName().Version?.ToString() ?? "unknown";
		obj.DefaultRequestHeaders.Add("User-Agent", "EchoSim/" + version + " (FFXIV Dalamud plugin)");
		return obj;
	}

	public static async Task<string?> AvatarAsync(string character, string world, CancellationToken cancel)
	{
		string key = character.ToLowerInvariant() + "|" + world.ToLowerInvariant();
		Cached? cached = Fresh(key);
		if (cached.HasValue)
		{
			return cached.GetValueOrDefault().Url;
		}
		await Gate.WaitAsync(cancel).ConfigureAwait(continueOnCapturedContext: false);
		try
		{
			cached = Fresh(key);
			if (cached.HasValue)
			{
				return cached.GetValueOrDefault().Url;
			}
			string url = await SearchAsync(character, world, cancel).ConfigureAwait(continueOnCapturedContext: false);
			Remember(key, url);
			return url;
		}
		catch (Exception ex)
		{
			Plugin.Log.Debug($"EchoSim: Lodestone lookup failed for {character} ({world}): {ex.Message}", Array.Empty<object>());
			Remember(key, null);
			return null;
		}
		finally
		{
			Gate.Release();
		}
	}

	private static Cached? Fresh(string key)
	{
		lock (CacheGate)
		{
			if (!Results.TryGetValue(key, out var entry))
			{
				return null;
			}
			TimeSpan limit = (entry.Found ? Freshness : FailureFreshness);
			return (DateTime.UtcNow - entry.At < limit) ? new Cached?(entry) : ((Cached?)null);
		}
	}

	private static void Remember(string key, string? url)
	{
		lock (CacheGate)
		{
			Results[key] = new Cached(url, DateTime.UtcNow, url != null);
		}
	}

	private static async Task<string?> SearchAsync(string character, string world, CancellationToken cancel)
	{
		string url = $"{"https://na.finalfantasyxiv.com/lodestone/character/"}?q={Uri.EscapeDataString(character)}&worldname={Uri.EscapeDataString(world)}";
		foreach (var entry in Entries(await Http.GetStringAsync(url, cancel).ConfigureAwait(continueOnCapturedContext: false)))
		{
			if (string.Equals(entry.Name, character, StringComparison.OrdinalIgnoreCase) && string.Equals(entry.World.Split('[')[0].Trim(), world, StringComparison.OrdinalIgnoreCase))
			{
				return entry.Avatar;
			}
		}
		return null;
	}

	private static IEnumerable<(string Avatar, string Name, string World)> Entries(string html)
	{
		foreach (Match item in EntryPattern.Matches(html))
		{
			string block = item.Value;
			Match avatar = AvatarPattern.Match(block);
			Match name = NamePattern.Match(block);
			Match world = WorldPattern.Match(block);
			if (avatar.Success && name.Success && world.Success)
			{
				yield return (Avatar: avatar.Groups[1].Value, Name: WebUtility.HtmlDecode(name.Groups[1].Value).Trim(), World: WebUtility.HtmlDecode(world.Groups[1].Value).Trim());
			}
		}
	}
}
