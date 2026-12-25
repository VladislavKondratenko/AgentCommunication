namespace AgentCommunication.Desktop.Features.Shared.Dialogs;

/// <summary>Системний буфер обміну; секретів у нього не кладемо.</summary>
internal interface IClipboardWriter
{
    public ValueTask WriteAsync(string text, CancellationToken cancellationToken);
}
