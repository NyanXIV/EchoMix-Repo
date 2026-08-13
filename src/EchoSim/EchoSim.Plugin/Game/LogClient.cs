using System;
using System.Linq;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using EchoSim.Shared;
using Newtonsoft.Json;

namespace EchoSim.Game;

public static class LogClient
{
	private static readonly HttpClient Http = new HttpClient
	{
		Timeout = TimeSpan.FromSeconds(60L)
	};

	private static string BaseUrl => RelayEndpoints.BaseUrl;

	public static string? ParseReportCode(string input)
	{
		if (string.IsNullOrWhiteSpace(input))
		{
			return null;
		}
		string text = input.Trim();
		int marker = text.IndexOf("/reports/", StringComparison.OrdinalIgnoreCase);
		if (marker >= 0)
		{
			text = text.Substring(marker + "/reports/".Length);
		}
		char[] array = new char[3] { '#', '?', '/' };
		foreach (char separator in array)
		{
			int at = text.IndexOf(separator);
			if (at > 0)
			{
				text = text.Substring(0, at);
			}
		}
		text = text.Trim();
		int i = text.Length;
		if (i < 8 || i > 32 || !text.All(char.IsLetterOrDigit))
		{
			return null;
		}
		return text;
	}

	public static async Task<LogReportInfo> GetReportAsync(string code, CancellationToken cancel)
	{
		return await GetAsync<LogReportInfo>(BaseUrl + "/report/" + code, cancel).ConfigureAwait(continueOnCapturedContext: false);
	}

	public static async Task<LogFightDetail> GetFightAsync(string code, int fightId, int sourceId, CancellationToken cancel)
	{
		return await GetAsync<LogFightDetail>($"{BaseUrl}/report/{code}/{fightId}/{sourceId}", cancel).ConfigureAwait(continueOnCapturedContext: false);
	}

	private static async Task<T> GetAsync<T>(string url, CancellationToken cancel)
	{
		using HttpResponseMessage response = await Http.GetAsync(url, cancel).ConfigureAwait(continueOnCapturedContext: false);
		string body = await response.Content.ReadAsStringAsync(cancel).ConfigureAwait(continueOnCapturedContext: false);
		if (!response.IsSuccessStatusCode)
		{
			LogError error = TryDeserialise<LogError>(body);
			throw new InvalidOperationException(string.IsNullOrWhiteSpace(error?.Message) ? $"The log service returned {(int)response.StatusCode}." : error.Message);
		}
		T val = TryDeserialise<T>(body);
		if (val == null)
		{
			throw new InvalidOperationException("The log service returned something unreadable.");
		}
		return val;
	}

	private static T? TryDeserialise<T>(string body)
	{
		try
		{
			return JsonConvert.DeserializeObject<T>(body);
		}
		catch
		{
			return default(T);
		}
	}
}
