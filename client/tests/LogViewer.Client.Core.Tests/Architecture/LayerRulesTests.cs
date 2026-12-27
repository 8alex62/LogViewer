namespace LogViewer.Client.Core.Tests.Architecture
{
    using System.Reflection;
    using LogViewer.Client.Core.ViewModels;

    public class LayerRulesTests
    {
        [Fact]
        public void ClientCoreDoesNotDependOnAvalonia()
        {
            AssemblyName[] references = typeof(MainWindowViewModel).Assembly.GetReferencedAssemblies();

            references.ShouldNotContain(assembly => assembly.Name!.StartsWith("Avalonia", StringComparison.Ordinal));
        }
    }
}
