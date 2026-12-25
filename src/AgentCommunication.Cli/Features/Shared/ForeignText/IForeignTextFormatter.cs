namespace AgentCommunication.Cli.Features.Shared.ForeignText;

/// <summary>Відокремлює чужий текст від тексту утиліти так, що зсередини межу блока не підробити (A5).</summary>
internal interface IForeignTextFormatter
{
    public string FormatBlock(IReadOnlyList<ForeignField> fields);
}
