using System;
using System.Collections.Generic;

namespace TradeSystem.Interfaces
{
    public interface IMessageHandler
    {
        void RegisterHandler<T>(string messageType, Func<T, Task> handler) where T : class;
        void RegisterHandler(string messageType, Func<string, Task> handler);
        Task HandleMessageAsync(string message);
        void UnregisterHandler(string messageType);
        void UnregisterAllHandlers();
    }
}
