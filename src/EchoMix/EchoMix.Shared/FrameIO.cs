using System;
using System.Buffers.Binary;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace EchoMix.Shared;

public static class FrameIO
{
	public const byte ControlFrame = 0;

	public const byte AudioFrame = 1;

	private const int MaxFrameLength = 1048576;

	public static async Task WriteFrameAsync(Stream stream, byte type, byte[] payload, CancellationToken token = default(CancellationToken))
	{
		byte[] header = new byte[5] { type, 0, 0, 0, 0 };
		BinaryPrimitives.WriteUInt32BigEndian(header.AsSpan(1), (uint)payload.Length);
		await stream.WriteAsync(header, token);
		if (payload.Length != 0)
		{
			await stream.WriteAsync(payload, token);
		}
		await stream.FlushAsync(token);
	}

	public static async Task<(byte Type, byte[] Payload)?> ReadFrameAsync(Stream stream, CancellationToken token = default(CancellationToken))
	{
		byte[] header = new byte[5];
		if (!(await ReadExactAsync(stream, header, token)))
		{
			return null;
		}
		byte type = header[0];
		uint length = BinaryPrimitives.ReadUInt32BigEndian(header.AsSpan(1));
		if (length > 1048576)
		{
			throw new InvalidDataException($"Frame length {length} exceeds the {1048576} byte limit.");
		}
		byte[] payload = ((length == 0) ? Array.Empty<byte>() : new byte[length]);
		bool flag = length != 0;
		if (flag)
		{
			flag = !(await ReadExactAsync(stream, payload, token));
		}
		if (flag)
		{
			return null;
		}
		return (type, payload);
	}

	private static async Task<bool> ReadExactAsync(Stream stream, byte[] buffer, CancellationToken token)
	{
		int read;
		for (int offset = 0; offset < buffer.Length; offset += read)
		{
			read = await stream.ReadAsync(buffer.AsMemory(offset), token);
			if (read == 0)
			{
				if (offset == 0)
				{
					return false;
				}
				throw new IOException("Stream ended mid-frame.");
			}
		}
		return true;
	}
}
