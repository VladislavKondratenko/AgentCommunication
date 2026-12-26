namespace AgentCommunication.Telegram.Gateway;

/// <summary>Чому звернення до Telegram не вдалося; від цього залежить, чи повторювати.</summary>
internal enum GatewayFailure
{
    None = 0,
    /// <summary>Немає зв'язку або відповіді: чи виконано запит, невідомо.</summary>
    Unavailable = 1,
    /// <summary>Telegram завершив сеанс: збережена сесія більше не діє.</summary>
    Revoked = 2,
    /// <summary>Telegram просить зачекати; запит не виконано.</summary>
    Flood = 3,
    /// <summary>Номер телефону не підходить: людина може ввести інший.</summary>
    InvalidPhone = 4,
    /// <summary>Остаточна відмова; запит не виконано.</summary>
    Rejected = 5,
    NotSupergroup = 6,
    /// <summary>Збій диска чи сховища ключів на цьому комп'ютері; Telegram тут ні до чого.</summary>
    Storage = 7,
    /// <summary>Просять те, чого в повідомленні немає або чого межа не пропускає; повтор не допоможе.</summary>
    InvalidRequest = 8,
}
