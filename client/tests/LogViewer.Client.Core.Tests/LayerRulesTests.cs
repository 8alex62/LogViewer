namespace LogViewer.Client.Core.Tests
{
    using LogViewer.Client.Core.ViewModels;

    public class LayerRulesTests
    {
        [Fact]
        public void ClientCoreDoesNotDependOnAvalonia()
        {
            var references = typeof(MainWindowViewModel).Assembly.GetReferencedAssemblies();

            references.ShouldNotContain(assembly => assembly.Name!.StartsWith("Avalonia", StringComparison.Ordinal));
        }
    }
}
