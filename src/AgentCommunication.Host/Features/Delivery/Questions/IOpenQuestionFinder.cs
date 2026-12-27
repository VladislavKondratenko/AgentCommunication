namespace AgentCommunication.Host.Features.Delivery.Questions;

/// <summary>Запитання, на які ще чекають реакції власника (X63). Лише з пам'яті, без звернень до Telegram.</summary>
internal interface IOpenQuestionFinder
{
    /// <summary>
    /// Без з'єднання — порожньо. Немає серед них видалених із групи, надісланих з іншого акаунта й тих, на які
    /// власник уже відповів словами. Старше за три доби є, доки його реакцій не прочитано востаннє: комп'ютер міг бути вимкнений.
    /// </summary>
    public IReadOnlyList<OpenQuestion> FindQuestions();
}
