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

public static class PublicShowsClient
{
	public static async Task<(bool Success, string? Error, PublicShowsSnapshotMessage? Snapshot)> RequestAsync()
	{
		_ = 3;
		try
		{
			using TcpClient tcpClient = new TcpClient
			{
				NoDelay = true
			};
			using CancellationTokenSource timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(10L));
			await tcpClient.ConnectAsync("relay.echoxiv.com", 8420, timeoutCts.Token);
			using SslStream ssl = new SslStream(tcpClient.GetStream(), leaveInnerStreamOpen: false, (object _, X509Certificate? cert, X509Chain? _, SslPolicyErrors _) => RelayTls.ValidatePinnedCertificate(cert));
			await ssl.AuthenticateAsClientAsync(new SslClientAuthenticationOptions
			{
				TargetHost = "relay.echoxiv.com",
				EnabledSslProtocols = SslProtocols.None
			}, timeoutCts.Token);
			byte[] bytes = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(RelayEnvelope.For("RequestPublicShows", new object())));
			await FrameIO.WriteFrameAsync(ssl, 0, bytes);
			(byte, byte[])? frame = await FrameIO.ReadFrameAsync(ssl, timeoutCts.Token);
			if (!frame.HasValue || frame.Value.Item1 != 0)
			{
				return (Success: false, Error: "Relay closed the connection before responding.", Snapshot: null);
			}
			RelayEnvelope envelope = JsonConvert.DeserializeObject<RelayEnvelope>(Encoding.UTF8.GetString(frame.Value.Item2));
			if (envelope?.Type != "PublicShowsSnapshot")
			{
				return (Success: false, Error: "Relay sent an unexpected response.", Snapshot: null);
			}
			return (Success: true, Error: null, Snapshot: envelope.ReadPayload<PublicShowsSnapshotMessage>());
		}
		catch (Exception ex)
		{
			return (Success: false, Error: ex.Message, Snapshot: null);
		}
	}
}
