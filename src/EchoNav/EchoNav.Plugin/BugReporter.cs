using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace EchoNav;

public static class BugReporter
{
	public enum SendState
	{
		Idle,
		Sending,
		Sent,
		Failed
	}

	public const string DiscordInvite = "https://discord.gg/nJauXrNWx3";

	private const string RelayBaseUrl = "https://echoxiv.com/api/echonav";

	private static readonly HttpClient Http = new HttpClient
	{
		Timeout = TimeSpan.FromSeconds(20L)
	};

	public static SendState State { get; private set; } = SendState.Idle;

	public static string LastError { get; private set; } = string.Empty;

	public static void Reset()
	{
		State = SendState.Idle;
		LastError = string.Empty;
	}

	public static void Send(BugReport report)
	{
		if (State == SendState.Sending || string.IsNullOrWhiteSpace(report.Description))
		{
			return;
		}
		State = SendState.Sending;
		LastError = string.Empty;
		Task.Run(async delegate
		{
			_ = 1;
			try
			{
				string json = JsonConvert.SerializeObject((object)report);
				using StringContent content = new StringContent(json, Encoding.UTF8, "application/json");
				HttpResponseMessage response = await Http.PostAsync("https://echoxiv.com/api/echonav/bugreport", content).ConfigureAwait(continueOnCapturedContext: false);
				string body = await response.Content.ReadAsStringAsync().ConfigureAwait(continueOnCapturedContext: false);
				if (!response.IsSuccessStatusCode)
				{
					State = SendState.Failed;
					BugReportAck ack = TryRead(body);
					LastError = (string.IsNullOrWhiteSpace(ack?.Error) ? $"The relay returned {(int)response.StatusCode}." : ack.Error);
					return;
				}
				State = SendState.Sent;
			}
			catch (Exception ex)
			{
				State = SendState.Failed;
				LastError = ex.Message;
				Plugin.Log.Error(ex, "[EchoNav] Bug report failed to send", Array.Empty<object>());
			}
		});
	}

	private static BugReportAck? TryRead(string body)
	{
		try
		{
			return JsonConvert.DeserializeObject<BugReportAck>(body);
		}
		catch
		{
			return null;
		}
	}
}
