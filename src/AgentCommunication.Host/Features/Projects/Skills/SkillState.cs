namespace AgentCommunication.Host.Features.Projects.Skills;

/// <summary>Чий файл лежить на місці скіла. None — файлу немає.</summary>
internal enum SkillState
{
    None = 0,

    /// <summary>Поставила утиліта, після того ніхто не змінював.</summary>
    Intact = 1,

    /// <summary>Поставила утиліта, а людина дописала своє.</summary>
    Edited = 2,

    /// <summary>Утиліта цього файлу не ставила.</summary>
    Foreign = 3,
}
