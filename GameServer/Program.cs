using GameServer.Handlers;
using GameServer.Interfaces;
using GameServer.Services;

var builder = WebApplication.CreateBuilder(args);

// Registrar serviços com interfaces
builder.Services.AddSingleton<GameServer.Interfaces.ILogger, ConsoleLogger>();
builder.Services.AddSingleton<IConnectionManager, ConnectionManager>();
builder.Services.AddSingleton<IUserService, UserService>();
builder.Services.AddSingleton<ITradeService, TradeService>();
builder.Services.AddSingleton<IGameStateService, GameStateService>();
builder.Services.AddSingleton<IMessageHandler, MessageHandler>();

// Registrar handlers
builder.Services.AddSingleton<TradeHandler>();
builder.Services.AddSingleton<LoginHandler>();

// Registrar RequestHandler
builder.Services.AddSingleton<IWebSocketHandler, RequestHandler>();

var app = builder.Build();
app.UseWebSockets();

app.Map("/ws", async (HttpContext context, IWebSocketHandler webSocketHandler) =>
{
    if (context.WebSockets.IsWebSocketRequest)
    {
        var webSocket = await context.WebSockets.AcceptWebSocketAsync();
        await webSocketHandler.HandleConnectionAsync(webSocket);
    }
    else
    {
        context.Response.StatusCode = 400;
    }
});

// Health check endpoint
app.MapGet("/health", (IConnectionManager connectionManager) =>
{
    return Results.Ok(new
    {
        status = "healthy",
        timestamp = DateTime.UtcNow,
        connectedClients = connectionManager.ClientCount
    });
});

app.Run();
