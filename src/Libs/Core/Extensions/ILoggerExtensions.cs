using Microsoft.Extensions.Logging;

namespace Seedysoft.Libs.Core.Extensions;

public static class ILoggerExtensions
{
    extension(ILogger logger)
    {
        public bool LogAndHandle(Exception? exception, string? message, params object?[] args)
        {
            if (logger.IsEnabled(LogLevel.Error))
                logger.LogError(exception, message, args);

            return true;
        }
    }

    //public static bool LogThenRaise(this ILogger logger, Exception? exception, string message, params object?[] args)
    //{
    //    if (logger.IsEnabled(LogLevel.Error))
    //        slogger.LogError(exception, message, args);

    //    return false;
    //}
}
