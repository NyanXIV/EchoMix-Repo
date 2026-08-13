namespace EchoNav.Nav;

public enum JourneyStage
{
	Idle,
	Starting,
	Returning,
	WalkingToShard,
	OpeningShard,
	Teleporting,
	WaitingForArrival,
	Buffing,
	Collecting,
	WalkingToTarget,
	Done,
	Failed
}
