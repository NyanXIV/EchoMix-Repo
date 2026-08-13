using System;
using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using EchoMix.Shared;
using Newtonsoft.Json;

namespace EchoMix.AudioHost.Broadcast;

public sealed class PresenceClient : IAsyncDisposable
{
	private static readonly TimeSpan ReconnectDelay = TimeSpan.FromSeconds(10L);

	private readonly string characterName;

	private readonly CancellationTokenSource cts = new CancellationTokenSource();

	private readonly Task runTask;

	private volatile FollowedDjWentLiveMessage? latestNotification;

	public PresenceClient(string characterName)
	{
		this.characterName = characterName;
		runTask = Task.Run(() => RunAsync(cts.Token));
	}

	public FollowedDjWentLiveMessage? DrainNotification()
	{
		return Interlocked.Exchange(ref latestNotification, null);
	}

	private async Task RunAsync(CancellationToken token)
	{
		while (!token.IsCancellationRequested)
		{
			try
			{
				using TcpClient tcpClient = new TcpClient
				{
					NoDelay = true
				};
				await tcpClient.ConnectAsync("relay.echoxiv.com", 8420, token);
				using SslStream ssl = new SslStream(tcpClient.GetStream(), leaveInnerStreamOpen: false, (object _, X509Certificate? cert, X509Chain? _, SslPolicyErrors _) => RelayTls.ValidatePinnedCertificate(cert));
				await ssl.AuthenticateAsClientAsync(new SslClientAuthenticationOptions
				{
					TargetHost = "relay.echoxiv.com",
					EnabledSslProtocols = SslProtocols.None
				}, token);
				byte[] registerBytes = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(RelayEnvelope.For("RegisterPresence", new RegisterPresenceMessage
				{
					CharacterName = characterName
				})));
				await FrameIO.WriteFrameAsync(ssl, 0, registerBytes, token);
				while (!token.IsCancellationRequested)
				{
					(byte, byte[])? frame = await FrameIO.ReadFrameAsync(ssl, token);
					if (frame.HasValue && frame.Value.Item1 == 0)
					{
						RelayEnvelope envelope = JsonConvert.DeserializeObject<RelayEnvelope>(Encoding.UTF8.GetString(frame.Value.Item2));
						if (envelope?.Type == "FollowedDjWentLive")
						{
							latestNotification = envelope.ReadPayload<FollowedDjWentLiveMessage>();
						}
						continue;
					}
					break;
				}
			}
			catch (OperationCanceledException)
			{
				break;
			}
			catch
			{
			}
			try
			{
				await Task.Delay(ReconnectDelay, token);
			}
			catch (OperationCanceledException)
			{
				break;
			}
		}
	}

	public async ValueTask DisposeAsync()
	{
		cts.Cancel();
		try
		{
			await runTask;
		}
		catch
		{
		}
		cts.Dispose();
	}
}
