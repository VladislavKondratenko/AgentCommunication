using AgentCommunication.Telegram.Notices;
using WTelegram;

namespace AgentCommunication.Telegram.Gateway;

internal sealed class WTelegramGatewayFactory : ITelegramGatewayFactory
{
    // Довше чекати мовчки не можна: команда агента має отримати відмову з часом, а не зависнути.
    private const int LongestSilentWaitSeconds = 5;
    // Кожна помилка в коді чи паролі знову питає людину; після цієї кількості вхід починають заново.
    private const int LoginAnswerAttempts = 5;

    private readonly IGroupWhitelist _whitelist;
    private readonly TimeProvider _timeProvider;
    private readonly SupergroupCache _cache = new();

    public WTelegramGatewayFactory(IGroupWhitelist whitelist, TimeProvider timeProvider)
    {
        _whitelist = whitelist;
        _timeProvider = timeProvider;
    }

    public ITelegramGateway Create(GatewayRequest request)
    {
        // Журнал бібліотеки містить дані акаунта й посилання для входу (A15); типово вона пише його в консоль.
        Helpers.Log = (_, _) => { };
        if (request.SavedSession.Length == 0)
        {
            _cache.Clear();
        }

        LibraryCallRunner calls = new(_timeProvider);
        ClientSettings settings = new(request, calls);
        SignalQueue signals = new();
        TranscriptInbox transcripts = new();
        Client client = CreateClient(request, settings);
        SignalListener listener = new(_whitelist, signals, transcripts, calls, () => client.User);
        listener.StartListening(client);

        SupergroupFinder groups = new(client, calls, _cache);
        VoiceTranscriber voices = new(calls, transcripts, _timeProvider);
        return new WTelegramGateway(client, settings, calls, groups, voices, signals);
    }

    private static Client CreateClient(GatewayRequest request, ClientSettings settings)
    {
        try
        {
            return new(settings.ReadSetting, request.SavedSession, request.SaveSession)
            {
                FloodRetryThreshold = LongestSilentWaitSeconds,
                MaxCodePwdAttempts = LoginAnswerAttempts,
            };
        }
        catch (Exception)
        {
            throw new GatewayException(GatewayFailure.Rejected, NoticeCode.SessionUnreadable);
        }
    }
}
