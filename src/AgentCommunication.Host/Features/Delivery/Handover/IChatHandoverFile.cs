namespace AgentCommunication.Host.Features.Delivery.Handover;

/// <summary>Одноразовий файл із чатами на час оновлення (X55); приймає лише вже зашифрований вміст.</summary>
internal interface IChatHandoverFile
{
    public ValueTask WriteAsync(byte[] encoded, CancellationToken cancellationToken);

    /// <summary>
    /// Читає вміст і одразу стирає файл разом із залишком перерваного запису. Немає файла — null; не вдалося прочитати чи
    /// стерти — виняток, тож вміст, який лишився на диску, не використати. Скасування стирання не перериває.
    /// </summary>
    public ValueTask<byte[]?> ReadOnceAsync(CancellationToken cancellationToken);

    /// <summary>Стирає файл разом із залишком перерваного запису; не вдалося — виняток.</summary>
    public ValueTask DeleteAsync(CancellationToken cancellationToken);
}
