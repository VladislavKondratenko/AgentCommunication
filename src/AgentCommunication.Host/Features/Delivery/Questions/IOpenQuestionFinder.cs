namespace AgentCommunication.Host.Features.Delivery.Questions;

/// <summary>Запитання, на які ще чекають реакції власника (X63). Лише з пам'яті, без звернень до Telegram.</summary>
internal interface IOpenQuestionFinder
{
    /// <summary>
    /// Без з'єднання — порожньо. Немає серед них і старших за три доби, видалених із групи та надісланих з іншого акаунта.
    /// </summary>
    public IReadOnlyList<OpenQuestion> FindQuestions();
}
