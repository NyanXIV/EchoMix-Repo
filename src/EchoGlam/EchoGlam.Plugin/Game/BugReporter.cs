using System;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using Newtonsoft.Json;

namespace EchoGlam.Game;

public static class BugReporter
{
	public enum SendState
	{
		Idle,
		Sending,
		Sent,
		Failed
	}

	private static readonly HttpClient Http = new HttpClient
	{
		Timeout = TimeSpan.FromSeconds(20L)
	};

	public const int MaximumDescription = 2000;

	public const int MaximumName = 64;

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
				HttpResponseMessage response = await Http.PostAsync(RelayEndpoints.BaseUrl + "/bugreport", content).ConfigureAwait(continueOnCapturedContext: false);
				string body = await response.Content.ReadAsStringAsync().ConfigureAwait(continueOnCapturedContext: false);
				if (!response.IsSuccessStatusCode)
				{
					BugReportAck ack = TryRead(body);
					LastError = (string.IsNullOrWhiteSpace(ack?.Error) ? $"The relay returned {(int)response.StatusCode}." : ack.Error);
					State = SendState.Failed;
					return;
				}
				State = SendState.Sent;
			}
			catch (Exception ex)
			{
				LastError = ex.Message;
				State = SendState.Failed;
				Plugin.Log.Error(ex, "[EchoGlam] Bug report failed to send", Array.Empty<object>());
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
