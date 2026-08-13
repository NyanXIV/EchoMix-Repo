using System;
using System.Collections.Generic;

namespace EchoGlam.Game;

public sealed class OwnedSourceRecord
{
	public string Label { get; set; } = string.Empty;

	public DateTime SeenUtc { get; set; }

	public List<uint> ItemIds { get; set; } = new List<uint>();
}
