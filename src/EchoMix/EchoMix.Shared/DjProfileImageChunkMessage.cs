using System;

namespace EchoMix.Shared;

public sealed class DjProfileImageChunkMessage
{
	public string ProfileId { get; set; } = string.Empty;

	public string CharacterName { get; set; } = string.Empty;

	public string Slot { get; set; } = string.Empty;

	public Guid RequestId { get; set; }

	public int ChunkIndex { get; set; }

	public int TotalChunks { get; set; }

	public string DataBase64 { get; set; } = string.Empty;
}
