using System.Collections.Generic;

namespace EchoGlam.Game;

public sealed class OwnedRecord
{
	public Dictionary<string, OwnedSourceRecord> Sources { get; set; } = new Dictionary<string, OwnedSourceRecord>();
}
