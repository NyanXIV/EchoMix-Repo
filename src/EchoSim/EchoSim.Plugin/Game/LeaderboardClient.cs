using System;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using EchoSim.Shared;
using Newtonsoft.Json;

namespace EchoSim.Game;

public static class LeaderboardClient
{
	private static readonly HttpClient Http = new HttpClient
	{
		Timeout = TimeSpan.FromSeconds(30L)
	};

	private static string BaseUrl => RelayEndpoints.BaseUrl;

	public static async Task<LeaderboardBoard> GetBoardAsync(string encounter, uint jobId, int limit, string ownerKey, CancellationToken cancel)
	{
		string url = $"{BaseUrl}/leaderboard/{encounter}/{jobId}?limit={limit}&owner={Uri.EscapeDataString(ownerKey)}";
		using HttpResponseMessage response = await Http.GetAsync(url, cancel).ConfigureAwait(continueOnCapturedContext: false);
		string body = await response.Content.ReadAsStringAsync(cancel).ConfigureAwait(continueOnCapturedContext: false);
		if (!response.IsSuccessStatusCode)
		{
			throw new InvalidOperationException(Explain(body, response.StatusCode.ToString()));
		}
		return JsonConvert.DeserializeObject<LeaderboardBoard>(body) ?? throw new InvalidOperationException("The leaderboard sent back nothing readable.");
	}

	public static async Task<LeaderboardProfile?> GetProfileAsync(string character, string world, string ownerKey, CancellationToken cancel)
	{
		string url = $"{BaseUrl}/leaderboard/profile/{Uri.EscapeDataString(world)}/{Uri.EscapeDataString(character)}?owner={Uri.EscapeDataString(ownerKey)}";
		using HttpResponseMessage response = await Http.GetAsync(url, cancel).ConfigureAwait(continueOnCapturedContext: false);
		string body = await response.Content.ReadAsStringAsync(cancel).ConfigureAwait(continueOnCapturedContext: false);
		if (response.StatusCode == HttpStatusCode.NotFound)
		{
			return null;
		}
		if (!response.IsSuccessStatusCode)
		{
			throw new InvalidOperationException(Explain(body, response.StatusCode.ToString()));
		}
		return JsonConvert.DeserializeObject<LeaderboardProfile>(body) ?? throw new InvalidOperationException("The profile came back unreadable.");
	}

	public static Task<LeaderboardSubmitResult> SubmitAsync(LeaderboardSubmission submission, CancellationToken cancel)
	{
		return PostAsync(BaseUrl + "/leaderboard/submit", submission, cancel);
	}

	private static async Task<LeaderboardSubmitResult> PostAsync(string url, LeaderboardSubmission payload, CancellationToken cancel)
	{
		using StringContent content = new StringContent(JsonConvert.SerializeObject((object)payload), Encoding.UTF8, "application/json");
		using HttpResponseMessage response = await Http.PostAsync(url, content, cancel).ConfigureAwait(continueOnCapturedContext: false);
		string body = await response.Content.ReadAsStringAsync(cancel).ConfigureAwait(continueOnCapturedContext: false);
		if (!response.IsSuccessStatusCode)
		{
			return new LeaderboardSubmitResult
			{
				Accepted = false,
				Reason = Explain(body, response.StatusCode.ToString())
			};
		}
		return JsonConvert.DeserializeObject<LeaderboardSubmitResult>(body) ?? new LeaderboardSubmitResult
		{
			Accepted = false,
			Reason = "No answer from the leaderboard."
		};
	}

	private static string Explain(string body, string fallback)
	{
		try
		{
			LogError error = JsonConvert.DeserializeObject<LogError>(body);
			if (!string.IsNullOrWhiteSpace(error?.Message))
			{
				return error.Message;
			}
		}
		catch
		{
		}
		return fallback;
	}
}
