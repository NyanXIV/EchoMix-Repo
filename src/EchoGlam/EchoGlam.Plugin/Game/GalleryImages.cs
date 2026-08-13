using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Interface.Textures.TextureWraps;

namespace EchoGlam.Game;

public sealed class GalleryImages : IDisposable
{
	private sealed class Entry
	{
		public IDalamudTextureWrap? Texture;

		public bool Failed;

		public long LastUsed;
	}

	private readonly Dictionary<string, Entry> cache = new Dictionary<string, Entry>();

	private readonly Lock gate = new Lock();

	private readonly CancellationTokenSource shutdown = new CancellationTokenSource();

	private long frame;

	private const int Capacity = 120;

	public IDalamudTextureWrap? Get(string url)
	{
		using (gate.EnterScope())
		{
			if (cache.TryGetValue(url, out Entry existing))
			{
				existing.LastUsed = frame;
				return existing.Texture;
			}
			Entry entry = new Entry
			{
				LastUsed = frame
			};
			cache[url] = entry;
			Task.Run(() => LoadAsync(url, entry), shutdown.Token);
			return null;
		}
	}

	public bool Failed(string url)
	{
		using (gate.EnterScope())
		{
			Entry entry;
			return cache.TryGetValue(url, out entry) && entry.Failed;
		}
	}

	private async Task LoadAsync(string url, Entry entry)
	{
		_ = 1;
		try
		{
			byte[] bytes = await GalleryClient.ImageBytesAsync(url, shutdown.Token).ConfigureAwait(continueOnCapturedContext: false);
			IDalamudTextureWrap texture = await Plugin.TextureProvider.CreateFromImageAsync((ReadOnlyMemory<byte>)bytes, "EchoGlam gallery", shutdown.Token).ConfigureAwait(continueOnCapturedContext: false);
			using (gate.EnterScope())
			{
				if (!cache.TryGetValue(url, out Entry current) || current != entry || shutdown.IsCancellationRequested)
				{
					((IDisposable)texture).Dispose();
				}
				else
				{
					entry.Texture = texture;
				}
			}
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception ex2)
		{
			using (gate.EnterScope())
			{
				entry.Failed = true;
			}
			Plugin.Log.Warning("[EchoGlam] Gallery image failed: " + url + " - " + ex2.Message, Array.Empty<object>());
		}
	}

	public void Tick()
	{
		List<IDalamudTextureWrap> evicted = new List<IDalamudTextureWrap>();
		using (gate.EnterScope())
		{
			frame++;
			if (cache.Count <= 120)
			{
				return;
			}
			foreach (string key in (from kv in cache.OrderBy<KeyValuePair<string, Entry>, long>((KeyValuePair<string, Entry> kv) => kv.Value.LastUsed).Take(cache.Count - 120)
				select kv.Key).ToList())
			{
				IDalamudTextureWrap texture = cache[key].Texture;
				if (texture != null)
				{
					evicted.Add(texture);
				}
				cache.Remove(key);
			}
		}
		foreach (IDalamudTextureWrap item in evicted)
		{
			((IDisposable)item).Dispose();
		}
	}

	public void Dispose()
	{
		shutdown.Cancel();
		List<IDalamudTextureWrap> textures;
		using (gate.EnterScope())
		{
			textures = cache.Values.Select((Entry e) => e.Texture).OfType<IDalamudTextureWrap>().ToList();
			cache.Clear();
		}
		foreach (IDalamudTextureWrap item in textures)
		{
			((IDisposable)item).Dispose();
		}
		shutdown.Dispose();
	}
}
