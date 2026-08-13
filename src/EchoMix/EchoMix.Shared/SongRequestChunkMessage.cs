using System;

namespace EchoMix.Shared;

public sealed class SongRequestChunkMessage
{
	public Guid RequestId { get; set; }

	public Guid ListenerId { get; set; }

	public string RequesterName { get; set; } = string.Empty;

	public string FileName { get; set; } = string.Empty;

	public int ChunkIndex { get; set; }

	public int TotalChunks { get; set; }

	public string DataBase64 { get; set; } = string.Empty;

	public bool IsFromCoHost { get; set; }
}
