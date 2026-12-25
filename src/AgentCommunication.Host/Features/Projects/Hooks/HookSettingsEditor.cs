using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;

namespace AgentCommunication.Host.Features.Projects.Hooks;

internal sealed class HookSettingsEditor : IHookSettingsEditor
{
    private const string HooksKey = "hooks";
    private const string MatcherKey = "matcher";
    private const string TypeKey = "type";
    private const string CommandKey = "command";
    private const string ArgumentsKey = "args";
    private const string TimeoutKey = "timeout";
    private const string CommandType = "command";
    // Команда хука сама обмежує себе 15 секундами; без timeout Claude Code чекав би до 10 хвилин.
    private const int TimeoutSeconds = 30;

    private readonly string _programPath;

    public HookSettingsEditor(IOptions<HookOptions> options)
    {
        _programPath = options.Value.ProgramPath;
    }

    public bool HasCurrentHooks(JsonObject settings)
    {
        return HookCatalog.Definitions.All(definition => HasCurrentHook(settings, definition));
    }

    public bool HasLatestHooks(JsonObject settings)
    {
        JsonObject latest = [];
        AddHooks(latest);

        return DescribeOwnHooks(settings).SequenceEqual(DescribeOwnHooks(latest));
    }

    public bool HasOwnHooks(JsonObject settings)
    {
        return ListPrograms(settings).Count > 0;
    }

    public IReadOnlyList<string> ListPrograms(JsonObject settings)
    {
        IEnumerable<JsonObject> handlers = ListEvents(settings).SelectMany(x => ListGroups(x.Value)).SelectMany(ListHandlers);

        return [.. handlers.Where(IsOwn).Select(x => FindText(x[CommandKey])).OfType<string>().Distinct()];
    }

    public void AddHooks(JsonObject settings)
    {
        if (settings[HooksKey] is not JsonObject hooks)
        {
            hooks = [];
            settings[HooksKey] = hooks;
        }

        foreach (HookDefinition definition in HookCatalog.Definitions)
        {
            JsonObject group = BuildGroup(definition);
            AddGroup(hooks, definition.EventName, group);
        }
    }

    public void RemoveHooks(JsonObject settings)
    {
        if (settings[HooksKey] is not JsonObject hooks || HasOwnHooks(settings) is false)
        {
            return;
        }

        foreach ((string eventName, JsonArray groups) in ListEvents(settings))
        {
            bool isChanged = RemoveOwnHandlers(groups);
            if (isChanged && groups.Count == 0)
            {
                hooks.Remove(eventName);
            }
        }

        if (hooks.Count == 0)
        {
            settings.Remove(HooksKey);
        }
    }

    private static void AddGroup(JsonObject hooks, string eventName, JsonObject group)
    {
        if (hooks[eventName] is JsonArray groups)
        {
            groups.Add(group);
            return;
        }

        JsonArray created = [group];
        hooks[eventName] = created;
    }

    private static bool RemoveOwnHandlers(JsonArray groups)
    {
        bool isChanged = false;
        foreach (JsonObject group in ListGroups(groups))
        {
            JsonObject[] own = [.. ListHandlers(group).Where(IsOwn)];
            foreach (JsonObject handler in own)
            {
                handler.Parent?.AsArray().Remove(handler);
            }

            isChanged |= own.Length > 0;
            // У групі міг лишитися чужий хук: людина має право дописати свій поруч із нашим.
            if (own.Length > 0 && group[HooksKey] is JsonArray { Count: 0 })
            {
                groups.Remove(group);
            }
        }

        return isChanged;
    }

    private JsonObject BuildGroup(HookDefinition definition)
    {
        JsonObject group = [];
        if (definition.Matcher is not null)
        {
            group[MatcherKey] = definition.Matcher;
        }

        JsonArray handlers = [BuildHandler(definition)];
        group[HooksKey] = handlers;
        return group;
    }

    // Exec-форма (args): Claude Code запускає програму без оболонки, тож пробіли в шляху не потребують лапок.
    private JsonObject BuildHandler(HookDefinition definition)
    {
        JsonArray arguments = [HookCatalog.CommandGroup, definition.CommandName];
        return new()
        {
            [TypeKey] = CommandType,
            [CommandKey] = _programPath,
            [ArgumentsKey] = arguments,
            [TimeoutKey] = TimeoutSeconds,
        };
    }

    private bool HasCurrentHook(JsonObject settings, HookDefinition definition)
    {
        JsonObject expected = BuildHandler(definition);
        return ListEvents(settings)
            .Where(x => x.Key == definition.EventName)
            .SelectMany(x => ListGroups(x.Value))
            .SelectMany(ListHandlers)
            .Any(handler => IsSameCall(handler, expected));
    }

    private static bool IsSameCall(JsonObject handler, JsonObject expected)
    {
        return JsonNode.DeepEquals(handler[CommandKey], expected[CommandKey])
            && JsonNode.DeepEquals(handler[ArgumentsKey], expected[ArgumentsKey]);
    }

    private static bool IsOwn(JsonObject handler)
    {
        string? program = FindText(handler[CommandKey]);
        string? group = handler[ArgumentsKey] is JsonArray { Count: > 0 } arguments ? FindText(arguments[0]) : null;
        return program is not null && HookProgram.IsProgram(program) && group == HookCatalog.CommandGroup;
    }

    private static IEnumerable<string> DescribeOwnHooks(JsonObject settings)
    {
        IEnumerable<string> descriptions =
            from settingsEvent in ListEvents(settings)
            from eventGroup in ListGroups(settingsEvent.Value)
            from handler in ListHandlers(eventGroup).Where(IsOwn)
            select $"{settingsEvent.Key} {FindText(eventGroup[MatcherKey])} {handler.ToJsonString()}";

        return descriptions.Order(StringComparer.Ordinal);
    }

    private static string? FindText(JsonNode? node)
    {
        return node is JsonValue value && value.TryGetValue(out string? text) ? text : null;
    }

    private static Dictionary<string, JsonArray> ListEvents(JsonObject settings)
    {
        JsonObject hooks = settings[HooksKey] as JsonObject ?? [];

        return hooks.Where(x => x.Value is JsonArray).ToDictionary(x => x.Key, x => x.Value as JsonArray ?? []);
    }

    // Копії списків: під час обходу з самих масивів вилучаються записи.
    private static IReadOnlyList<JsonObject> ListGroups(JsonArray groups)
    {
        return [.. groups.OfType<JsonObject>()];
    }

    private static IReadOnlyList<JsonObject> ListHandlers(JsonObject group)
    {
        return group[HooksKey] is JsonArray handlers ? [.. handlers.OfType<JsonObject>()] : [];
    }
}
