namespace LogViewer.Client.Infrastructure.Services
{
    using Grpc.Core;
    using Grpc.Net.Client;
    using LogViewer.Client.Core.Errors;
    using LogViewer.Client.Core.Models;
    using LogViewer.Client.Core.Services;
    using LogViewer.Contract.V1;
    using Microsoft.Extensions.Logging;
    using LogLevel = Microsoft.Extensions.Logging.LogLevel;

    /// <summary>Reads log files through the gRPC server of the Core.</summary>
    public sealed partial class GrpcLogService(ICoreEndpoint core, ILogger<GrpcLogService> logger) : ILogService, IDisposable
    {
        private readonly ICoreEndpoint core = core;
        private readonly ILogger<GrpcLogService> logger = logger;
        private readonly Lock channelLock = new();
        private GrpcChannel? channel;

        public async Task<LogFile> OpenFileAsync(string path)
        {
            OpenFileResponse response = await this.CallAsync(
                (client, headers) => client.OpenFileAsync(new OpenFileRequest { Path = path }, headers)).ConfigureAwait(false);

            return new LogFile(response.File.Id);
        }

        public async Task<LogPage> GetLinesAsync(LogFile file, long start, int count)
        {
            GetLinesRequest request = new() { FileId = file.Id, Offset = checked((ulong)start), Count = checked((uint)count) };
            GetLinesResponse response = await this.CallAsync(
                (client, headers) => client.GetLinesAsync(request, headers)).ConfigureAwait(false);

            return new LogPage(
                checked((long)response.TotalLines),
                [.. response.Entries.Select(entry => new LogLine(checked((long)entry.LineNumber), entry.Raw, entry.Truncated))]);
        }

        public async Task CloseFileAsync(LogFile file) =>
            await this.CallAsync(
                (client, headers) => client.CloseFileAsync(new CloseFileRequest { FileId = file.Id }, headers)).ConfigureAwait(false);

        public void Dispose() => this.channel?.Dispose();

        private static LogServiceError ToError(StatusCode status) => status switch
        {
            StatusCode.NotFound => LogServiceError.FileNotFound,
            StatusCode.PermissionDenied => LogServiceError.AccessDenied,
            StatusCode.Unavailable => LogServiceError.CoreUnavailable,
            _ => LogServiceError.Unknown,
        };

        private async Task<TResponse> CallAsync<TResponse>(
            Func<LogViewerService.LogViewerServiceClient, Metadata, AsyncUnaryCall<TResponse>> call)
        {
            Uri address = this.core.Address ?? throw new LogServiceException(LogServiceError.CoreUnavailable);
            LogViewerService.LogViewerServiceClient client = new(this.GetChannel(address));
            Metadata headers = new() { { "authorization", $"Bearer {this.core.Token}" } };
            try
            {
                return await call(client, headers).ConfigureAwait(false);
            }
            catch (RpcException exception)
            {
                // Only the code: the detail of the status could name the file.
                this.LogRefused(exception.StatusCode);
                throw new LogServiceException(ToError(exception.StatusCode));
            }
        }

        // One channel for all the requests: it keeps the connection open.
        private GrpcChannel GetChannel(Uri address)
        {
            lock (this.channelLock)
            {
                // No proxy, even if the system has one: the requests must not leave the machine.
                // No logger either: the one of gRPC could write the content of the messages.
                return this.channel ??= GrpcChannel.ForAddress(
                    address,
                    new GrpcChannelOptions { HttpHandler = new SocketsHttpHandler { UseProxy = false }, DisposeHttpClient = true });
            }
        }

        [LoggerMessage(LogLevel.Warning, "The Core could not answer a request: {Status}")]
        private partial void LogRefused(StatusCode status);
    }
}
