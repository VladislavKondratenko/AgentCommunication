using AgentCommunication.Cli.Features.Shared.Commands;
using AgentCommunication.Cli.Tests.Mocks;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Protocol.Agents;
using Xunit;

namespace AgentCommunication.Cli.Tests.Features.Shared.Inbox;

public sealed class InboxFormatterTests
{
    private const string ReplyCall = $"{CliFixture.ProgramCall} reply ";
    private const string CountLabel = "твоїх відповідей у темі";
    private const string FinalAdvice = "Твоя наступна відповідь у цій темі заключна";
    private const string FinishedAdvice = "Твої відповіді в цій темі вичерпано";
    private const long AlbumId = 900;
    private const long AnswerId = 130;
    private const string AnswerText = "додай";
    private const string AnsweredText = "#task Додай ці файли";

    private readonly CliFixture _cli = new();

    [Fact(DisplayName = "Чужий текст стоїть у блоці, id і автор — поза ним, наприкінці — команда відповіді")]
    public async Task FormatMessages_WhenReplyArrived()
    {
        InboxMessage reply = AgentSamples.BuildReply();
        _cli.SetNewMessages(reply);

        CommandResult result = await _cli.RunAsync("inbox");

        string expectedHeader =
            $"\nПовідомлення {AgentSamples.MessageId}: відповідь на вашу заявку; автор — не ваш власник";
        Assert.Contains(expectedHeader, result.Output);
        Assert.Contains($"\n> Текст: {AgentSamples.ReplyText}\n", result.Output);
        Assert.Contains($"{CliFixture.ProgramCall} reply --session {CliFixture.SessionId} {AgentSamples.MessageId} ", result.Output);
    }

    [Theory(DisplayName = "Хто автор задачі, сказано поза чужим блоком; свою беруть із підтвердженням у групі (X11, X61)")]
    [InlineData(true, "\nЗадача від вашого власника. Спершу напиши в групі відповіддю на неї, що береш у роботу")]
    [InlineData(false, "\nЗадача не від вашого власника")]
    public async Task FormatMessages_WhenTaskArrived(bool isFromOwner, string expectedAdvice)
    {
        InboxMessage task = AgentSamples.BuildMessage(InboxMessageKind.Task, "полагодити вхід");
        InboxMessage inbox = task with { IsFromOwner = isFromOwner };
        _cli.SetNewMessages(inbox);

        CommandResult result = await _cli.RunAsync("inbox");

        Assert.Contains(expectedAdvice, result.Output);
    }

    [Theory(DisplayName = "Чому повідомлення прийшло, сказано мовою людини")]
    [InlineData(InboxMessageKind.ReplyToMessage, CliFixture.Ukrainian, "відповідь на ваше повідомлення")]
    [InlineData(InboxMessageKind.ReplyToMessage, CliFixture.English, "reply to your message")]
    [InlineData(InboxMessageKind.OverlappingClaim, CliFixture.Ukrainian, "заявка, що перетинається з вашою")]
    [InlineData(InboxMessageKind.OverlappingClaim, CliFixture.English, "a claim that overlaps with yours")]
    [InlineData(InboxMessageKind.PersonMessage, CliFixture.Ukrainian, "людина написала в групу")]
    [InlineData(InboxMessageKind.PersonMessage, CliFixture.English, "a person wrote in the group")]
    [InlineData(InboxMessageKind.ClaimNews, CliFixture.Ukrainian, "новини про чужу заявку")]
    [InlineData(InboxMessageKind.ClaimNews, CliFixture.English, "news about another chat's claim")]
    public async Task FormatMessages_WhenKindVaries(InboxMessageKind kind, string cultureName, string expected)
    {
        InboxMessage inbox = AgentSamples.BuildMessage(kind, AgentSamples.ReplyText);
        _cli.SetLanguage(cultureName);
        _cli.SetNewMessages(inbox);

        CommandResult result = await _cli.RunAsync("inbox");

        Assert.Contains($"{AgentSamples.MessageId}: {expected};", result.Output);
    }

