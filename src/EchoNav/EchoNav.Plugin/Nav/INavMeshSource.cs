using DotRecast.Detour;

namespace EchoNav.Nav;

public interface INavMeshSource
{
	DtNavMesh? Mesh { get; }

	bool IsReady => Mesh != null;
}
