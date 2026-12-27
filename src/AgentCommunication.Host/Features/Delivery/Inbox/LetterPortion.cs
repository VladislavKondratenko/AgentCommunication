using AgentCommunication.Domain.Messages;
using AgentCommunication.Protocol.Agents;

namespace AgentCommunication.Host.Features.Delivery.Inbox;

/// <summary>Скільки непрочитаного віддати за один раз.</summary>
internal static class LetterPortion
{
    // Вивід хука понад 10 000 символів Claude Code ховає у файл, а листи вже забрано. Половина — запас на решту виводу.
    private const int MaximumLength = 5000;

    // Заголовок, поради й готова команда відповіді, які додає до кожного листа Cli.
    private const int WrapperLength = 500;

    /// <summary>
    /// Найважливіші листи, що вміщуються разом, у тому ж порядку, що й на вході; щонайменше один. Листи про одне
    /// повідомлення не розділяються: чат побачить їх як один.
    /// </summary>
    public static IReadOnlyList<Letter> SelectNext(IReadOnlyList<Letter> letters)
    {
        IEnumerable<IGrouping<long, Letter>> messages = letters
            .GroupBy(x => x.Content.Message.Id)
            .OrderBy(message => message.Min(x => GetPriority(x.Content.Kind)))
            .ThenBy(x => x.Key);

        HashSet<long> selectedIds = [];
        int length = 0;
        foreach (IGrouping<long, Letter> message in messages)
        {
            InboxMessage content = message.First().Content;
            length += ComputeLength(content);
            if (selectedIds.Count > 0 && length > MaximumLength)
            {
                break;
            }

            selectedIds.Add(message.Key);
        }

        return [.. letters.Where(x => selectedIds.Contains(x.Content.Message.Id))];
    }

    // Задача, на яку відповів власник, іде у виводі другим блоком зі своїм заголовком і порадами (X58).
    private static int ComputeLength(InboxMessage content)
    {
        int length = ComputeLength(content.Message);
        return content.AnsweredTask is GroupMessage task ? length + ComputeLength(task) : length;
    }

    private static int ComputeLength(GroupMessage message)
    {
        int transcriptLength = message.Attachment?.Transcript?.Length ?? 0;
        return message.Text.Length + transcriptLength + WrapperLength;
    }

    private static LetterPriority GetPriority(InboxMessageKind kind)
    {
        return kind switch
        {
            InboxMessageKind.Task => LetterPriority.Task,
            InboxMessageKind.PersonMessage => LetterPriority.PersonMessage,
            InboxMessageKind.ClaimNews => LetterPriority.ClaimNews,
            _ => LetterPriority.Dialog,
        };
    }
}
