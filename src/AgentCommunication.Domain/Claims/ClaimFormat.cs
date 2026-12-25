namespace AgentCommunication.Domain.Claims;

/// <summary>Слова й розділювачі формату X7: одне джерело для складання й розбору.</summary>
internal static class ClaimFormat
{
    public const string SummaryLabel = "Беру";
    public const string ContextLabel = "Контекст";
    public const string ZoneLabel = "Зона";
    public const string BranchLabel = "Гілка";
    public const string ContractsLabel = "Контракти";
    public const string DecisionsLabel = "Рішення";
    public const string RoadmapLabel = "ROADMAP";
    public const string DoneText = "Готово";
    public const string WithdrawnText = "Знято";

    // Емоджі — лише вигляд: розбір пропускає їх навколо назви поля й закриття (X40).
    public const string ContextEmoji = "💡";
    public const string ZoneEmoji = "📂";
    public const string BranchEmoji = "🌿";
    public const string ContractsEmoji = "🔌";
    public const string DecisionsEmoji = "📌";
    public const string RoadmapEmoji = "🎯";
    public const string DoneEmoji = "✅";
    public const string WithdrawnEmoji = "🚫";

    public const char LabelSeparator = ':';
    public const char ItemSeparator = ',';
}
