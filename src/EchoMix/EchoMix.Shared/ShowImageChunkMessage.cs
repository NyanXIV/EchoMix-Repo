using System;

namespace EchoMix.Shared;

public sealed class ShowImageChunkMessage
{
	public Guid RequestId { get; set; }

	public int ChunkIndex { get; set; }

	public int TotalChunks { get; set; }

	public string DataBase64 { get; set; } = string.Empty;
}
