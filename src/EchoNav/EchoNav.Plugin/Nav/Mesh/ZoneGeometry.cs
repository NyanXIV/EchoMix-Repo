using System;
using System.Numerics;
using Lumina;
using Lumina.Data;
using Lumina.Data.Files.Pcb;
using Lumina.Excel;
using Lumina.Excel.Sheets;
using Lumina.Text.ReadOnly;

namespace EchoNav.Nav.Mesh;

public static class ZoneGeometry
{
	public sealed record Result(TriangleMesh Mesh, int TerrainFiles, int Placements, int Boxes, int Unreadable);

	private const int TerrainScanLimit = 16384;

	private static PcbResourceFile? TryRead(GameData data, string path, ref int unreadable)
	{
		try
		{
			return data.GetFile<PcbResourceFile>(path);
		}
		catch (Exception)
		{
			unreadable++;
			return null;
		}
	}

	public static Result? Extract(GameData data, uint territory)
	{
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_003c: Unknown result type (might be due to invalid IL or missing references)
		ExcelSheet<TerritoryType> excelSheet = data.GetExcelSheet<TerritoryType>((Language?)null, (string)null);
		object obj;
		if (excelSheet == null)
		{
			obj = null;
		}
		else
		{
			TerritoryType? rowOrDefault = excelSheet.GetRowOrDefault(territory);
			if (!rowOrDefault.HasValue)
			{
				obj = null;
			}
			else
			{
				TerritoryType valueOrDefault = rowOrDefault.GetValueOrDefault();
				ReadOnlySeString bg = ((TerritoryType)(ref valueOrDefault)).Bg;
				obj = ((ReadOnlySeString)(ref bg)).ExtractText();
			}
		}
		string background = (string)obj;
		if (string.IsNullOrEmpty(background))
		{
			return null;
		}
		int levelIndex = background.IndexOf("/level/", StringComparison.Ordinal);
		if (levelIndex < 0)
		{
			return null;
		}
		string zoneRoot = "bg/" + background.Substring(0, levelIndex);
		string levelDirectory = "bg/" + background.Substring(0, background.LastIndexOf('/') + 1);
		TriangleMesh mesh = new TriangleMesh();
		int terrain = 0;
		int unreadable = 0;
		for (int index = 0; index < 16384; index++)
		{
			string path = $"{zoneRoot}/collision/tr{index:D4}.pcb";
			if (data.FileExists(path))
			{
				PcbResourceFile pcb = TryRead(data, path, ref unreadable);
				if (pcb != null)
				{
					terrain++;
					PcbReader.Append(pcb, Matrix4x4.Identity, mesh);
				}
			}
		}
		ZoneExtractor extractor = new ZoneExtractor(data);
		string[] array = new string[3] { "bg", "planmap", "planevent" };
		foreach (string name in array)
		{
			extractor.AppendLayerFile(levelDirectory + name + ".lgb", mesh);
		}
		return new Result(mesh, terrain, extractor.Placements, extractor.Boxes, unreadable + extractor.Unreadable);
	}
}
