using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Dalamud.Game.NativeWrapper;
using Dalamud.Memory;
using FFXIVClientStructs.FFXIV.Client.System.String;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace EchoNav.Nav;

public sealed class AethernetMenu
{
	private const string AddonName = "TelepotTown";

	private const int DestinationCountIndex = 3;

	private const string CurrentLocationMarker = "Current Location:";

	private const int ListComponentNodeType = 1022;

	private const int WorkingCallbackShape = 2;

	private const long ConfirmDelayMs = 250L;

	private int pendingIndex = -1;

	private long confirmAtTick;

	public string OpenAddonName { get; private set; } = string.Empty;

	public bool IsOpen => !string.IsNullOrEmpty(OpenAddonName);

	public string CurrentLocation { get; private set; } = string.Empty;

	public IReadOnlyList<string> Destinations { get; private set; } = Array.Empty<string>();

	public IReadOnlyList<string> NodeDump { get; private set; } = Array.Empty<string>();

	public IReadOnlyList<string> ValueDump { get; private set; } = Array.Empty<string>();

	public IReadOnlyList<(int Row, string Label)> ListRows { get; private set; } = Array.Empty<(int, string)>();

	public string LastSelectResult { get; private set; } = string.Empty;

	public bool IsSelecting => pendingIndex >= 0;

	public unsafe IReadOnlyList<string> ReadRowLabels()
	{
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0016: Unknown result type (might be due to invalid IL or missing references)
		//IL_0017: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Unknown result type (might be due to invalid IL or missing references)
		//IL_0063: Unknown result type (might be due to invalid IL or missing references)
		//IL_006d: Invalid comparison between Unknown and I4
		List<string> labels = new List<string>();
		try
		{
			AtkUnitBasePtr handle = Plugin.GameGui.GetAddonByName("TelepotTown", 1);
			if (handle.Address == (IntPtr)IntPtr.Zero)
			{
				LastSelectResult = "window isn't open";
				return labels;
			}
			AtkUnitBase* addon = (AtkUnitBase*)handle.Address;
			for (int i = 0; i < ((AtkUldManager)(&((AtkUnitBase)addon).UldManager)).NodeListCount; i++)
			{
				AtkResNode* node = ((AtkUldManager)(&((AtkUnitBase)addon).UldManager)).NodeList[i];
				if (node != null && (int)((AtkResNode)node).Type == 1022)
				{
					AtkComponentBase* component = ((AtkComponentNode)node).Component;
					if (component != null)
					{
						CollectText(&((AtkComponentBase)component).UldManager, labels);
					}
				}
			}
			LastSelectResult = $"read {labels.Count} labels from the node tree";
		}
		catch (Exception ex)
		{
			LastSelectResult = "failed: " + ex.Message;
			Plugin.Log.Warning(ex, "[EchoNav] Could not read the aethernet rows", Array.Empty<object>());
		}
		return labels;
	}

	private unsafe static void CollectText(AtkUldManager* uld, List<string> into, int depth = 0)
	{
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0036: Invalid comparison between Unknown and I4
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Invalid comparison between Unknown and I4
		if (uld == null || ((AtkUldManager)uld).NodeList == null || depth > 4)
		{
			return;
		}
		for (int i = 0; i < ((AtkUldManager)uld).NodeListCount; i++)
		{
			AtkResNode* node = ((AtkUldManager)uld).NodeList[i];
			if (node == null)
			{
				continue;
			}
			if ((int)((AtkResNode)node).Type == 3)
			{
				string text = ((object)(*(Utf8String*)(&((AtkTextNode)node).NodeText))/*cast due to constrained. prefix*/).ToString();
				if (!string.IsNullOrWhiteSpace(text))
				{
					into.Add(text);
				}
			}
			else if ((int)((AtkResNode)node).Type > 1000)
			{
				AtkComponentBase* child = ((AtkComponentNode)node).Component;
				if (child != null)
				{
					CollectText(&((AtkComponentBase)child).UldManager, into, depth + 1);
				}
			}
		}
	}

	public bool Select(int rowIndex)
	{
		if (!TryCallback(2, rowIndex))
		{
			return false;
		}
		pendingIndex = rowIndex;
		confirmAtTick = Environment.TickCount64 + 250;
		LastSelectResult = $"highlighted row {rowIndex}, confirming shortly";
		return true;
	}

	public void Tick()
	{
		if (pendingIndex >= 0 && Environment.TickCount64 >= confirmAtTick)
		{
			int index = pendingIndex;
			pendingIndex = -1;
			if (TryCallback(2, index))
			{
				LastSelectResult = $"confirmed row {index}";
			}
		}
	}

	public void CancelSelection()
	{
		pendingIndex = -1;
	}

