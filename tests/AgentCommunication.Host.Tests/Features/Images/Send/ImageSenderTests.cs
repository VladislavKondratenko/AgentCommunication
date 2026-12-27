using System.Text;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Domain.Messages;
using AgentCommunication.Host.Resources;
using AgentCommunication.Host.Tests.Features.Claims.Mocks;
using AgentCommunication.Host.Tests.Features.Images.Formats.Mocks;
using AgentCommunication.Host.Tests.Features.Images.Mocks;
using AgentCommunication.Host.Tests.Features.Projects.Mocks;
using AgentCommunication.Protocol.Agents;
using AgentCommunication.Telegram;
using Xunit;

namespace AgentCommunication.Host.Tests.Features.Images.Send;

public sealed class ImageSenderTests : IAsyncLifetime
{
    private const string Chat = "chat-1";
    private const string Caption = "Макет вікна";
    private const string FileName = "my secret plan.png";

    private static readonly TimeSpan WaitLimit = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan CheckPause = TimeSpan.FromMilliseconds(10);

    private readonly HostSandbox _sandbox = new();
    private readonly TemporaryFolder _folder = new();
    private readonly CancellationToken _token = CancellationToken.None;

    public async Task InitializeAsync()
    {
        await _sandbox.ReadMissedAsync(_token);
    }

    public Task DisposeAsync()
    {
        _sandbox.Dispose();
        _folder.Dispose();
        return Task.CompletedTask;
    }

    [Fact(DisplayName = "Зображення йде в групу з підписом, але без назви файла людини")]
    public async Task Send_WhenFileIsImage()
    {
        string path = WritePng();

        await SendAsync(path, "**Макет** вікна");

        OutgoingMessage sent = Assert.Single(_sandbox.Group.Outgoing);
        Assert.Equal(Caption, sent.Text);
        Assert.Single(sent.Spans);
        Assert.Null(sent.ReplyToId);
        Assert.NotNull(sent.Image);
        OutgoingImage uploaded = Assert.Single(_sandbox.Group.UploadedImages);
        Assert.Equal("image.png", uploaded.FileName);
    }

    [Fact(DisplayName = "Відповідь на зображення отримує чат, що його надіслав")]
    public async Task Reply_WhenItIsToImage()
    {
        List<GroupMessage> published = [];
        _sandbox.Group.AfterPublished = published.Add;
        await SendAsync(WritePng(), Caption);
        GroupMessage reply = _sandbox.Group.AddReply(FakeGroup.ColleagueId, "Гарно", published[0].Id);

        await _sandbox.PublishAsync(reply, _token);
        IReadOnlyList<InboxMessage> received = await _sandbox.ReadAsync(Chat, _token);

        InboxMessage message = Assert.Single(received);
        Assert.Equal(InboxMessageKind.ReplyToMessage, message.Kind);
    }

    [Fact(DisplayName = "Зображення у відповідь рахується в межу п'яти відповідей у темі")]
    public async Task Send_WhenDialogIsFinished()
    {
        GroupMessage target = _sandbox.Group.AddMessage(FakeGroup.ColleagueId, $"{AgentMark.Value} Питання");
        await _sandbox.PublishAsync(target, _token);
        SendImageRequest request = BuildRequest(WritePng(), Caption) with { ReplyToId = target.Id };
        for (int count = 0; count < DialogLimits.MaximumReplies; count++)
        {
            await _sandbox.Agents.SendImageAsync(request, _token);
        }

        DomainException exception = await Assert.ThrowsAsync<DomainException>(
            () => _sandbox.Agents.SendImageAsync(request, _token).AsTask());

        Assert.Equal(ErrorCode.DialogFinished, exception.Code);
        Assert.Equal(DialogLimits.MaximumReplies, _sandbox.Group.SentCount);
        Assert.Equal(DialogLimits.MaximumReplies, _sandbox.Group.UploadedImages.Count);
        Assert.All(_sandbox.Group.Outgoing, x => Assert.Equal(target.Id, x.ReplyToId));
    }

