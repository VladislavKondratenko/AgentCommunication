using AgentCommunication.Host.Features.Images.Download;
using AgentCommunication.Host.Features.Images.Send;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace AgentCommunication.Host.Features.Images;

internal static class Registrations
{
    public static IServiceCollection AddImages(this IServiceCollection services)
    {
        services.TryAddSingleton(TimeProvider.System);
        services.AddSingleton<IAttachmentFolder, AttachmentFolder>();
        services.AddSingleton<IAttachmentDownloader, AttachmentDownloader>();
        services.AddSingleton<IImageFileReader, ImageFileReader>();
        services.AddSingleton<IOutgoingImageBuilder, OutgoingImageBuilder>();
        services.AddSingleton<ICaptionBuilder, CaptionBuilder>();
        services.AddSingleton<IImageSender, ImageSender>();
        services.AddHostedService<AttachmentCleanupWorker>();

        return services;
    }
}