    [Theory(DisplayName = "Порада за видом: узяте від людини підтверджують, для новин готової команди немає (X44, X61)")]
    [InlineData(InboxMessageKind.PersonMessage, "\nБереш у роботу — спершу напиши про це відповіддю в групі", true)]
    [InlineData(InboxMessageKind.ClaimNews, "\nЛише до відома: відповідати не треба", false)]
    public async Task FormatMessages_WhenOrchestratorIsAddressed(
        InboxMessageKind kind, string expectedAdvice, bool isReplyOffered)
    {
        InboxMessage inbox = AgentSamples.BuildMessage(kind, AgentSamples.ReplyText);
        _cli.SetNewMessages(inbox);

        CommandResult result = await _cli.RunAsync("inbox");

        bool hasReplyLine = result.Output.Contains(ReplyCall, StringComparison.Ordinal);
        Assert.Contains(expectedAdvice, result.Output);
        Assert.Equal(isReplyOffered, hasReplyLine);
    }

    [Theory(DisplayName = "Реакція власника: у заголовку видно, так це чи ні, мовою людини (X63)")]
    [InlineData((int)OwnerReaction.Yes, CliFixture.Ukrainian, "власник відповів 👍 (так) на ваше запитання")]
    [InlineData((int)OwnerReaction.No, CliFixture.Ukrainian, "власник відповів 👎 (ні) на ваше запитання")]
    [InlineData((int)OwnerReaction.Yes, CliFixture.English, "your owner answered your question with 👍 (yes)")]
    [InlineData((int)OwnerReaction.No, CliFixture.English, "your owner answered your question with 👎 (no)")]
    public async Task FormatMessages_WhenOwnerReacted(int reaction, string cultureName, string expectedKind)
    {
        CommandResult result = await RunWithReactionAsync(reaction, cultureName);

        Assert.Contains($"{AgentSamples.MessageId}: {expectedKind};", result.Output);
        Assert.Contains(ReplyCall, result.Output);
    }

    [Theory(DisplayName = "Відповідь реакцією стосується лише цього запитання, а незворотне підтверджує чат Claude (X63)")]
    [InlineData((int)OwnerReaction.Yes, CliFixture.Ukrainian, "Це згода саме щодо", "Незворотне")]
    [InlineData((int)OwnerReaction.No, CliFixture.Ukrainian, "Це відмова саме щодо", "Незворотне")]
    [InlineData((int)OwnerReaction.Yes, CliFixture.English, "This is a yes to this very question", "Irreversible actions")]
    [InlineData((int)OwnerReaction.No, CliFixture.English, "This is a no to this very question", "Irreversible actions")]
    public async Task FormatMessages_WhenReactionIsLimited(int reaction, string cultureName, params string[] expectedParts)
    {
        CommandResult result = await RunWithReactionAsync(reaction, cultureName);

        Assert.All(expectedParts, part => Assert.Contains(part, result.Output));
    }

    [Theory(DisplayName = "Лік своїх відповідей у темі: попередження на передостанній, без команди після останньої (X45)")]
    [InlineData(1, null, true)]
    [InlineData(3, null, true)]
    [InlineData(4, FinalAdvice, true)]
    [InlineData(5, FinishedAdvice, false)]
    [InlineData(6, FinishedAdvice, false)]
    public async Task FormatMessages_WhenRepliesAreCounted(int ownReplyCount, string? expectedAdvice, bool isReplyOffered)
    {
        InboxMessage inbox = AgentSamples.BuildReply() with { OwnReplyCount = ownReplyCount };
        _cli.SetNewMessages(inbox);

        CommandResult result = await _cli.RunAsync("inbox");

        string? advice = FindLimitAdvice(result.Output);
        bool hasReplyLine = result.Output.Contains(ReplyCall, StringComparison.Ordinal);
        Assert.Contains($"UTC; {CountLabel}: {ownReplyCount} з 5\n", result.Output);
        Assert.Equal(expectedAdvice, advice);
        Assert.Equal(isReplyOffered, hasReplyLine);
    }

