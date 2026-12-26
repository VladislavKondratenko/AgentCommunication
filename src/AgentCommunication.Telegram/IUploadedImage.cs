namespace AgentCommunication.Telegram;

/// <summary>
/// Зображення, байти якого вже в Telegram, а в групі їх ще немає. Вміст знає лише межа; діє, доки живе з'єднання, що
/// його передало.
/// </summary>
public interface IUploadedImage;
