namespace AgentCommunication.Host.Features.Delivery.Questions;

/// <summary>Один прохід по відкритих запитаннях усіх груп (X63).</summary>
internal interface IQuestionPoller
{
    /// <summary>
    /// Немає запитань чи з'єднання — жодного звернення до Telegram. Збій групи журналюється тут і решті груп не заважає.
    /// </summary>
    public ValueTask CheckQuestionsAsync(CancellationToken cancellationToken);
}
