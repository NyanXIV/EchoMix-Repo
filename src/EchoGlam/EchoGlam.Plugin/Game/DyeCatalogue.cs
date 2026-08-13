using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Game;
using Lumina.Excel;
using Lumina.Excel.Sheets;
using Lumina.Text.ReadOnly;

namespace EchoGlam.Game;

public sealed class DyeCatalogue
{
	private readonly List<Dye> all = new List<Dye>();

	private readonly List<Dye> palette = new List<Dye>();

	private readonly Dictionary<byte, Dye> byId = new Dictionary<byte, Dye>();

	private const float DarkCeiling = 0.22f;

	private const float NeutralSaturation = 0.15f;

	public bool Ready { get; private set; }

	public IReadOnlyList<Dye> All => all;

	public IReadOnlyList<Dye> Palette => palette;

	public Dye Resolve(byte id)
	{
		if (!byId.TryGetValue(id, out Dye dye))
		{
			return Dye.None;
		}
		return dye;
	}

	public void Build()
	{
		//IL_003e: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_004d: Unknown result type (might be due to invalid IL or missing references)
		//IL_0059: Unknown result type (might be due to invalid IL or missing references)
		//IL_005e: Unknown result type (might be due to invalid IL or missing references)
		if (Ready)
		{
			return;
		}
		all.Add(Dye.None);
		byId[0] = Dye.None;
		try
		{
			Enumerator<Stain> enumerator = Plugin.DataManager.GetExcelSheet<Stain>((ClientLanguage?)null, (string)null).GetEnumerator();
			try
			{
				while (enumerator.MoveNext())
				{
					Stain stain = enumerator.Current;
					if (((Stain)(ref stain)).RowId != 0)
					{
						ReadOnlySeString name = ((Stain)(ref stain)).Name;
						string name2 = ((ReadOnlySeString)(ref name)).ExtractText();
						if (!string.IsNullOrWhiteSpace(name2) && ((Stain)(ref stain)).RowId <= 255)
						{
							Dye dye = new Dye((byte)((Stain)(ref stain)).RowId, name2, FromPackedColour(((Stain)(ref stain)).Color));
							all.Add(dye);
							byId[dye.Id] = dye;
						}
					}
				}
			}
			finally
			{
				((IDisposable)enumerator/*cast due to constrained. prefix*/).Dispose();
			}
			BuildPalette();
			Ready = true;
			Plugin.Log.Information($"[EchoGlam] Dye catalogue built: {all.Count} dyes.", Array.Empty<object>());
		}
		catch (Exception ex)
		{
			Plugin.Log.Error(ex, "[EchoGlam] Could not build the dye catalogue", Array.Empty<object>());
		}
	}

	private void BuildPalette()
	{
		palette.Clear();
		palette.Add(Dye.None);
		List<(Dye, float, float)> darks = new List<(Dye, float, float)>();
		List<(Dye, float)> neutrals = new List<(Dye, float)>();
		List<(Dye, int, float, float)> coloured = new List<(Dye, int, float, float)>();
		foreach (Dye dye in all)
		{
			if (dye.Id != 0)
			{
				var (hue, saturation, value) = ToHsv(dye.Colour);
				if (value < 0.22f)
				{
					darks.Add((dye, (saturation < 0.15f) ? (-1f) : hue, value));
				}
				else if (saturation < 0.15f)
				{
					neutrals.Add((dye, value));
				}
				else
				{
					coloured.Add((dye, Family(hue), value, saturation));
				}
			}
		}
		darks.Sort(delegate((Dye Dye, float Hue, float Value) a, (Dye Dye, float Hue, float Value) b)
		{
			int num = a.Hue.CompareTo(b.Hue);
			return (num == 0) ? a.Value.CompareTo(b.Value) : num;
		});
		foreach (var item in darks)
		{
			Dye dye2 = item.Item1;
			palette.Add(dye2);
		}
		neutrals.Sort(((Dye Dye, float Value) a, (Dye Dye, float Value) b) => a.Value.CompareTo(b.Value));
		foreach (var item2 in neutrals)
		{
			Dye dye3 = item2.Item1;
			palette.Add(dye3);
		}
		coloured.Sort(delegate((Dye Dye, int Family, float Value, float Saturation) a, (Dye Dye, int Family, float Value, float Saturation) b)
		{
			int num = a.Family.CompareTo(b.Family);
			if (num != 0)
			{
				return num;
			}
			int num2 = a.Value.CompareTo(b.Value);
			return (num2 == 0) ? a.Saturation.CompareTo(b.Saturation) : num2;
		});
		foreach (var item3 in coloured)
		{
			Dye dye4 = item3.Item1;
			palette.Add(dye4);
		}
	}

	private static int Family(float hue)
	{
		return (int)MathF.Floor((hue + 15f) % 360f / 30f);
	}

	private static (float Hue, float Saturation, float Value) ToHsv(Vector4 colour)
	{
		float r = colour.X;
		float g = colour.Y;
		float b = colour.Z;
		float max = MathF.Max(r, MathF.Max(g, b));
		float min = MathF.Min(r, MathF.Min(g, b));
		float delta = max - min;
		if (delta < 0.0001f)
		{
			return (Hue: 0f, Saturation: 0f, Value: max);
		}
		float hue = ((max == r) ? (60f * ((g - b) / delta % 6f)) : ((max != g) ? (60f * ((r - g) / delta + 4f)) : (60f * ((b - r) / delta + 2f))));
		if (hue < 0f)
		{
			hue += 360f;
		}
		return (Hue: hue, Saturation: (max <= 0f) ? 0f : (delta / max), Value: max);
	}

	private static Vector4 FromPackedColour(uint packed)
	{
		return new Vector4((float)((packed >> 16) & 0xFF) / 255f, (float)((packed >> 8) & 0xFF) / 255f, (float)(packed & 0xFF) / 255f, 1f);
	}
}
