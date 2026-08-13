using System;
using System.IO;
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

public static class DjProfileClient
{
	private const int ImageChunkSize = 65536;

	public static Task<(bool Success, string? Error, DjProfilesSnapshotMessage? Result)> RequestProfilesAsync(RequestDjProfilesMessage request)
	{
		return RoundTripAsync<DjProfilesSnapshotMessage>("RequestDjProfiles", request, "DjProfilesSnapshot");
	}

	public static Task<(bool Success, string? Error, DjProfileDetailSnapshotMessage? Result)> GetDetailAsync(GetDjProfileDetailMessage request)
	{
		return RoundTripAsync<DjProfileDetailSnapshotMessage>("GetDjProfileDetail", request, "DjProfileDetailSnapshot");
	}

	public static Task<(bool Success, string? Error, DjProfileSaveResultMessage? Result)> SaveAsync(SaveDjProfileMessage request)
	{
		return RoundTripAsync<DjProfileSaveResultMessage>("SaveDjProfile", request, "DjProfileSaveResult");
	}

	public static Task<(bool Success, string? Error, DjProfileDeleteResultMessage? Result)> DeleteAsync(DeleteDjProfileMessage request)
	{
		return RoundTripAsync<DjProfileDeleteResultMessage>("DeleteDjProfile", request, "DjProfileDeleteResult");
	}

	public static Task<(bool Success, string? Error, DjProfileLikeResultMessage? Result)> ToggleLikeAsync(ToggleDjProfileLikeMessage request)
	{
		return RoundTripAsync<DjProfileLikeResultMessage>("ToggleDjProfileLike", request, "DjProfileLikeResult");
	}

	public static Task<(bool Success, string? Error, DjProfileFollowResultMessage? Result)> ToggleFollowAsync(ToggleDjProfileFollowMessage request)
	{
		return RoundTripAsync<DjProfileFollowResultMessage>("ToggleDjProfileFollow", request, "DjProfileFollowResult");
	}

	public static Task<(bool Success, string? Error, DjProfileReportAckMessage? Result)> ReportAsync(SubmitDjProfileReportMessage request)
	{
		return RoundTripAsync<DjProfileReportAckMessage>("SubmitDjProfileReport", request, "DjProfileReportAck");
	}

	public static async Task<(bool Success, string? Error)> UploadImageAsync(string profileId, string characterName, string slot, string filePath)
	{
		byte[] bytes;
		try
		{
			bytes = await File.ReadAllBytesAsync(filePath);
		}
		catch (Exception ex)
		{
			return (Success: false, Error: ex.Message);
		}
		try
		{
			using TcpClient tcpClient = new TcpClient
			{
				NoDelay = true
			};
			using CancellationTokenSource timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(25L));
			await tcpClient.ConnectAsync("relay.echoxiv.com", 8420, timeoutCts.Token);
			using SslStream ssl = new SslStream(tcpClient.GetStream(), leaveInnerStreamOpen: false, (object _, X509Certificate? cert, X509Chain? _, SslPolicyErrors _) => RelayTls.ValidatePinnedCertificate(cert));
			await ssl.AuthenticateAsClientAsync(new SslClientAuthenticationOptions
			{
				TargetHost = "relay.echoxiv.com",
				EnabledSslProtocols = SslProtocols.None
			}, timeoutCts.Token);
			Guid requestId = Guid.NewGuid();
			int totalChunks = Math.Max(1, (int)Math.Ceiling((double)bytes.Length / 65536.0));
			for (int i = 0; i < totalChunks; i++)
			{
				int offset = i * 65536;
				int length = Math.Min(65536, bytes.Length - offset);
				byte[] chunkBytes = new byte[length];
				Array.Copy(bytes, offset, chunkBytes, 0, length);
				DjProfileImageChunkMessage chunk = new DjProfileImageChunkMessage
				{
					ProfileId = profileId,
					CharacterName = characterName,
					Slot = slot,
					RequestId = requestId,
					ChunkIndex = i,
					TotalChunks = totalChunks,
					DataBase64 = Convert.ToBase64String(chunkBytes)
				};
				byte[] frameBytes = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(RelayEnvelope.For("DjProfileImageChunk", chunk)));
				await FrameIO.WriteFrameAsync(ssl, 0, frameBytes);
			}
			(byte, byte[])? frame = await FrameIO.ReadFrameAsync(ssl, timeoutCts.Token);
			if (!frame.HasValue || frame.Value.Item1 != 0)
			{
				return (Success: false, Error: "Relay closed the connection before responding.");
			}
			RelayEnvelope envelope = JsonConvert.DeserializeObject<RelayEnvelope>(Encoding.UTF8.GetString(frame.Value.Item2));
			if (envelope?.Type != "DjProfileImageAck")
			{
				return (Success: false, Error: "Relay sent an unexpected response.");
			}
			DjProfileImageAckMessage ack = envelope.ReadPayload<DjProfileImageAckMessage>();
			return (Success: ack.Success, Error: ack.Error);
		}
		catch (Exception ex2)
		{
			return (Success: false, Error: ex2.Message);
		}
	}

	private static async Task<(bool Success, string? Error, T? Result)> RoundTripAsync<T>(string requestType, object request, string expectedResponseType) where T : class
	{
		_ = 3;
		try
		{
			using TcpClient tcpClient = new TcpClient
			{
				NoDelay = true
			};
			using CancellationTokenSource timeoutCts = new CancellationTokenSource(TimeSpan.FromSeconds(15L));
			await tcpClient.ConnectAsync("relay.echoxiv.com", 8420, timeoutCts.Token);
			using SslStream ssl = new SslStream(tcpClient.GetStream(), leaveInnerStreamOpen: false, (object _, X509Certificate? cert, X509Chain? _, SslPolicyErrors _) => RelayTls.ValidatePinnedCertificate(cert));
			await ssl.AuthenticateAsClientAsync(new SslClientAuthenticationOptions
			{
				TargetHost = "relay.echoxiv.com",
				EnabledSslProtocols = SslProtocols.None
			}, timeoutCts.Token);
			byte[] bytes = Encoding.UTF8.GetBytes(JsonConvert.SerializeObject(RelayEnvelope.For(requestType, request)));
			await FrameIO.WriteFrameAsync(ssl, 0, bytes);
			(byte, byte[])? frame = await FrameIO.ReadFrameAsync(ssl, timeoutCts.Token);
			if (!frame.HasValue || frame.Value.Item1 != 0)
			{
				return (Success: false, Error: "Relay closed the connection before responding.", Result: null);
			}
			RelayEnvelope envelope = JsonConvert.DeserializeObject<RelayEnvelope>(Encoding.UTF8.GetString(frame.Value.Item2));
			if (envelope?.Type != expectedResponseType)
			{
				return (Success: false, Error: "Relay sent an unexpected response.", Result: null);
			}
			return (Success: true, Error: null, Result: envelope.ReadPayload<T>());
		}
		catch (Exception ex)
		{
			return (Success: false, Error: ex.Message, Result: null);
		}
	}
}
