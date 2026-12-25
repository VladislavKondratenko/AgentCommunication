namespace AgentCommunication.Cli.Features.Shared.ForeignText;

/// <summary>Прибирає символи, що керують терміналом або невидимі для людини; розриви рядків зводить до \n.</summary>
internal interface ITextSanitizer
{
    public string RemoveControlCharacters(string text);
}
