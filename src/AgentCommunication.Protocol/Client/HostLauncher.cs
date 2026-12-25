using System.ComponentModel;
using System.Diagnostics;
using AgentCommunication.Domain.Errors;
using AgentCommunication.Protocol.Agents;
using AgentCommunication.Protocol.Channel;
using AgentCommunication.Protocol.Resources;
using AgentCommunication.Protocol.Updates;

namespace AgentCommunication.Protocol.Client;

internal sealed class HostLauncher : IHostLauncher
{
    private const string UnixShell = "/bin/sh";
    // set -m дає Host власну групу процесів: інакше він загине разом із хуком, коли Claude Code завершить групу хука.
    // Шлях іде окремим аргументом, а не в тексті скрипту: оболонка його не розбирає.
    private const string UnixLaunchScript = """exec 2>/dev/null; set -m; nohup "$0" </dev/null >/dev/null 2>&1 &""";

    private readonly ChannelOptions _options;
    private readonly IUpdateMark _updateMark;

    public HostLauncher(ChannelOptions options, IUpdateMark updateMark)
    {
        _options = options;
        _updateMark = updateMark;
    }

    public void Launch()
    {
        if (_updateMark.IsActive)
        {
            throw new DomainException(ErrorCode.HostUnavailable, Texts.HostUpdating);
        }

        if (File.Exists(_options.HostPath) is false)
        {
            throw new DomainException(ErrorCode.HostUnavailable, Texts.FormatHostFileMissing(_options.HostPath));
        }

        // Фоновий процес успадкував би токен каналу того чату, що його підняв, і тримав би його весь час (A10).
        Environment.SetEnvironmentVariable(SessionLink.TokenVariable, null);
        ProcessStartInfo startInfo = OperatingSystem.IsWindows() ? BuildWindowsStartInfo() : BuildUnixStartInfo();
        try
        {
            using Process? process = Process.Start(startInfo);
        }
        catch (Win32Exception exception)
        {
            string message = Texts.FormatHostStartFailed(exception.NativeErrorCode);
            throw new DomainException(ErrorCode.HostUnavailable, message);
        }
    }

    // UseShellExecute: без нього .NET передає Host успадковані дескриптори, і хук чекав би закриття stdout, поки Host живе.
    private ProcessStartInfo BuildWindowsStartInfo()
    {
        return new ProcessStartInfo
        {
            FileName = _options.HostPath,
            WorkingDirectory = Path.GetDirectoryName(_options.HostPath),
            UseShellExecute = true,
            WindowStyle = ProcessWindowStyle.Hidden,
        };
    }

    private ProcessStartInfo BuildUnixStartInfo()
    {
        return new ProcessStartInfo
        {
            FileName = UnixShell,
            WorkingDirectory = Path.GetDirectoryName(_options.HostPath),
            UseShellExecute = false,
            ArgumentList = { "-c", UnixLaunchScript, _options.HostPath },
        };
    }
}
