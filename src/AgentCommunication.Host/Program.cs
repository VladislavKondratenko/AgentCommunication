using System.Globalization;
using AgentCommunication.Domain;
using AgentCommunication.Host.Features.Claims;
using AgentCommunication.Host.Features.Connection;
using AgentCommunication.Host.Features.Connection.Startup;
using AgentCommunication.Host.Features.Delivery;
using AgentCommunication.Host.Features.Images;
using AgentCommunication.Host.Features.Projects;
using AgentCommunication.Host.Features.Projects.Hooks;
using AgentCommunication.Host.Features.Projects.Skills;
using AgentCommunication.Host.Features.Projects.Storage;
using AgentCommunication.Protocol;
using AgentCommunication.Protocol.Channel;
using AgentCommunication.Protocol.Languages;
using AgentCommunication.Protocol.Skills;
using AgentCommunication.Telegram;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

string? overridePath = Environment.GetEnvironmentVariable(DataFolder.OverrideVariable);
string dataFolder = DataFolder.Resolve(overridePath);
DataFolder.Create(dataFolder);

// Типові джерела вимкнено: вони читали б appsettings.json з поточної теки й писали журнал у stdout.
HostApplicationBuilderSettings settings = new()
{
    DisableDefaults = true,
    ContentRootPath = AppContext.BaseDirectory,
};
HostApplicationBuilder builder = new(settings);

LogFile logFile = new(dataFolder);
FileLoggerProvider loggerProvider = new(logFile, TimeProvider.System);
builder.Logging.AddProvider(loggerProvider);
builder.Logging.SetMinimumLevel(LogLevel.Warning).AddFilter(nameof(AgentCommunication), LogLevel.Information);

builder.Services.Configure<TelegramOptions>(options => options.DataFolder = dataFolder);
builder.Services.Configure<ProjectStoreOptions>(options => options.DataFolder = dataFolder);
builder.Services.Configure<HookOptions>(options => options.ProgramPath = HookProgram.FindProgramPath());
builder.Services.Configure<SkillOptions>(options => options.SourcePath = SkillLocation.BuildPath(AppContext.BaseDirectory));
builder.Services.AddDomain().AddTelegram().AddProtocolServer();
builder.Services.AddProjects().AddConnection().AddClaims().AddImages().AddDelivery();

using IHost host = builder.Build();
ILanguagePreference language = host.Services.GetRequiredService<ILanguagePreference>();
CultureInfo.CurrentUICulture = language.Culture;
CultureInfo.DefaultThreadCurrentUICulture = language.Culture;

await HostRunner.RunAsync(host);
