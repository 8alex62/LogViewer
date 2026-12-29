namespace LogViewer.Client.Infrastructure.DependencyInjection
{
    using LogViewer.Client.Core.Services;
    using LogViewer.Client.Infrastructure.Services;
    using Microsoft.Extensions.DependencyInjection;

    public static class ServiceCollectionExtensions
    {
        /// <summary>Registers the gRPC client of the Core. The caller registers its <see cref="ICoreEndpoint"/>.</summary>
        public static IServiceCollection AddGrpcServices(this IServiceCollection services) =>
            services.AddSingleton<ILogService, GrpcLogService>();
    }
}
