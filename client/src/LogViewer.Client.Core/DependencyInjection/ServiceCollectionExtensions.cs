namespace LogViewer.Client.Core.DependencyInjection
{
    using LogViewer.Client.Core.ViewModels;
    using Microsoft.Extensions.DependencyInjection;

    public static class ServiceCollectionExtensions
    {
        /// <summary>Registers the view models. The caller registers the services they receive, real or mocked.</summary>
        public static IServiceCollection AddViewModels(this IServiceCollection services) =>
            services
                .AddTransient<MainWindowViewModel>()
                .AddTransient<LogFileViewModel>();
    }
}
