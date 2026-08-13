using Newtonsoft.Json.Linq;

namespace EchoMix.Shared;

public sealed class IpcEnvelope
{
	public string Type { get; set; } = string.Empty;

	public JObject Payload { get; set; } = new JObject();

	public static IpcEnvelope For<T>(string type, T payload)
	{
		return new IpcEnvelope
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
