namespace EchoMix.Shared;

public static class MessageType
{
	public const string LoadTrack = "LoadTrack";

	public const string TogglePlay = "TogglePlay";

	public const string SetCue = "SetCue";

	public const string JumpToCue = "JumpToCue";

	public const string SetPosition = "SetPosition";

	public const string SetGain = "SetGain";

	public const string SetTrim = "SetTrim";

	public const string SetEq = "SetEq";

	public const string SetFilter = "SetFilter";

	public const string SetCrossfader = "SetCrossfader";

	public const string SetCrossfaderCurve = "SetCrossfaderCurve";

	public const string SetAutoDj = "SetAutoDj";

	public const string SetLocalIdentity = "SetLocalIdentity";

	public const string SetMasterVolume = "SetMasterVolume";

	public const string CreatePlaylist = "CreatePlaylist";

	public const string DeletePlaylist = "DeletePlaylist";

	public const string RenamePlaylist = "RenamePlaylist";

	public const string UploadTrack = "UploadTrack";

	public const string RemoveTrack = "RemoveTrack";

	public const string RequestPlaylists = "RequestPlaylists";

	public const string SetOutputMuted = "SetOutputMuted";

	public const string Shutdown = "Shutdown";

	public const string AssignTrackToDeck = "AssignTrackToDeck";

	public const string RemoveFromDeckQueue = "RemoveFromDeckQueue";

	public const string SetTrackGain = "SetTrackGain";

	public const string DeckQueuesSnapshot = "DeckQueuesSnapshot";

	public const string UnloadDeck = "UnloadDeck";

	public const string SetDeckAutoplay = "SetDeckAutoplay";

	public const string SetDeckSync = "SetDeckSync";

	public const string SetDeckTempo = "SetDeckTempo";

	public const string SetTrackBpm = "SetTrackBpm";

	public const string PreviewTrack = "PreviewTrack";

	public const string StopPreviewTrack = "StopPreviewTrack";

	public const string SetPreviewVolume = "SetPreviewVolume";

	public const string SetPreviewDampenVolume = "SetPreviewDampenVolume";

	public const string UploadSoundPad = "UploadSoundPad";

	public const string SetSoundPadLabel = "SetSoundPadLabel";

	public const string RemoveSoundPad = "RemoveSoundPad";

	public const string PlaySoundPad = "PlaySoundPad";

	public const string RequestSoundPads = "RequestSoundPads";

	public const string SetSoundPadLoop = "SetSoundPadLoop";

	public const string SetSoundPadLoopInterval = "SetSoundPadLoopInterval";

	public const string SetSoundPadVolume = "SetSoundPadVolume";

	public const string MixerStatus = "MixerStatus";

	public const string Spectrum = "Spectrum";

	public const string ListenSpectrum = "ListenSpectrum";

	public const string PlaylistsSnapshot = "PlaylistsSnapshot";

	public const string SoundPadsSnapshot = "SoundPadsSnapshot";

	public const string StartBroadcast = "StartBroadcast";

	public const string StopBroadcast = "StopBroadcast";

	public const string SetProximityMode = "SetProximityMode";

	public const string ConnectToRemote = "ConnectToRemote";

	public const string DisconnectFromRemote = "DisconnectFromRemote";

	public const string SetListenVolume = "SetListenVolume";

	public const string JoinAsHost = "JoinAsHost";

	public const string PromoteHost = "PromoteHost";

	public const string SetMonitorVolume = "SetMonitorVolume";

	public const string StartSpotifyMode = "StartSpotifyMode";

	public const string StopSpotifyMode = "StopSpotifyMode";

	public const string SpotifySkipNext = "SpotifySkipNext";

	public const string SpotifySkipPrevious = "SpotifySkipPrevious";

	public const string SpotifyTogglePlayPause = "SpotifyTogglePlayPause";

	public const string RequestAudioInputDevices = "RequestAudioInputDevices";

	public const string AudioInputDevicesSnapshot = "AudioInputDevicesSnapshot";

	public const string StartExternalInputMode = "StartExternalInputMode";

	public const string StopExternalInputMode = "StopExternalInputMode";

	public const string RequestCapturableProcesses = "RequestCapturableProcesses";

	public const string CapturableProcessesSnapshot = "CapturableProcessesSnapshot";

	public const string RequestSong = "RequestSong";

	public const string AcceptSongRequest = "AcceptSongRequest";

	public const string DeclineSongRequest = "DeclineSongRequest";

	public const string PendingSongRequestsSnapshot = "PendingSongRequestsSnapshot";

	public const string SetSongRequestAccessControl = "SetSongRequestAccessControl";

	public const string SubmitBugReport = "SubmitBugReport";

	public const string BugReportResult = "BugReportResult";

	public const string RequestPublicShows = "RequestPublicShows";

	public const string PublicShowsSnapshot = "PublicShowsSnapshot";

	public const string ReportShow = "ReportShow";

	public const string ReportShowResult = "ReportShowResult";

	public const string RequestDjProfiles = "RequestDjProfiles";

	public const string DjProfilesSnapshot = "DjProfilesSnapshot";

	public const string GetDjProfileDetail = "GetDjProfileDetail";

	public const string DjProfileDetailSnapshot = "DjProfileDetailSnapshot";

	public const string SaveDjProfile = "SaveDjProfile";

	public const string DjProfileSaveResult = "DjProfileSaveResult";

	public const string DeleteDjProfile = "DeleteDjProfile";

	public const string DjProfileDeleteResult = "DjProfileDeleteResult";

	public const string ReportDjProfile = "ReportDjProfile";

	public const string DjProfileReportResult = "DjProfileReportResult";

	public const string ToggleDjProfileLike = "ToggleDjProfileLike";

	public const string DjProfileLikeResult = "DjProfileLikeResult";

	public const string ToggleDjProfileFollow = "ToggleDjProfileFollow";

	public const string DjProfileFollowResult = "DjProfileFollowResult";

	public const string FollowedDjWentLive = "FollowedDjWentLive";

	public const string SetDjProfileImage = "SetDjProfileImage";

	public const string DjProfileImageResult = "DjProfileImageResult";

	public const string SetShowImage = "SetShowImage";

	public const string SetShowName = "SetShowName";
}
