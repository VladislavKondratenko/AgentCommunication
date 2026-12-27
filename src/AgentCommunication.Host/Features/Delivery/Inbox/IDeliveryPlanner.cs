using AgentCommunication.Host.Features.Claims;

namespace AgentCommunication.Host.Features.Delivery.Inbox;

/// <summary>Правила доставки: кому лист і чи не доставлено його раніше. Сам нічого не записує.</summary>
internal interface IDeliveryPlanner
{
    public DeliveryState RegisterChat(DeliveryState state, AgentChat chat);

    /// <summary>
    /// Новими листами стають лише повідомлення, новіші за позицію групи; перша поява групи лише задає позицію. Листи
    /// змінених і видалених повідомлень, яких ще не прочитали, оновлюються або зникають. Чужа задача, на яку власник уже
    /// відповів, окремим листом не лишається: її текст є в його відповіді (X58).
    /// </summary>
    public DeliveryState PlaceBatch(DeliveryState state, LetterBatch batch);

    /// <summary>
    /// Задачі власника без досяжного адресата дістаються досяжним чатам групи, по одній на чат; решта, зокрема чужі, яких
    /// не варто будити заради них, лишається в черзі: їх забере перший, хто звернеться. Групи з
    /// оркестратором не змінюються: там усі задачі — його. Без змін повертає той самий об'єкт.
    /// </summary>
    public DeliveryState AssignTasks(DeliveryState state);

    /// <summary>
    /// Листи чату; без оркестратора в групі — ще й задачі, адресата яких немає, він недосяжний або надто довго їх не читає.
    /// </summary>
    public IReadOnlyList<Letter> FindLetters(DeliveryState state, AgentChat chat);

    /// <summary>Листи, заради яких варто будити чат, з адресатами, чинними зараз (<see cref="LetterWakeRule"/>).</summary>
    public IReadOnlyList<Letter> FindWakingLetters(DeliveryState state);
}
