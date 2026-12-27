namespace AgentCommunication.Protocol.Channel;

/// <summary>Дія, яку клієнт просить у фонового процесу; у каналі передається назвою.</summary>
internal enum ProtocolMethod
{
    None = 0,
    SubmitClaim = 1,
    CloseClaim = 2,
    SendReply = 3,
    GetActiveClaims = 4,
    ReadNewMessages = 5,
    GetConnection = 7,
    StartLogin = 8,
    ResetLogin = 9,
    SubmitLoginAnswer = 10,
    CloseSession = 11,
    GetGroups = 12,
    GetProjects = 13,
    GetRepository = 14,
    AddProject = 15,
    UpdateProject = 16,
    AddExtraForToday = 17,
    RemoveProject = 18,
    UpdatePauseForAll = 19,
    GetOwnClaims = 20,
    ConvertGroup = 21,
    StopOutdated = 22,
    SetOrchestrator = 23,
    DownloadImage = 24,
    SendImage = 25,
    DownloadFile = 26,
}
