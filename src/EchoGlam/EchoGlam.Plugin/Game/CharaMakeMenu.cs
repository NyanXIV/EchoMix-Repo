using System.Collections.Generic;

namespace EchoGlam.Game;

public sealed record CharaMakeMenu(CustomizeIndex Index, CharaMakeKind Kind, IReadOnlyList<CharaMakeOption> Options, int Count, byte Initial);
