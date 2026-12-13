namespace Api.Logging;

internal static partial class ApiLog
{
    [LoggerMessage(
        EventId = 1,
        Level = LogLevel.Information,
        Message = "SQLite database path: {DatabasePath}")]
    public static partial void DatabasePath(
        ILogger logger,
        string databasePath);
}
