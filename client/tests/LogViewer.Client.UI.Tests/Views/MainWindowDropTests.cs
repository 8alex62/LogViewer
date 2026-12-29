namespace LogViewer.Client.UI.Tests.Views
{
    using Avalonia;
    using Avalonia.Controls;
    using Avalonia.Headless;
    using Avalonia.Headless.XUnit;
    using Avalonia.Input;
    using Avalonia.Input.Raw;
    using Avalonia.Platform.Storage;
    using Avalonia.Threading;
    using LogViewer.Client.Core.Errors;
    using LogViewer.Client.Core.Models;
    using LogViewer.Client.Core.States;
    using LogViewer.Client.Core.ViewModels;
    using LogViewer.Client.Mocks.Services;
    using LogViewer.Client.UI.Views;

    /// <summary>Files dragged from another application.</summary>
    public sealed class MainWindowDropTests : IDisposable
    {
        private const DragDropEffects AllEffects = DragDropEffects.Copy | DragDropEffects.Move | DragDropEffects.Link;

        private static readonly Point Buttons = new(20, 20);
        private static readonly Point Lines = new(400, 400);

        // Real files: Avalonia only makes a storage item from something that exists.
        private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory("LogViewer-tests-");

        public void Dispose() => this.directory.Delete(recursive: true);

        [AvaloniaFact]
        public async Task OpensTheDroppedFiles()
        {
            MainWindow window = Show();
            IDataTransfer files = await this.CreateDataAsync(window, "a.log", "b.log");

            Drag(window, Lines, RawDragEventType.DragEnter, files).ShouldBe(DragDropEffects.Copy, "Never a move, which would delete the files.");
            Indicator(window).IsVisible.ShouldBeTrue();

            Drag(window, Lines, RawDragEventType.Drop, files).ShouldBe(DragDropEffects.Copy);
            Indicator(window).IsVisible.ShouldBeFalse();
            MainWindowViewModel viewModel = window.ViewModel.ShouldNotBeNull();
            viewModel.Files.Select(file => file.FileName).ShouldBe(["a.log", "b.log"]);
            viewModel.Files[0].FilePath.ShouldBe(Path.Combine(this.directory.FullName, "a.log"));
        }

        // On Linux, the other application only offers one effect at a time: a move when the user holds Shift, for example.
        [AvaloniaTheory]
        [InlineData(DragDropEffects.Move)]
        [InlineData(DragDropEffects.Link)]
        public async Task AnswersWithACopyWhateverTheOtherApplicationOffers(DragDropEffects offered)
        {
            MainWindow window = Show();
            IDataTransfer files = await this.CreateDataAsync(window, "a.log");

            Drag(window, Lines, RawDragEventType.DragEnter, files, offered).ShouldBe(DragDropEffects.Copy);
            Drag(window, Lines, RawDragEventType.DragOver, files, offered).ShouldBe(DragDropEffects.Copy);
            Drag(window, Lines, RawDragEventType.Drop, files, offered).ShouldBe(DragDropEffects.Copy);

            window.ViewModel.ShouldNotBeNull().Files.ShouldHaveSingleItem().FileName.ShouldBe("a.log");
        }

        [AvaloniaFact]
        public async Task ShowsTheIndicatorAsLongAsTheFilesAreOverTheWindow()
        {
            MainWindow window = Show();
            IDataTransfer files = await this.CreateDataAsync(window, "a.log");
            Indicator(window).IsVisible.ShouldBeFalse();

            Drag(window, Buttons, RawDragEventType.DragEnter, files);
            Indicator(window).IsVisible.ShouldBeTrue();

            Drag(window, Lines, RawDragEventType.DragOver, files).ShouldBe(DragDropEffects.Copy);
            Indicator(window).IsVisible.ShouldBeTrue();

            Drag(window, Lines, RawDragEventType.DragLeave, files);
            Indicator(window).IsVisible.ShouldBeFalse();
            window.ViewModel.ShouldNotBeNull().Files.ShouldBeEmpty();
        }

        [AvaloniaFact]
        public async Task OnlyOpensTheFilesWhenThereAreFolders()
        {
            MainWindow window = Show();
            IDataTransfer files = await this.CreateDataAsync(window, "folder/", "a.log");

            Drag(window, Lines, RawDragEventType.DragEnter, files);
            Drag(window, Lines, RawDragEventType.Drop, files);

            window.ViewModel.ShouldNotBeNull().Files.ShouldHaveSingleItem().FileName.ShouldBe("a.log");
        }

        [AvaloniaTheory]
        [InlineData(CoreState.Ready, "folder/")]
        [InlineData(CoreState.Ready)] // Something else than files, such as text.
        [InlineData(CoreState.Starting, "a.log")]
        [InlineData(CoreState.Stopped, "a.log")]
        public async Task RefusesWhatItCannotOpen(CoreState state, params string[] names)
        {
            MainWindow window = Show(state);
            IDataTransfer data = await this.CreateDataAsync(window, names);

            Drag(window, Lines, RawDragEventType.DragEnter, data).ShouldBe(DragDropEffects.None);
            Indicator(window).IsVisible.ShouldBeFalse();
            Drag(window, Lines, RawDragEventType.DragOver, data).ShouldBe(DragDropEffects.None);

            Drag(window, Lines, RawDragEventType.Drop, data);
            window.ViewModel.ShouldNotBeNull().Files.ShouldBeEmpty();
        }

        [AvaloniaFact]
        public async Task TellsInItsTabThatADroppedFileCannotBeRead()
        {
            MainWindow window = Show(error: LogServiceError.AccessDenied);
            IDataTransfer files = await this.CreateDataAsync(window, "secret.log");

            Drag(window, Lines, RawDragEventType.DragEnter, files);
            Drag(window, Lines, RawDragEventType.Drop, files);

            window.ViewModel.ShouldNotBeNull().SelectedFile.ShouldNotBeNull().Message.ShouldNotBeNull().ShouldContain("not allowed");
        }

        private static MainWindow Show(CoreState state = CoreState.Ready, LogServiceError? error = null)
        {
            MainWindow window = new()
            {
                ViewModel = new MainWindowViewModel(new MockCoreStatus(state), new MockFilePicker(), new MockLogService(totalLines: 5, error), new LaunchOptions(null)),
            };
            window.Show();
            Dispatcher.UIThread.RunJobs();
            return window;
        }

        private static Border Indicator(MainWindow window) => window.FindControl<Border>("DropIndicator").ShouldNotBeNull();

        /// <summary>Gives what the window answers to the other application.</summary>
        private static DragDropEffects Drag(MainWindow window, Point position, RawDragEventType type, IDataTransfer data, DragDropEffects offered = AllEffects)
        {
            DragDropEffects effects = offered;
            EventHandler<DragEventArgs> read = (_, args) => effects = args.DragEffects; // Called after the handlers of the window.
            DragDrop.AddDragEnterHandler(window, read);
            DragDrop.AddDragOverHandler(window, read);
            DragDrop.AddDropHandler(window, read);

            window.DragDrop(position, type, data, offered);
            Dispatcher.UIThread.RunJobs();

            DragDrop.RemoveDragEnterHandler(window, read);
            DragDrop.RemoveDragOverHandler(window, read);
            DragDrop.RemoveDropHandler(window, read);
            return effects;
        }

        /// <summary>Makes the files, and the folders whose name ends with a slash, or a text when there is none.</summary>
        private async Task<IDataTransfer> CreateDataAsync(MainWindow window, params string[] names)
        {
            DataTransfer data = new();
            foreach (string name in names)
            {
                string path = Path.Combine(this.directory.FullName, name.TrimEnd('/'));
                IStorageItem? item;
                if (name.EndsWith('/'))
                {
                    Directory.CreateDirectory(path);
                    item = await window.StorageProvider.TryGetFolderFromPathAsync(path);
                }
                else
                {
                    await File.WriteAllTextAsync(path, "line");
                    item = await window.StorageProvider.TryGetFileFromPathAsync(path);
                }

                data.Add(DataTransferItem.CreateFile(item.ShouldNotBeNull()));
            }

            if (names.Length == 0)
            {
                data.Add(DataTransferItem.CreateText("line"));
            }

            return data;
        }
    }
}