	public unsafe bool TryCallback(int shape, int index)
	{
		//IL_000b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0010: Unknown result type (might be due to invalid IL or missing references)
		//IL_0011: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_005c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_008e: Unknown result type (might be due to invalid IL or missing references)
		//IL_00af: Unknown result type (might be due to invalid IL or missing references)
		//IL_00c5: Unknown result type (might be due to invalid IL or missing references)
		//IL_00e6: Unknown result type (might be due to invalid IL or missing references)
		try
		{
			AtkUnitBasePtr handle = Plugin.GameGui.GetAddonByName("TelepotTown", 1);
			if (handle.Address == (IntPtr)IntPtr.Zero)
			{
				LastSelectResult = "window isn't open";
				return false;
			}
			AtkUnitBase* addon = (AtkUnitBase*)handle.Address;
			AtkValue* values = (AtkValue*)stackalloc AtkValue[2];
			switch (shape)
			{
			case 0:
				Unsafe.Write(&((AtkValue)values).Type, (AtkValueType)3);
				((AtkValue)values).Int = index;
				((AtkUnitBase)addon).FireCallback(1u, values, false);
				break;
			case 1:
				Unsafe.Write(&((AtkValue)values).Type, (AtkValueType)3);
				((AtkValue)values).Int = 0;
				Unsafe.Write(&((AtkValue)((byte*)values + Unsafe.SizeOf<AtkValue>())).Type, (AtkValueType)3);
				((AtkValue)((byte*)values + Unsafe.SizeOf<AtkValue>())).Int = index;
				((AtkUnitBase)addon).FireCallback(2u, values, false);
				break;
			case 2:
				Unsafe.Write(&((AtkValue)values).Type, (AtkValueType)3);
				((AtkValue)values).Int = 11;
				Unsafe.Write(&((AtkValue)((byte*)values + Unsafe.SizeOf<AtkValue>())).Type, (AtkValueType)3);
				((AtkValue)((byte*)values + Unsafe.SizeOf<AtkValue>())).Int = index;
				((AtkUnitBase)addon).FireCallback(2u, values, false);
				break;
			default:
				Unsafe.Write(&((AtkValue)values).Type, (AtkValueType)3);
				((AtkValue)values).Int = index;
				((AtkUnitBase)addon).FireCallback(1u, values, true);
				break;
			}
			LastSelectResult = $"sent callback shape {shape} with index {index}";
			return true;
		}
		catch (Exception ex)
		{
			LastSelectResult = "failed: " + ex.Message;
			Plugin.Log.Warning(ex, "[EchoNav] Aethernet callback failed", Array.Empty<object>());
			return false;
		}
	}

	public unsafe void Refresh()
	{
		//IL_0042: Unknown result type (might be due to invalid IL or missing references)
		//IL_0047: Unknown result type (might be due to invalid IL or missing references)
		//IL_0048: Unknown result type (might be due to invalid IL or missing references)
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		OpenAddonName = string.Empty;
		CurrentLocation = string.Empty;
		Destinations = Array.Empty<string>();
		NodeDump = Array.Empty<string>();
		ValueDump = Array.Empty<string>();
		try
		{
			AtkUnitBasePtr handle = Plugin.GameGui.GetAddonByName("TelepotTown", 1);
			if (handle.Address != (IntPtr)IntPtr.Zero)
			{
				AtkUnitBase* addon = (AtkUnitBase*)handle.Address;
				if (((AtkUnitBase)addon).IsVisible)
				{
					OpenAddonName = "TelepotTown";
					NodeDump = DumpText(addon);
					ValueDump = DumpValues(addon);
					CurrentLocation = ReadCurrentLocation(NodeDump);
					Destinations = ReadDestinations(addon);
				}
			}
		}
		catch (Exception ex)
		{
			Plugin.Log.Warning(ex, "[EchoNav] Could not read the aethernet window", Array.Empty<object>());
		}
	}

	private static string ReadCurrentLocation(IReadOnlyList<string> nodeDump)
	{
		foreach (string line in nodeDump)
		{
			int marker = line.IndexOf("Current Location:", StringComparison.OrdinalIgnoreCase);
			if (marker >= 0)
			{
				string value = line.Substring(marker + "Current Location:".Length).Trim();
				int quote = value.IndexOf('"');
				if (quote >= 0)
				{
					value = value.Substring(0, quote);
				}
				return value.Trim();
			}
		}
		return string.Empty;
	}

