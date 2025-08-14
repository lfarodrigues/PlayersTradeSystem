using System;
using System.Collections.Generic;
using TradeSystem.Interfaces;

namespace TradeSystem.Services
{
    public class ServiceContainer
    {
        private readonly Dictionary<Type, object> _services = new();
        private readonly Dictionary<Type, Func<ServiceContainer, object>> _factories = new();

        public void RegisterSingleton<TInterface, TImplementation>(TImplementation instance)
            where TImplementation : class, TInterface
        {
            if (instance == null)
                throw new ArgumentNullException(nameof(instance));

            _services[typeof(TInterface)] = instance;
        }

        public void RegisterSingleton<TInterface>(TInterface instance)
            where TInterface : class
        {
            if (instance == null)
                throw new ArgumentNullException(nameof(instance));

            _services[typeof(TInterface)] = instance;
        }

        public void RegisterFactory<TInterface>(Func<ServiceContainer, TInterface> factory)
            where TInterface : class
        {
            if (factory == null)
                throw new ArgumentNullException(nameof(factory));

            _factories[typeof(TInterface)] = container => factory(container);
        }

        public TInterface GetService<TInterface>()
            where TInterface : class
        {
            var type = typeof(TInterface);

            if (_services.TryGetValue(type, out var service))
            {
                return (TInterface)service;
            }

            if (_factories.TryGetValue(type, out var factory))
            {
                var instance = (TInterface)factory(this);
                _services[type] = instance; // Cache the created instance
                return instance;
            }

            throw new InvalidOperationException($"Service of type {type.Name} is not registered");
        }

        public bool IsRegistered<TInterface>()
        {
            var type = typeof(TInterface);
            return _services.ContainsKey(type) || _factories.ContainsKey(type);
        }

        public void Clear()
        {
            // Dispose services that implement IDisposable
            foreach (var service in _services.Values)
            {
                if (service is IDisposable disposable)
                {
                    disposable.Dispose();
                }
            }

            _services.Clear();
            _factories.Clear();
        }
    }

    public static class ServiceLocator
    {
        private static ServiceContainer? _container;

        public static ServiceContainer Container
        {
            get => _container ?? throw new InvalidOperationException("Service container not initialized");
            set => _container = value;
        }

        public static void Initialize()
        {
            _container = new ServiceContainer();
            RegisterDefaultServices();
        }

        private static void RegisterDefaultServices()
        {
            // Register logger
            var logger = new ConsoleLogger();
            _container.RegisterSingleton<ILogger>(logger);

            // Register message handler
            _container.RegisterFactory<IMessageHandler>(container => 
                new MessageHandler(container.GetService<ILogger>()));

            // Register WebSocket client
            _container.RegisterFactory<IWebSocketClient>(container =>
                new WebSocketClient(
                    container.GetService<ILogger>(),
                    container.GetService<IMessageHandler>()));

            // Register game state manager
            _container.RegisterFactory<IGameStateManager>(container =>
                new GameStateManager(
                    container.GetService<IWebSocketClient>(),
                    container.GetService<ILogger>()));

            // Register trade service
            _container.RegisterFactory<ITradeService>(container =>
                new TradeService(
                    container.GetService<IWebSocketClient>(),
                    container.GetService<ILogger>()));
        }

        public static TInterface GetService<TInterface>()
            where TInterface : class
        {
            return Container.GetService<TInterface>();
        }

        public static void Shutdown()
        {
            _container?.Clear();
            _container = null;
        }
    }
}
