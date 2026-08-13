using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using Newtonsoft.Json;

namespace EchoNav.Nav;

public sealed class TrailRecorder
{
	private sealed class Trail
	{
		public List<Node> Nodes { get; set; } = new List<Node>();
	}

	private sealed class Node
	{
		public Vector3 Position { get; set; }

		public List<int> Links { get; set; } = new List<int>();
	}

	private const float SampleDistance = 2f;

	private readonly string directory;

	private readonly List<Node> nodes = new List<Node>();

	private Vector3 last;

	private bool hasLast;

	public bool IsRecording { get; private set; }

	public int Recorded { get; private set; }

	public string Detail { get; private set; } = string.Empty;

	public TrailRecorder(string configDirectory)
	{
		directory = Path.Combine(configDirectory, "waypoints");
	}

	public void Start(uint territory)
	{
		nodes.Clear();
		Recorded = 0;
		hasLast = false;
		try
		{
			string file = PathFor(territory);
			if (File.Exists(file))
			{
				Trail existing = JsonConvert.DeserializeObject<Trail>(File.ReadAllText(file));
				if (existing?.Nodes != null)
				{
					nodes.AddRange(existing.Nodes);
				}
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.Warning(ex, "[EchoNav] Could not load the existing trail; starting from nothing", Array.Empty<object>());
		}
		IsRecording = true;
		Detail = $"recording, {nodes.Count} points already on file";
	}

	public void Stop(uint territory)
	{
		IsRecording = false;
		Save(territory);
	}

	public void Tick(Vector3 playerPosition)
	{
		if (IsRecording && (!hasLast || !(Vector3.Distance(playerPosition, last) < 2f)))
		{
			int index = nodes.Count;
			nodes.Add(new Node
			{
				Position = playerPosition,
				Links = new List<int>()
			});
			if (hasLast && index > 0)
			{
				nodes[index].Links.Add(index - 1);
				nodes[index - 1].Links.Add(index);
			}
			last = playerPosition;
			hasLast = true;
			Recorded++;
			Detail = $"recording, {Recorded} new points ({nodes.Count} total)";
		}
	}

	private void Save(uint territory)
	{
		try
		{
			string file = PathFor(territory);
			Directory.CreateDirectory(Path.GetDirectoryName(file));
			File.WriteAllText(file, JsonConvert.SerializeObject((object)new Trail
			{
				Nodes = nodes
			}));
			Detail = $"saved {nodes.Count} points to {file}";
		}
		catch (Exception ex)
		{
			Plugin.Log.Error(ex, "[EchoNav] Could not save the trail", Array.Empty<object>());
			Detail = "could not save: " + ex.Message;
		}
	}

	private string PathFor(uint territory)
	{
		return Path.Combine(directory, $"{territory}.json");
	}
}