	private unsafe static List<string> ReadDestinations(AtkUnitBase* addon)
	{
		//IL_002c: Unknown result type (might be due to invalid IL or missing references)
		//IL_0031: Unknown result type (might be due to invalid IL or missing references)
		//IL_0032: Unknown result type (might be due to invalid IL or missing references)
		//IL_0033: Unknown result type (might be due to invalid IL or missing references)
		//IL_0038: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_003d: Invalid comparison between Unknown and I4
		//IL_003f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0043: Invalid comparison between Unknown and I4
		//IL_0045: Unknown result type (might be due to invalid IL or missing references)
		//IL_0049: Invalid comparison between Unknown and I4
		//IL_0057: Unknown result type (might be due to invalid IL or missing references)
		//IL_0058: Unknown result type (might be due to invalid IL or missing references)
		//IL_0066: Unknown result type (might be due to invalid IL or missing references)
		//IL_0067: Unknown result type (might be due to invalid IL or missing references)
		List<string> names = new List<string>();
		if (((AtkUnitBase)addon).AtkValues == null)
		{
			return names;
		}
		List<string> strings = new List<string>();
		for (int i = 0; i < ((AtkUnitBase)addon).AtkValuesCount; i++)
		{
			AtkValue value = ((AtkValue*)((AtkUnitBase)addon).AtkValues)[i];
			AtkValueType type = value.Type;
			bool flag = (((int)type == 8 || (int)type == 10 || (int)type == 40) ? true : false);
			if (flag && value.String.Value != null)
			{
				string text = MemoryHelper.ReadStringNullTerminated((IntPtr)(nint)value.String.Value);
				if (!string.IsNullOrWhiteSpace(text) && !text.Contains(':'))
				{
					strings.Add(text);
				}
			}
		}
		if (strings.Count > 1)
		{
			names.AddRange(strings.GetRange(1, strings.Count - 1));
		}
		return names;
	}

	private unsafe static List<string> DumpValues(AtkUnitBase* addon)
	{
		//IL_0029: Unknown result type (might be due to invalid IL or missing references)
		//IL_002e: Unknown result type (might be due to invalid IL or missing references)
		//IL_002f: Unknown result type (might be due to invalid IL or missing references)
		//IL_0030: Unknown result type (might be due to invalid IL or missing references)
		//IL_0035: Unknown result type (might be due to invalid IL or missing references)
		//IL_0037: Unknown result type (might be due to invalid IL or missing references)
		//IL_003a: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Expected I4, but got Unknown
		//IL_00b4: Unknown result type (might be due to invalid IL or missing references)
		//IL_006a: Unknown result type (might be due to invalid IL or missing references)
		//IL_006b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0064: Unknown result type (might be due to invalid IL or missing references)
		//IL_0068: Invalid comparison between Unknown and I4
		//IL_0079: Unknown result type (might be due to invalid IL or missing references)
		//IL_007a: Unknown result type (might be due to invalid IL or missing references)
		//IL_010a: Unknown result type (might be due to invalid IL or missing references)
		//IL_010b: Unknown result type (might be due to invalid IL or missing references)
		List<string> lines = new List<string>();
		if (((AtkUnitBase)addon).AtkValues == null)
		{
			return lines;
		}
		for (int i = 0; i < ((AtkUnitBase)addon).AtkValuesCount; i++)
		{
			AtkValue value = ((AtkValue*)((AtkUnitBase)addon).AtkValues)[i];
			AtkValueType type = value.Type;
			string text;
			switch (type - 2)
			{
			default:
				if ((int)type == 40)
				{
					goto case 6;
				}
				goto case 2;
			case 6:
			case 8:
				text = ((value.String.Value == null) ? string.Empty : MemoryHelper.ReadStringNullTerminated((IntPtr)(nint)value.String.Value));
				break;
			case 1:
				text = value.Int.ToString();
				break;
			case 3:
				text = value.UInt.ToString();
				break;
			case 0:
				text = ((value.Byte != 0) ? "true" : "false");
				break;
			case 2:
			case 4:
			case 5:
			case 7:
				text = string.Empty;
				break;
			}
			string text2 = text;
			if (!string.IsNullOrWhiteSpace(text2))
			{
				lines.Add($"[{i}] {value.Type} {text2}");
			}
		}
		return lines;
	}

	private unsafe static List<string> DumpText(AtkUnitBase* addon)
	{
		//IL_003b: Unknown result type (might be due to invalid IL or missing references)
		//IL_0041: Invalid comparison between Unknown and I4
		List<string> lines = new List<string>();
		if (((AtkUldManager)(&((AtkUnitBase)addon).UldManager)).NodeList == null)
		{
			return lines;
		}
		for (int i = 0; i < ((AtkUldManager)(&((AtkUnitBase)addon).UldManager)).NodeListCount; i++)
		{
			AtkResNode* node = ((AtkUldManager)(&((AtkUnitBase)addon).UldManager)).NodeList[i];
			if (node != null && (int)((AtkResNode)node).Type == 3)
			{
				string text = ((object)(*(Utf8String*)(&((AtkTextNode)node).NodeText))/*cast due to constrained. prefix*/).ToString();
				if (!string.IsNullOrWhiteSpace(text))
				{
					lines.Add($"[{i}] text \"{text}\"");
				}
			}
		}
		return lines;
	}
}
