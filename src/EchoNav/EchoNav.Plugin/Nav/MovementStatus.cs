namespace EchoNav.Nav;

public enum MovementStatus
{
	Idle,
	Probing,
	Running,
	Arrived,
	Blocked,
	WaitingForFocus,
	Cancelled
}
