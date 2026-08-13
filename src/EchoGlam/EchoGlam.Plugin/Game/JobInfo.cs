namespace EchoGlam.Game;

public readonly record struct JobInfo(uint Id, string Abbreviation, string Name, JobGroup Group)
{
	public uint IconId => 62100 + Id;
}
