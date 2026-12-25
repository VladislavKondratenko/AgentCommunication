using System.Globalization;
using AgentCommunication.Domain.Connection;
using AgentCommunication.Telegram.Notices;

namespace AgentCommunication.Telegram.Connection;

internal sealed class StatusBoard : IStatusBoard
{
    private const int VisibleKeyDigits = 4;
    private const string Mask = "•••";

    private volatile StatusSnapshot _snapshot = new() { State = ConnectionState.Unknown };
    private volatile string? _maskedApiId;
    private volatile Notice? _savingNotice;

    public ConnectionStatus BuildStatus()
    {
        StatusSnapshot snapshot = _snapshot;
        Notice? savingNotice = snapshot.State == ConnectionState.Connected ? _savingNotice : null;
        Notice? notice = snapshot.Notice ?? savingNotice;
        return new()
        {
            State = snapshot.State,
            QrLoginUrl = snapshot.QrLoginUrl,
            AccountName = snapshot.Account?.Name,
            UserId = snapshot.Account?.UserId,
            MaskedApiId = _maskedApiId,
            ErrorText = NoticeTextBuilder.BuildText(notice),
        };
    }

    public void SetSavingNotice(Notice? notice)
    {
        _savingNotice = notice;
    }

    public void SetKey(ApiKey key)
    {
        string apiId = key.ApiId.ToString(CultureInfo.InvariantCulture);
        string visible = apiId.Length > VisibleKeyDigits ? apiId[..VisibleKeyDigits] : string.Empty;
        _maskedApiId = $"{visible}{Mask}";
    }

    public void Publish(StatusSnapshot snapshot)
    {
        _snapshot = snapshot;
    }
}
