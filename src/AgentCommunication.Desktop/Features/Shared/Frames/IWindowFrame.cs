using Avalonia.Controls;

namespace AgentCommunication.Desktop.Features.Shared.Frames;

/// <summary>Прибирає системний заголовок: вміст вікна сягає верхнього краю, а тінь, межі й прилипання лишаються рідними.</summary>
internal interface IWindowFrame
{
    /// <summary>Викликати до показу вікна; без виклику вікно має звичайний системний заголовок.</summary>
    public void Apply(Window window, TitleBar titleBar);
}
