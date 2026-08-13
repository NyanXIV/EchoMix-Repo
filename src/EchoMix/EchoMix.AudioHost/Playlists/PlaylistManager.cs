using System.Collections.Generic;
using System.IO;
using NAudio.Wave;
using Newtonsoft.Json;

namespace EchoMix.AudioHost.Playlists;

public sealed class PlaylistManager
{
	private readonly string manifestPath;

	public string LibraryDir { get; }

	public List<Playlist> Playlists { get; private set; } = new List<Playlist>();

	public PlaylistManager(string rootDir)
	{
		Directory.CreateDirectory(rootDir);
		LibraryDir = Path.Combine(rootDir, "Library");
		Directory.CreateDirectory(LibraryDir);
		manifestPath = Path.Combine(rootDir, "playlists.json");
		Load();
	}

	public void Load()
	{
		if (File.Exists(manifestPath))
		{
			try
			{
				string json = File.ReadAllText(manifestPath);
				Playlists = JsonConvert.DeserializeObject<List<Playlist>>(json) ?? new List<Playlist>();
			}
			catch
			{
				Playlists = new List<Playlist>();
			}
			BackfillMissingDurations();
		}
	}

	private void BackfillMissingDurations()
	{
		bool changed = false;
		foreach (Playlist playlist in Playlists)
		{
			foreach (Track track in playlist.Tracks)
			{
				if (track.DurationSeconds > 0.0 || !File.Exists(track.FilePath))
				{
					continue;
				}
				try
				{
					using AudioFileReader probe = new AudioFileReader(track.FilePath);
					track.DurationSeconds = probe.TotalTime.TotalSeconds;
					changed = true;
				}
				catch
				{
				}
			}
		}
		if (changed)
		{
			Save();
		}
	}

	public void Save()
	{
		string json = JsonConvert.SerializeObject(Playlists, Formatting.Indented);
		File.WriteAllText(manifestPath, json);
	}

	public Playlist CreatePlaylist(string name)
	{
		Playlist playlist = new Playlist
		{
			Name = name
		};
		Playlists.Add(playlist);
		Save();
		return playlist;
	}

	public void DeletePlaylist(Playlist playlist)
	{
		Playlists.Remove(playlist);
		Save();
		foreach (Track track in playlist.Tracks)
		{
			DeleteTrackFile(track);
		}
	}

	public void RenamePlaylist(Playlist playlist, string newName)
	{
		playlist.Name = newName;
		Save();
	}

	public void AddTrack(Playlist playlist, Track track)
	{
		playlist.Tracks.Add(track);
		Save();
	}

	public void RemoveTrack(Playlist playlist, Track track)
	{
		playlist.Tracks.Remove(track);
		Save();
		DeleteTrackFile(track);
	}

	private static void DeleteTrackFile(Track track)
	{
		try
		{
			if (File.Exists(track.FilePath))
			{
				File.Delete(track.FilePath);
			}
		}
		catch
		{
		}
	}
}
