using Newtonsoft.Json.Linq;

namespace EchoMix.Shared;

public sealed class RelayEnvelope
{
	public string Type { get; set; } = string.Empty;

	public JObject Payload { get; set; } = new JObject();

	public static RelayEnvelope For<T>(string type, T payload)
	{
		return new RelayEnvelope
		{
			Type = type,
			Payload = JObject.FromObject(payload)
		};
	}

	public T ReadPayload<T>()
	{
		return Payload.ToObject<T>();
	}
}
