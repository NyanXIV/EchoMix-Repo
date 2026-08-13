using System;
using System.IO;
using System.IO.Compression;
using System.Text;
using DotRecast.Core;
using DotRecast.Detour;
using DotRecast.Detour.Io;

namespace EchoNav.Nav.Mesh;

public static class NavMeshCache
{
	private const uint Magic = 1447972421u;

	private const int Version = 1;

	public static void Save(string path, DtNavMesh navMesh, AgentSettings settings)
	{
		Directory.CreateDirectory(Path.GetDirectoryName(path));
		using FileStream stream = File.Create(path);
		using BinaryWriter header = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true);
		header.Write(1447972421u);
		header.Write(1);
		header.Write(settings.CellSize);
		header.Write(settings.CellHeight);
		header.Write(settings.AgentHeight);
		header.Write(settings.AgentRadius);
		header.Write(settings.AgentMaxClimb);
		header.Write(settings.AgentMaxSlope);
		header.Write(settings.TileSize);
		header.Write(settings.FilterLedgeSpans);
		header.Flush();
		using GZipStream compressed = new GZipStream(stream, CompressionLevel.SmallestSize, leaveOpen: true);
		using BinaryWriter body = new BinaryWriter(compressed, Encoding.UTF8, leaveOpen: true);
		new DtMeshSetWriter().Write(body, navMesh, RcByteOrder.LITTLE_ENDIAN, cCompatibility: false);
	}

	public static DtNavMesh? Load(string path, AgentSettings settings, Action<string>? onError = null)
	{
		if (!File.Exists(path))
		{
			return null;
		}
		try
		{
			using FileStream stream = File.OpenRead(path);
			using BinaryReader reader = new BinaryReader(stream, Encoding.UTF8, leaveOpen: true);
			if (reader.ReadUInt32() != 1447972421 || reader.ReadInt32() != 1)
			{
				return null;
			}
			if (new AgentSettings
			{
				CellSize = reader.ReadSingle(),
				CellHeight = reader.ReadSingle(),
				AgentHeight = reader.ReadSingle(),
				AgentRadius = reader.ReadSingle(),
				AgentMaxClimb = reader.ReadSingle(),
				AgentMaxSlope = reader.ReadSingle(),
				TileSize = reader.ReadInt32(),
				FilterLedgeSpans = reader.ReadBoolean()
			} != settings)
			{
				return null;
			}
			using GZipStream decompressed = new GZipStream(stream, CompressionMode.Decompress, leaveOpen: true);
			using BinaryReader body = new BinaryReader(decompressed, Encoding.UTF8, leaveOpen: true);
			return new DtMeshSetReader().Read(body, settings.VertsPerPolygon);
		}
		catch (Exception ex)
		{
			onError?.Invoke("cached navmesh at " + path + " could not be read: " + ex.Message);
			return null;
		}
	}
}
