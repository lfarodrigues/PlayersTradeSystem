using System;
using TradeSystem.Interfaces;

namespace TradeSystem.Services
{
    public class ConsoleLogger : ILogger
    {
        public void Log(LogLevel level, string message)
        {
            var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            var levelString = level.ToString().ToUpper();
            Console.WriteLine($"[{timestamp}] [{levelString}] {message}");
        }

        public void Log(LogLevel level, string message, Exception exception)
        {
            var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            var levelString = level.ToString().ToUpper();
            Console.WriteLine($"[{timestamp}] [{levelString}] {message}");
            Console.WriteLine($"Exception: {exception}");
        }

        public void LogDebug(string message) => Log(LogLevel.Debug, message);
        
        public void LogInfo(string message) => Log(LogLevel.Info, message);
        
        public void LogWarning(string message) => Log(LogLevel.Warning, message);
        
        public void LogError(string message) => Log(LogLevel.Error, message);
        
        public void LogError(string message, Exception exception) => Log(LogLevel.Error, message, exception);
        
        public void LogCritical(string message) => Log(LogLevel.Critical, message);
        
        public void LogCritical(string message, Exception exception) => Log(LogLevel.Critical, message, exception);
    }
}
