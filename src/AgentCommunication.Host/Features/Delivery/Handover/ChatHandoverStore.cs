using System.Text.Json;
using AgentCommunication.Host.Features.Delivery.Inbox;
using AgentCommunication.Telegram;
using Microsoft.Extensions.Logging;

namespace AgentCommunication.Host.Features.Delivery.Handover;

internal sealed class ChatHandoverStore : IChatHandoverStore
{
    // Оновлення триває до хвилини; старіший файл лишився від невдалого, і його чати вже могли закрити (X55).
    private static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);

    // Keychain на macOS може чекати на людину, а зупинка процесу — ні.
    private static readonly TimeSpan SaveLimit = TimeSpan.FromSeconds(3);

    private static readonly JsonSerializerOptions JsonOptions = new() { RespectNullableAnnotations = true };

    private readonly IChatHandoverFile _file;
    private readonly ILocalCipher _cipher;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<ChatHandoverStore> _logger;

    public ChatHandoverStore(
        IChatHandoverFile file, ILocalCipher cipher, TimeProvider timeProvider, ILogger<ChatHandoverStore> logger)
    {
        _file = file;
        _cipher = cipher;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async ValueTask SaveAsync(IReadOnlyList<ReachableChat> chats, CancellationToken cancellationToken)
    {
        // Пішов клієнт чи минув час — лише перестаємо чекати: розпочатий запис хай завершиться, доки процес зупиняється.
        Task saving = Task.Run(() => SaveObservedAsync(chats, CancellationToken.None).AsTask(), CancellationToken.None);
        try
        {
            await saving.WaitAsync(SaveLimit, _timeProvider, cancellationToken);
        }
        catch (Exception exception)
        {
            _logger.LogWarning("Зупинка більше не чекає на збереження чатів: {ExceptionType}", exception.GetType());
        }
    }

    public async ValueTask<IReadOnlyList<ReachableChat>> LoadOnceAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await LoadCoreAsync(cancellationToken);
        }
        catch (Exception exception)
        {
            _logger.LogWarning("Чати, збережені на час оновлення, не прийнято: {ExceptionType}", exception.GetType());
            return [];
        }
    }

    private async ValueTask SaveObservedAsync(IReadOnlyList<ReachableChat> chats, CancellationToken cancellationToken)
    {
        try
        {
            await SaveCoreAsync(chats, cancellationToken);
            _logger.LogInformation("Чати збережено на час оновлення: {ChatCount}", chats.Count);
        }
        catch (Exception exception)
        {
            // Лише тип: текст винятку може містити вміст файла (A10).
            _logger.LogWarning("Чати на час оновлення не збережено: {ExceptionType}", exception.GetType());
        }
    }

    private async ValueTask SaveCoreAsync(IReadOnlyList<ReachableChat> chats, CancellationToken cancellationToken)
    {
        if (chats.Count == 0)
        {
            // Інакше нова версія повернула б чати попереднього, невдалого оновлення.
            await _file.DeleteAsync(cancellationToken);
            return;
        }

        ChatHandover handover = new() { WrittenAt = _timeProvider.GetUtcNow(), Chats = chats };
        byte[] content = JsonSerializer.SerializeToUtf8Bytes(handover, JsonOptions);
        byte[] encoded = _cipher.Encode(content);
        await _file.WriteAsync(encoded, cancellationToken);
    }

    private async ValueTask<IReadOnlyList<ReachableChat>> LoadCoreAsync(CancellationToken cancellationToken)
    {
        byte[]? encoded = await _file.ReadOnceAsync(cancellationToken);
        if (encoded is null)
        {
            return [];
        }

        // Вік — лише після розшифрування: дозвіл на Keychain людина могла дати й за годину.
        ChatHandover handover = ReadHandover(encoded);
        if (IsFresh(handover) is false)
        {
            _logger.LogWarning("Чати, збережені на час оновлення, застаріли");
            return [];
        }

        _logger.LogInformation("Чати прочитано після оновлення: {ChatCount}", handover.Chats.Count);
        return handover.Chats;
    }

    private ChatHandover ReadHandover(byte[] encoded)
    {
        byte[] content = _cipher.Decode(encoded);
        ChatHandover? handover = JsonSerializer.Deserialize<ChatHandover>(content, JsonOptions);
        return handover is not null && handover.Chats.All(IsComplete) ? handover : throw new JsonException();
    }

    // Анотацій елементів переліку серіалізатор не перевіряє, тож null серед чатів можливий.
    private static bool IsComplete(ReachableChat? chat)
    {
        return chat is not null
            && string.IsNullOrWhiteSpace(chat.Chat.SessionId) is false
            && string.IsNullOrWhiteSpace(chat.Link.Address) is false
            && string.IsNullOrWhiteSpace(chat.Link.Token) is false;
    }

    private bool IsFresh(ChatHandover handover)
    {
        TimeSpan age = _timeProvider.GetUtcNow() - handover.WrittenAt;
        return age >= TimeSpan.Zero && age <= Lifetime;
    }
}