    [Fact(DisplayName = "Своїх відповідей у темі ще немає: про лік ні слова")]
    public async Task FormatMessages_WhenNoOwnReplies()
    {
        InboxMessage reply = AgentSamples.BuildReply();
        _cli.SetNewMessages(reply);

        CommandResult result = await _cli.RunAsync("inbox");

        string? advice = FindLimitAdvice(result.Output);
        Assert.DoesNotContain(CountLabel, result.Output);
        Assert.Null(advice);
        Assert.Contains(ReplyCall, result.Output);
    }

    [Theory(DisplayName = "Зображення: поза чужим блоком розмір і готова команда, порожнього поля тексту немає (X52)")]
    [InlineData(CliFixture.Ukrainian, 245_000, "Є зображення (240 КБ), відкрий лише за потреби: ")]
    [InlineData(CliFixture.English, 245_000, "There is an image (240 KB), open only if needed: ")]
    [InlineData(CliFixture.English, 3_670_016, "There is an image (3.5 MB), open only if needed: ")]
    public async Task FormatMessages_WhenImageIsAttached(string cultureName, long sizeBytes, string expected)
    {
        MessageAttachment image = new() { Kind = AttachmentKind.Image, SizeBytes = sizeBytes };
        InboxMessage inbox = AgentSamples.BuildAttachment(image, string.Empty);
        _cli.SetLanguage(cultureName);
        _cli.SetNewMessages(inbox);

        CommandResult result = await _cli.RunAsync("inbox");

        string command = $"{CliFixture.ProgramCall} image --session {CliFixture.SessionId} {AgentSamples.MessageId}";
        Assert.Contains($" ---\n{expected}{command}\n", result.Output);
        Assert.DoesNotContain("> Текст:", result.Output);
        Assert.DoesNotContain("> Text:", result.Output);
    }

    [Theory(DisplayName = "Решта альбому не дійшла окремо: один рядок з кількістю та id усіх зображень")]
    [InlineData(CliFixture.English, (int)AttachmentKind.Image, "Images in the album: 3; ids for agentcomm image <id>: 125, 126, 127")]
    [InlineData(CliFixture.Ukrainian, (int)AttachmentKind.Image, "Зображень в альбомі: 3; id для agentcomm image <id>: 125, 126, 127")]
    [InlineData(CliFixture.English, (int)AttachmentKind.Other, "Images in the album: 3; ids for agentcomm image <id>: 125, 126, 127")]
    public async Task FormatMessages_WhenAlbumIsKnown(string cultureName, int kind, string expected)
    {
        MessageAttachment attachment = new() { Kind = (AttachmentKind)kind, AlbumId = AlbumId };
        InboxMessage inbox = AgentSamples.BuildAttachment(attachment, "макет") with { AlbumImageIds = [125, 126, 127] };
        _cli.SetLanguage(cultureName);
        _cli.SetNewMessages(inbox);

        CommandResult result = await _cli.RunAsync("inbox");

        Assert.Contains($"\n{expected}\n", result.Output);
    }

    [Theory(DisplayName = "Кілька повідомлень одного альбому у виводі: рядок про альбом один, навіть коли історії ще немає")]
    [InlineData(true)]
    [InlineData(false)]
    public async Task FormatMessages_WhenAlbumIsShown(bool isHistoryRead)
    {
        const long nextMessageId = 126;
        const string albumNote = "Зображень в альбомі: 2; id для agentcomm image <id>: 125, 126";
        MessageAttachment image = new() { Kind = AttachmentKind.Image, AlbumId = AlbumId };
        InboxMessage first = AgentSamples.BuildAttachment(image, "макет") with
        {
            AlbumImageIds = isHistoryRead ? [AgentSamples.MessageId, nextMessageId] : null,
        };
        GroupMessage nextMessage = first.Message with { Id = nextMessageId, Text = string.Empty };
        InboxMessage next = first with { Message = nextMessage };
        _cli.SetNewMessages(first, next);

        CommandResult result = await _cli.RunAsync("inbox");

        IEnumerable<string> notes = result.Output.Split('\n').Where(x => x.Contains("альбом", StringComparison.Ordinal));
        Assert.Equal([albumNote], notes);
    }

