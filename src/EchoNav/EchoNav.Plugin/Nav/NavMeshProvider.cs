using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Dalamud.Plugin.Services;
using DotRecast.Detour;
using EchoNav.Nav.Mesh;

namespace EchoNav.Nav;

public sealed class NavMeshProvider : INavMeshSource, IDisposable
{
	private readonly IDataManager data;

	private readonly IClientState clientState;

	private readonly string shippedDirectory;

	private readonly string cacheDirectory;

	private readonly AgentSettings settings = new AgentSettings();

	private CancellationTokenSource? building;

	private uint loadedTerritory;

	public DtNavMesh? Mesh { get; private set; }

	public NavMeshState State { get; private set; }

	public string Detail { get; private set; } = string.Empty;

	public bool IsReady
	{
		get
		{
			if (State == NavMeshState.Ready)
			{
				return Mesh != null;
			}
			return false;
		}
	}

	public NavMeshProvider(IDataManager data, IClientState clientState, string pluginDirectory, string configDirectory)
	{
		this.data = data;
		this.clientState = clientState;
		shippedDirectory = Path.Combine(pluginDirectory, "meshes");
		cacheDirectory = Path.Combine(configDirectory, "navmesh");
	}

	public void Tick()
	{
		uint territory = clientState.TerritoryType;
		if (territory != loadedTerritory && territory != 0)
		{
			loadedTerritory = territory;
			if (!SupportedZones.Supports(territory))
			{
				building?.Cancel();
				Mesh = null;
				State = NavMeshState.None;
				Detail = "EchoNav only works in Occult Crescent: North Horn";
			}
			else
			{
				Begin(territory);
			}
		}
	}

	private void Begin(uint territory)
	{
		building?.Cancel();
		building = new CancellationTokenSource();
		CancellationToken token = building.Token;
		Mesh = null;
		State = NavMeshState.Loading;
		Detail = $"loading mesh for zone {territory}";
		string shipped = Path.Combine(shippedDirectory, $"{territory}.navmesh");
		string cached = Path.Combine(cacheDirectory, $"{territory}.navmesh");
		Task.Run(delegate
		{
			try
			{
				(string, string)[] array = new(string, string)[2]
				{
					(shipped, "shipped"),
					(cached, "cached")
				};
				for (int i = 0; i < array.Length; i++)
				{
					var (path, text) = array[i];
					if (token.IsCancellationRequested)
					{
						return;
					}
					DtNavMesh dtNavMesh = NavMeshCache.Load(path, settings, delegate(string message)
					{
						Plugin.Log.Warning("[EchoNav] " + message, Array.Empty<object>());
					});
					if (dtNavMesh != null)
					{
						Publish(dtNavMesh, text + " mesh", token);
						return;
					}
				}
				Build(territory, cached, token);
			}
			catch (Exception ex)
			{
				Plugin.Log.Error(ex, $"[EchoNav] navmesh for zone {territory} failed", Array.Empty<object>());
				if (!token.IsCancellationRequested)
				{
					State = NavMeshState.Failed;
					Detail = ex.Message;
				}
			}
		}, token);
	}

	private void Build(uint territory, string cachePath, CancellationToken token)
	{
		State = NavMeshState.Building;
		Detail = "reading zone collision";
		ZoneGeometry.Result geometry = ZoneGeometry.Extract(data.GameData, territory);
		if (geometry == null || geometry.Mesh.TriangleCount == 0)
		{
			State = NavMeshState.Failed;
			Detail = "this zone has no collision data we can read";
		}
		else
		{
			if (token.IsCancellationRequested)
			{
				return;
			}
			if (geometry.Unreadable > 0)
			{
				Plugin.Log.Warning($"[EchoNav] zone {territory}: skipped {geometry.Unreadable} collision file(s) that could not be read", Array.Empty<object>());
			}
			Detail = $"building navmesh from {geometry.Mesh.TriangleCount:N0} triangles";
			int tiles;
			DtNavMesh built = NavMeshBuilder.Build(geometry.Mesh, settings, out tiles, null, delegate(string message)
			{
				Plugin.Log.Warning("[EchoNav] " + message, Array.Empty<object>());
			});
			if (!token.IsCancellationRequested)
			{
				try
				{
					NavMeshCache.Save(cachePath, built, settings);
				}
				catch (Exception ex)
				{
					Plugin.Log.Warning(ex, $"[EchoNav] could not cache the navmesh for zone {territory}", Array.Empty<object>());
				}
				Publish(built, $"built {tiles} tiles", token);
			}
		}
	}

	private void Publish(DtNavMesh mesh, string detail, CancellationToken token)
	{
		if (!token.IsCancellationRequested)
		{
			Mesh = mesh;
			State = NavMeshState.Ready;
			Detail = detail;
		}
	}

	public void Dispose()
	{
		building?.Cancel();
		building?.Dispose();
	}
}
