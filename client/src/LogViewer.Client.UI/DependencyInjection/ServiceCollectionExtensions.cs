namespace LogViewer.Client.UI.DependencyInjection
{
    using LogViewer.Client.Core.Services;
    using LogViewer.Client.UI.Services;
    using Microsoft.Extensions.DependencyInjection;

    public static class ServiceCollectionExtensions
    {
        /// <summary>Registers the services that need a window.</summary>
        public static IServiceCollection AddWindowServices(this IServiceCollection services) =>
            services.AddSingleton<IFilePicker, StorageFilePicker>();
    }
}