    [Fact(DisplayName = "Поки передається зображення, відповіді й доставка тієї самої групи не чекають")]
    public async Task Send_WhenUploadIsSlow()
    {
        TaskCompletionSource gate = new();
        _sandbox.Group.UploadGate = gate.Task;
        GroupMessage question = _sandbox.Group.AddMessage(FakeGroup.ColleagueId, $"{AgentMark.Value} Питання");
        AgentSession session = HostSandbox.BuildSession(Chat);
        ReplyRequest reply = new() { Session = session, MessageId = question.Id, Text = "Відповідь" };

        Task sending = SendAsync(WritePng(), Caption).AsTask();
        await WaitForUploadAsync();
        await _sandbox.Agents.SendReplyAsync(reply, _token).AsTask().WaitAsync(WaitLimit);
        GroupMessage answer = _sandbox.Group.AddReply(FakeGroup.ColleagueId, "Дякую", _sandbox.Group.LastSentId);
        await _sandbox.PublishAsync(answer, _token).AsTask().WaitAsync(WaitLimit);
        IReadOnlyList<InboxMessage> received = await _sandbox.ReadAsync(Chat, _token);
        bool isStillUploading = sending.IsCompleted is false;
        gate.SetResult();
        await sending;

        IEnumerable<string> texts = _sandbox.Group.Outgoing.Select(x => x.Text);
        Assert.True(isStillUploading);
        Assert.Contains(received, x => x.Message.Id == answer.Id);
        Assert.Equal(["Відповідь", Caption], texts);
    }

    [Fact(DisplayName = "Межу відповідей вичерпано, поки передавалося зображення: воно не надсилається")]
    public async Task Send_WhenDialogFinishesDuringUpload()
    {
        TaskCompletionSource gate = new();
        _sandbox.Group.UploadGate = gate.Task;
        GroupMessage target = _sandbox.Group.AddMessage(FakeGroup.ColleagueId, $"{AgentMark.Value} Питання");
        await _sandbox.PublishAsync(target, _token);
        SendImageRequest request = BuildRequest(WritePng(), Caption) with { ReplyToId = target.Id };
        ReplyRequest reply = new() { Session = request.Session, MessageId = target.Id, Text = "Відповідь" };

        Task sending = _sandbox.Agents.SendImageAsync(request, _token).AsTask();
        await WaitForUploadAsync();
        for (int count = 0; count < DialogLimits.MaximumReplies; count++)
        {
            await _sandbox.Agents.SendReplyAsync(reply, _token).AsTask().WaitAsync(WaitLimit);
        }

        gate.SetResult();
        DomainException exception = await Assert.ThrowsAsync<DomainException>(() => sending);

        Assert.Equal(ErrorCode.DialogFinished, exception.Code);
        Assert.Equal(DialogLimits.MaximumReplies, _sandbox.Group.SentCount);
    }

    [Fact(DisplayName = "Файл .env, перейменований на .png, не надсилається, а помилка не показує його вмісту")]
    public async Task Send_WhenFileIsSecret()
    {
        const string secret = "API_HASH=0123456789";
        string path = _folder.WriteFile(FileName, secret);

        DomainException exception = await SendFailingAsync(path, Caption);

        Assert.Equal(Texts.Images_NotImage, exception.Message);
    }

    [Fact(DisplayName = "Порожній файл, відсутній файл, тека й відносний шлях — відмова з причиною")]
    public async Task Send_WhenPathIsWrong()
    {
        string emptyPath = _folder.WriteFile(FileName, string.Empty);
        string missingPath = Path.Combine(_folder.Path, "missing.png");

        DomainException empty = await SendFailingAsync(emptyPath, Caption);
        DomainException missing = await SendFailingAsync(missingPath, Caption);
        DomainException folder = await SendFailingAsync(_folder.Path, Caption);
        DomainException relative = await SendFailingAsync(FileName, Caption);

        string expectedMissing = Texts.Format(Texts.Images_FileNotFound, missingPath);
        string expectedFolder = Texts.Format(Texts.Images_FileNotFound, _folder.Path);
        string expectedRelative = Texts.Format(Texts.Images_PathNotFull, FileName);
        Assert.Equal(Texts.Images_NotImage, empty.Message);
        Assert.Equal(expectedMissing, missing.Message);
        Assert.Equal(expectedFolder, folder.Message);
        Assert.Equal(expectedRelative, relative.Message);
    }