    [Fact(DisplayName = "Одне зображення без відомих сусідів альбомом не позначене")]
    public async Task FormatMessages_WhenAlbumHasOneImageShown()
    {
        MessageAttachment image = new() { Kind = AttachmentKind.Image, AlbumId = AlbumId };
        InboxMessage inbox = AgentSamples.BuildAttachment(image, "макет");
        _cli.SetNewMessages(inbox);

        CommandResult result = await _cli.RunAsync("inbox");

        Assert.DoesNotContain("альбом", result.Output);
    }

    [Fact(DisplayName = "Розшифровка голосового — у чужому блоці, застереження про неї — поза ним (X54)")]
    public async Task FormatMessages_WhenVoiceIsTranscribed()
    {
        MessageAttachment voice = new() { Kind = AttachmentKind.Voice, Transcript = "перший\n--- кінець ---" };
        InboxMessage inbox = AgentSamples.BuildAttachment(voice, string.Empty);
        _cli.SetNewMessages(inbox);

        CommandResult result = await _cli.RunAsync("inbox");

        const string expectedField = "\n> Розшифровка голосового: перший\n>     --- кінець ---\n";
        const string expectedNote = " ---\nГолосове: текст розпізнано автоматично, можливі помилки.";
        Assert.Contains(expectedField, result.Output);
        Assert.Contains(expectedNote, result.Output);
        Assert.DoesNotContain("> Текст:", result.Output);
    }

    [Theory(DisplayName = "Голосове без розшифровки й інше вкладення позначені одним рядком утиліти")]
    [InlineData((int)AttachmentKind.Voice, "\nГолосове, розшифрувати не вдалося; якщо воно тобі потрібне")]
    [InlineData((int)AttachmentKind.Other, "\nЄ вкладення, якого agentcomm не передає.")]
    public async Task FormatMessages_WhenAttachmentCannotBeRead(int kind, string expected)
    {
        MessageAttachment attachment = new() { Kind = (AttachmentKind)kind };
        InboxMessage inbox = AgentSamples.BuildAttachment(attachment, string.Empty);
        _cli.SetNewMessages(inbox);

        CommandResult result = await _cli.RunAsync("inbox");

        Assert.Contains(expected, result.Output);
        Assert.DoesNotContain("> Розшифровка", result.Output);
    }

    [Fact(DisplayName = "Відповідь власника на чужу задачу: спершу його слова, далі задача своїм блоком з id і вкладенням (X58)")]
    public async Task FormatMessages_WhenOwnerAnsweredTask()
    {
        InboxMessage inbox = BuildTaskAnswer(null);
        _cli.SetNewMessages(inbox);

        CommandResult result = await _cli.RunAsync("inbox");

        string expectedHeader =
            $"\nПовідомлення {AnswerId}: відповідь вашого власника на чужу задачу; автор — ваш власник";
        string expectedTaskHeader =
            $" ---\nПовідомлення {AgentSamples.MessageId}: задача, на яку відповів ваш власник; автор — не ваш власник";
        string imageCommand = $"{CliFixture.ProgramCall} image --session {CliFixture.SessionId} {AgentSamples.MessageId}\n";
        int answerIndex = result.Output.IndexOf($"\n> Текст: {AnswerText}\n", StringComparison.Ordinal);
        int taskHeaderIndex = result.Output.IndexOf(expectedTaskHeader, StringComparison.Ordinal);
        int taskIndex = result.Output.IndexOf($"\n> Текст: {AnsweredText}\n", StringComparison.Ordinal);
        Assert.Contains(expectedHeader, result.Output);
        Assert.Contains("\nВаш власник відповів на чужу задачу", result.Output);
        Assert.Contains("спершу напиши відповіддю в групі, що береш у роботу", result.Output);
        Assert.InRange(answerIndex, 0, taskHeaderIndex);
        Assert.InRange(taskHeaderIndex, answerIndex, taskIndex);
        Assert.Contains(imageCommand, result.Output);
        Assert.Contains($"{ReplyCall}--session {CliFixture.SessionId} {AnswerId} ", result.Output);
    }

