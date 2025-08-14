using GameServer.Interfaces;

namespace GameServer.Services
{
    public class ConsoleLogger : GameServer.Interfaces.ILogger
    {
        public void Log(GameServer.Interfaces.LogLevel level, string message)
        {
            var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            var levelString = level.ToString().ToUpper();
            var color = GetConsoleColor(level);
            
            Console.ForegroundColor = color;
            Console.WriteLine($"[{timestamp}] [{levelString}] {message}");
            Console.ResetColor();
        }

        public void Log(GameServer.Interfaces.LogLevel level, string message, Exception exception)
        {
            var timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            var levelString = level.ToString().ToUpper();
            var color = GetConsoleColor(level);
            
            Console.ForegroundColor = color;
            Console.WriteLine($"[{timestamp}] [{levelString}] {message}");
            Console.WriteLine($"Exception: {exception}");
            Console.ResetColor();
        }

        public void LogDebug(string message) => Log(GameServer.Interfaces.LogLevel.Debug, message);
        public void LogInfo(string message) => Log(GameServer.Interfaces.LogLevel.Info, message);
        public void LogWarning(string message) => Log(GameServer.Interfaces.LogLevel.Warning, message);
        public void LogError(string message) => Log(GameServer.Interfaces.LogLevel.Error, message);
        public void LogError(string message, Exception exception) => Log(GameServer.Interfaces.LogLevel.Error, message, exception);
        public void LogCritical(string message) => Log(GameServer.Interfaces.LogLevel.Critical, message);
        public void LogCritical(string message, Exception exception) => Log(GameServer.Interfaces.LogLevel.Critical, message, exception);

        private static ConsoleColor GetConsoleColor(GameServer.Interfaces.LogLevel level)
        {
            return level switch
            {
                GameServer.Interfaces.LogLevel.Debug => ConsoleColor.Gray,
                GameServer.Interfaces.LogLevel.Info => ConsoleColor.White,
                GameServer.Interfaces.LogLevel.Warning => ConsoleColor.Yellow,
                GameServer.Interfaces.LogLevel.Error => ConsoleColor.Red,
                GameServer.Interfaces.LogLevel.Critical => ConsoleColor.Magenta,
                _ => ConsoleColor.White
            };
        }
    }
}
