using FFXIVClientStructs.FFXIV.Client.Game;
using FFXIVClientStructs.FFXIV.Client.Game.Control;

namespace EchoNav.Nav;

public static class CameraReader
{
	public unsafe static float? Heading
	{
		get
		{
			try
			{
				CameraManager* manager = CameraManager.Instance();
				if (manager == null)
				{
					return null;
				}
				Camera* camera = ((CameraManager)manager).GetActiveCamera();
				return (camera == null) ? ((float?)null) : new float?(((Camera)camera).DirH);
			}
			catch
			{
				return null;
			}
		}
	}
}
