using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AgentCommunication.Protocol.Channel;

internal static class ChannelJson
{
    public static JsonSerializerOptions Options { get; } = BuildOptions();

    private static JsonSerializerOptions BuildOptions()
    {
        JsonSerializerOptions options = new()
        {
            // Дані не потрапляють у HTML, а екранована кирилиця втричі довша.
            Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
            RespectNullableAnnotations = true,
        };
        JsonStringEnumConverter enumNames = new(namingPolicy: null, allowIntegerValues: false);
        options.Converters.Add(enumNames);

        return options;
    }
}