    [Theory(DisplayName = "Файл понад 20 МБ — відмова, рівно 20 МБ — ні")]
    [InlineData(0, true)]
    [InlineData(1, false)]
    public async Task Send_WhenFileIsLarge(int excess, bool isSent)
    {
        const int maximumMegabytes = 20;
        string path = WritePng();
        await using (FileStream stream = new(path, FileMode.Open))
        {
            stream.SetLength(AttachmentLimits.MaximumBytes + excess);
        }

        Exception? exception = await Record.ExceptionAsync(() => SendAsync(path, Caption).AsTask());

        string? expected = isSent ? null : Texts.Format(Texts.Images_FileTooLarge, maximumMegabytes);
        Assert.Equal(expected, exception?.Message);
    }

    [Theory(DisplayName = "Порожній підпис, навіть із самою позначкою агента, — відмова")]
    [InlineData("")]
    [InlineData(" \n ")]
    [InlineData("🤖 ")]
    public async Task Send_WhenCaptionIsEmpty(string caption)
    {
        DomainException exception = await SendFailingAsync(WritePng(), caption);

        Assert.Equal(Texts.Images_CaptionEmpty, exception.Message);
    }

    [Theory(DisplayName = "Підпис, схожий на задачу, — відмова, хоч би як його виділено")]
    [InlineData("#task Полагодити вхід")]
    [InlineData("**#задача** Полагодити вхід")]
    [InlineData("🤖 #задача: Полагодити вхід")]
    public async Task Send_WhenCaptionIsTask(string caption)
    {
        DomainException exception = await SendFailingAsync(WritePng(), caption);

        Assert.Equal(Texts.Images_CaptionIsTask, exception.Message);
    }

    [Fact(DisplayName = "Підпис, який група прочитала б як закриття чи заявку, — відмова, як і для відповіді")]
    public async Task Send_WhenCaptionIsClaimOrClosing()
    {
        const string claim = "Беру: вхід\nЗона: src/Login";

        DomainException closingException = await SendFailingAsync(WritePng(), "**Готово**");
        DomainException claimException = await SendFailingAsync(WritePng(), claim);

        Assert.Equal(Texts.Claims_ReplyIsClosing, closingException.Message);
        Assert.Equal(Texts.Claims_ReplyIsClaim, claimException.Message);
    }

    [Fact(DisplayName = "Геолокація з JPEG у групу не потрапляє")]
    public async Task Send_WhenJpegHasLocation()
    {
        const byte rotation = 6;
        byte[] exif = ImageExample.BuildExif(rotation);
        string path = Path.Combine(_folder.Path, "photo.jpg");
        await File.WriteAllBytesAsync(path, ImageExample.BuildJpeg(ImageExample.SmallSide, exif), _token);

        await SendAsync(path, Caption);

        ReadOnlyMemory<byte> content = _sandbox.Group.UploadedImages[0].Content;
        string text = Encoding.Latin1.GetString(content.Span);
        Assert.NotEmpty(text);
        Assert.DoesNotContain(ImageExample.Location, text, StringComparison.Ordinal);
    }

    private static SendImageRequest BuildRequest(string path, string caption)
    {
        return new() { Session = HostSandbox.BuildSession(Chat), FilePath = path, Caption = caption };
    }

    private string WritePng()
    {
        string path = Path.Combine(_folder.Path, FileName);
        byte[] content = PngExample.BuildPng(ImageExample.SmallSide, ImageExample.SmallSide);
        File.WriteAllBytes(path, content);
        return path;
    }

    private async Task WaitForUploadAsync()
    {
        using CancellationTokenSource limit = new(WaitLimit);
        while (_sandbox.Group.UploadedImages.Count == 0)
        {
            await Task.Delay(CheckPause, limit.Token);
        }
    }

    private ValueTask SendAsync(string path, string caption)
    {
        SendImageRequest request = BuildRequest(path, caption);
        return _sandbox.Agents.SendImageAsync(request, _token);
    }

    private async ValueTask<DomainException> SendFailingAsync(string path, string caption)
    {
        DomainException exception = await Assert.ThrowsAsync<DomainException>(() => SendAsync(path, caption).AsTask());
        Assert.Equal(ErrorCode.InvalidInput, exception.Code);
        Assert.Equal(0, _sandbox.Group.SentCount);
        return exception;
    }
}
