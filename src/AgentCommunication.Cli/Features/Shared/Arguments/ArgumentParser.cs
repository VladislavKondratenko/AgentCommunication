using AgentCommunication.Cli.Resources;
using AgentCommunication.Domain.Errors;

namespace AgentCommunication.Cli.Features.Shared.Arguments;

internal sealed class ArgumentParser : IArgumentParser
{
    private const string OptionPrefix = "--";
    private const char InlineValueSeparator = '=';
    private const int MaximumInlineParts = 2;

    public ParsedArguments Parse(IReadOnlyList<string> arguments, ArgumentSchema schema)
    {
        Queue<string> remaining = new(arguments);
        Dictionary<string, List<string>> options = [];
        List<string> positionals = [];

        while (remaining.TryDequeue(out string? argument))
        {
            if (argument == OptionPrefix)
            {
                // Після «--» все позиційне: так текст відповіді може сам починатися з «--».
                positionals.AddRange(remaining);
                break;
            }

            if (IsOption(argument) is false)
            {
                positionals.Add(argument);
                continue;
            }

            OptionToken token = ReadToken(argument, schema);
            string? value = ReadValue(token, remaining);
            AppendOption(options, token.Definition, value);
        }

        ParsedArguments parsed = BuildArguments(options, positionals);
        ValidateCompleteness(parsed, schema);
        return parsed;
    }

    private static ParsedArguments BuildArguments(Dictionary<string, List<string>> options, List<string> positionals)
    {
        return new()
        {
            Options = options.ToDictionary(x => x.Key, x => (IReadOnlyList<string>)x.Value),
            Positionals = positionals,
        };
    }

    private static bool IsOption(string argument)
    {
        return argument.StartsWith(OptionPrefix, StringComparison.Ordinal);
    }

    private static OptionToken ReadToken(string argument, ArgumentSchema schema)
    {
        string[] parts = argument.Split(InlineValueSeparator, MaximumInlineParts);
        string name = parts[0];
        OptionDefinition? definition = schema.Options.SingleOrDefault(x => x.Name == name);

        return new()
        {
            Definition = definition ?? throw BuildException(Texts.OptionUnknown, name),
            InlineValue = parts.Length == MaximumInlineParts ? parts[1] : null,
        };
    }

    private static string? ReadValue(OptionToken token, Queue<string> remaining)
    {
        string name = token.Definition.Name;
        if (token.Definition.Kind is OptionKind.Flag)
        {
            return token.InlineValue is null ? null : throw BuildException(Texts.OptionFlagValue, name);
        }

        if (token.InlineValue is not null)
        {
            return token.InlineValue;
        }

        bool hasValue = remaining.TryPeek(out string? next) && IsOption(next) is false;

        return hasValue ? remaining.Dequeue() : throw BuildException(Texts.OptionValueMissing, name);
    }

    private static void AppendOption(
        Dictionary<string, List<string>> options, OptionDefinition definition, string? value)
    {
        bool isRepeated = options.TryGetValue(definition.Name, out List<string>? values);
        if (isRepeated && definition.Kind is not OptionKind.Repeatable)
        {
            throw BuildException(Texts.OptionRepeated, definition.Name);
        }

        values ??= [];
        if (value is not null)
        {
            values.Add(value);
        }

        options[definition.Name] = values;
    }

    private static void ValidateCompleteness(ParsedArguments parsed, ArgumentSchema schema)
    {
        OptionDefinition? missing = schema.Options.FirstOrDefault(x => x.IsRequired && parsed.HasOption(x.Name) is false);
        if (missing is not null)
        {
            throw BuildException(Texts.OptionMissing, missing.Name);
        }

        int givenCount = parsed.Positionals.Count;
        int expectedCount = schema.Positionals.Count;
        if (givenCount < expectedCount)
        {
            throw BuildException(Texts.PositionalMissing, schema.Positionals[givenCount]);
        }

        if (givenCount > expectedCount)
        {
            throw BuildException(Texts.PositionalExtra, parsed.Positionals[expectedCount]);
        }
    }

    private static DomainException BuildException(string template, string value)
    {
        string message = Texts.Format(template, value);

        return new(ErrorCode.InvalidInput, message);
    }
}
