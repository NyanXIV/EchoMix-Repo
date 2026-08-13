namespace EchoMix.Shared;

public static class RelayMessageType
{
	public const string RegisterHost = "RegisterHost";

	public const string HostRegistered = "HostRegistered";

	public const string JoinRoom = "JoinRoom";

	public const string JoinAccepted = "JoinAccepted";

	public const string JoinRejected = "JoinRejected";

	public const string TrackInfo = "TrackInfo";

	public const string ProximityModeChanged = "ProximityModeChanged";

	public const string ListenerRosterChanged = "ListenerRosterChanged";

	public const string Bye = "Bye";

	public const string HostRosterChanged = "HostRosterChanged";

	public const string PromoteHost = "PromoteHost";

	public const string LeadChanged = "LeadChanged";

	public const string SpectrumUpdate = "SpectrumUpdate";

	public const string SongRequestChunk = "SongRequestChunk";

	public const string SongRequestDeclined = "SongRequestDeclined";

	public const string SubmitBugReport = "SubmitBugReport";

	public const string BugReportAck = "BugReportAck";

	public const string ServerNotice = "ServerNotice";

	public const string RequestPublicShows = "RequestPublicShows";

	public const string PublicShowsSnapshot = "PublicShowsSnapshot";

	public const string ShowImageChunk = "ShowImageChunk";

	public const string UpdateShowName = "UpdateShowName";

	public const string SubmitShowReport = "SubmitShowReport";

	public const string ShowReportAck = "ShowReportAck";

	public const string RequestDjProfiles = "RequestDjProfiles";

	public const string DjProfilesSnapshot = "DjProfilesSnapshot";

	public const string GetDjProfileDetail = "GetDjProfileDetail";

	public const string DjProfileDetailSnapshot = "DjProfileDetailSnapshot";

	public const string SaveDjProfile = "SaveDjProfile";

	public const string DjProfileSaveResult = "DjProfileSaveResult";

	public const string DeleteDjProfile = "DeleteDjProfile";

	public const string DjProfileDeleteResult = "DjProfileDeleteResult";

	public const string DjProfileImageChunk = "DjProfileImageChunk";

	public const string DjProfileImageAck = "DjProfileImageAck";

	public const string SubmitDjProfileReport = "SubmitDjProfileReport";

	public const string DjProfileReportAck = "DjProfileReportAck";

	public const string ToggleDjProfileLike = "ToggleDjProfileLike";

	public const string DjProfileLikeResult = "DjProfileLikeResult";

	public const string ToggleDjProfileFollow = "ToggleDjProfileFollow";

	public const string DjProfileFollowResult = "DjProfileFollowResult";

	public const string DeckQueuesUpdate = "DeckQueuesUpdate";

	public const string RegisterPresence = "RegisterPresence";

	public const string FollowedDjWentLive = "FollowedDjWentLive";
}
