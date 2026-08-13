using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Interface.Textures.TextureWraps;

namespace EchoSim.Game;

public static class Portraits
{
	private const string ImageHostSuffix = ".finalfantasyxiv.com";

	private const int Capacity = 48;

	private static readonly HttpClient Http = new HttpClient
	{
		Timeout = TimeSpan.FromSeconds(15L)
	};

	private static readonly Dictionary<string, IDalamudTextureWrap?> Loaded = new Dictionary<string, IDalamudTextureWrap>();

	private static readonly HashSet<string> InFlight = new HashSet<string>();

	private static readonly Queue<string> Order = new Queue<string>();

	private static readonly object Gate = new object();

	public static IDalamudTextureWrap? Get(string character, string world)
	{
		if (string.IsNullOrWhiteSpace(character) || string.IsNullOrWhiteSpace(world))
		{
			return null;
		}
		string key = character.ToLowerInvariant() + "|" + world.ToLowerInvariant();
		lock (Gate)
		{
			if (Loaded.TryGetValue(key, out IDalamudTextureWrap texture))
			{
				return texture;
			}
			if (!InFlight.Add(key))
			{
				return null;
			}
		}
		Task.Run(() => LoadAsync(key, character, world));
		return null;
	}

	private static async Task LoadAsync(string key, string character, string world)
	{
		IDalamudTextureWrap texture = null;
		try
		{
			string url = await Lodestone.AvatarAsync(character, world, CancellationToken.None).ConfigureAwait(continueOnCapturedContext: false);
			if (url != null)
			{
				if (!Allowed(url))
				{
					Plugin.Log.Warning("EchoSim: refused a portrait from an unexpected host: " + url, Array.Empty<object>());
				}
				else
				{
					byte[] bytes = await Http.GetByteArrayAsync(url).ConfigureAwait(continueOnCapturedContext: false);
					texture = await Plugin.TextureProvider.CreateFromImageAsync((ReadOnlyMemory<byte>)bytes, (string)null, default(CancellationToken)).ConfigureAwait(continueOnCapturedContext: false);
				}
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.Debug("EchoSim: could not load a portrait: " + ex.Message, Array.Empty<object>());
		}
		lock (Gate)
		{
			InFlight.Remove(key);
			Loaded[key] = texture;
			Order.Enqueue(key);
			while (Order.Count > 48)
			{
				string oldest = Order.Dequeue();
				if (Loaded.Remove(oldest, out IDalamudTextureWrap evicted))
				{
					((IDisposable)evicted)?.Dispose();
				}
			}
		}
	}

	private static bool Allowed(string url)
	{
		if (Uri.TryCreate(url, UriKind.Absolute, out Uri parsed) && parsed.Scheme == Uri.UriSchemeHttps)
		{
			return parsed.Host.EndsWith(".finalfantasyxiv.com", StringComparison.OrdinalIgnoreCase);
		}
		return false;
	}

	public static void Dispose()
	{
		lock (Gate)
		{
			foreach (IDalamudTextureWrap value in Loaded.Values)
			{
				((IDisposable)value)?.Dispose();
			}
			Loaded.Clear();
			Order.Clear();
			InFlight.Clear();
		}
	}
}