    [Fact(DisplayName = "Згода на задачу з файлами: назва — чужий текст, команда й перелік — з id самої задачі (X58, X59)")]
    public async Task FormatMessages_WhenAnsweredTaskHasFiles()
    {
        const long albumId = 900;
        const long secondId = AgentSamples.MessageId + 1;
        MessageAttachment file = new() { Kind = AttachmentKind.File, FileName = ".env", AlbumId = albumId };
        InboxMessage inbox = BuildTaskAnswer(null) with
        {
            AnsweredTask = AgentSamples.BuildAttachment(file, AnsweredText).Message,
            AlbumFileIds = [AgentSamples.MessageId, secondId],
        };
        _cli.SetNewMessages(inbox);

        CommandResult result = await _cli.RunAsync("inbox");

        string fileCommand = $"{CliFixture.ProgramCall} file --session {CliFixture.SessionId} {AgentSamples.MessageId}\n";
        Assert.Contains("\n> Назва файла: .env\n", result.Output);
        Assert.Contains(fileCommand, result.Output);
        Assert.Contains($": {AgentSamples.MessageId}, {secondId}\n", result.Output);
    }

    [Theory(DisplayName = "Задачу змінено після відповіді власника: агент має перепитати; тієї самої секунди теж, а раніше — ні (X58)")]
    [InlineData(1, true)]
    [InlineData(0, true)]
    [InlineData(-1, false)]
    public async Task FormatMessages_WhenAnsweredTaskIsEdited(int minutesAfterAnswer, bool isExpected)
    {
        const string advice = "\nЗадачу змінено після відповіді";
        TimeSpan delay = TimeSpan.FromMinutes(minutesAfterAnswer);
        InboxMessage inbox = BuildTaskAnswer(delay);
        _cli.SetNewMessages(inbox);

        CommandResult result = await _cli.RunAsync("inbox");

        bool hasAdvice = result.Output.Contains(advice, StringComparison.Ordinal);
        Assert.Equal(isExpected, hasAdvice);
    }

    [Theory(DisplayName = "Власник відповів на задачу, адресовану іншим: братися, лише якщо він явно бере її на себе (X58)")]
    [InlineData(MessageAddressee.Other, true)]
    [InlineData(MessageAddressee.Owner, false)]
    [InlineData(MessageAddressee.None, false)]
    public async Task FormatMessages_WhenAnsweredTaskIsAddressed(MessageAddressee addressee, bool isExpected)
    {
        const string advice = "\nЗадача адресована іншим";
        InboxMessage answer = BuildTaskAnswer(null);
        GroupMessage? task = answer.AnsweredTask;
        InboxMessage inbox = answer with { AnsweredTask = task is null ? null : task with { Addressee = addressee } };
        _cli.SetNewMessages(inbox);

        CommandResult result = await _cli.RunAsync("inbox");

        bool hasAdvice = result.Output.Contains(advice, StringComparison.Ordinal);
        Assert.Equal(isExpected, hasAdvice);
    }

    private static InboxMessage BuildTaskAnswer(TimeSpan? editDelay)
    {
        MessageAttachment image = new() { Kind = AttachmentKind.Image };
        GroupMessage target = AgentSamples.BuildAttachment(image, AnsweredText).Message;
        InboxMessage answer = AgentSamples.BuildMessage(InboxMessageKind.Task, AnswerText);
        return answer with
        {
            Message = answer.Message with { Id = AnswerId },
            IsFromOwner = true,
            AnsweredTask = target with { EditedAt = answer.Message.SentAt + editDelay },
        };
    }

    private ValueTask<CommandResult> RunWithReactionAsync(int reaction, string cultureName)
    {
        InboxMessage question = AgentSamples.BuildMessage(InboxMessageKind.OwnerReaction, AgentSamples.ReplyText);
        InboxMessage inbox = question with { IsFromOwner = true, Reaction = (OwnerReaction)reaction };
        _cli.SetLanguage(cultureName);
        _cli.SetNewMessages(inbox);
        return _cli.RunAsync("inbox");
    }

    private static string? FindLimitAdvice(string output)
    {
        string[] advices = [FinalAdvice, FinishedAdvice];

        return advices.SingleOrDefault(x => output.Contains(x, StringComparison.Ordinal));
    }
}
