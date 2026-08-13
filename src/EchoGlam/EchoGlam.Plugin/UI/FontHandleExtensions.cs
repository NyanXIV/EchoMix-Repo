using System;
using Dalamud.Interface.ManagedFontAtlas;

namespace EchoGlam.UI;

public static class FontHandleExtensions
{
	public static IDisposable? PushSafe(this IFontHandle handle)
	{
		if (!handle.Available)
		{
			return null;
		}
		return handle.Push();
	}
}
