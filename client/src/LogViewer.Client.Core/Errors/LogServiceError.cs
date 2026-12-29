namespace LogViewer.Client.Core.Errors
{
    /// <summary>Why a file cannot be read.</summary>
    public enum LogServiceError
    {
        /// <summary>Any other reason, such as an error of the disk.</summary>
        Unknown,

        /// <summary>The file does not exist.</summary>
        FileNotFound,

        /// <summary>The user has no right to read the file.</summary>
        AccessDenied,

        /// <summary>The Core is not ready, or has stopped.</summary>
        CoreUnavailable,
    }
}
