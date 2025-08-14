using System.Net.WebSockets;
using System.Text;
using System.Text.Json;
using GameServer.Models;
using GameServer.Interfaces;

namespace GameServer.Handlers
{
    public class TradeHandler
    {
        private readonly ITradeService _tradeService;
        private readonly IUserService _userService;
        private readonly IConnectionManager _connectionManager;
        private readonly GameServer.Interfaces.ILogger _logger;

        public TradeHandler(
            ITradeService tradeService,
            IUserService userService,
            IConnectionManager connectionManager,
            GameServer.Interfaces.ILogger logger)
        {
            _tradeService = tradeService;
            _userService = userService;
            _connectionManager = connectionManager;
            _logger = logger;
        }

        public async Task HandleTradeRequest(JsonElement json)
        {
            try
            {
                if (!json.TryGetProperty("from", out var fromProp) ||
                    !json.TryGetProperty("to", out var toProp))
                {
                    _logger.LogWarning("Trade request missing from/to properties");
                    return;
                }

                var from = fromProp.GetString();
                var to = toProp.GetString();

                if (string.IsNullOrEmpty(from) || string.IsNullOrEmpty(to))
                {
                    _logger.LogWarning("Trade request with empty from/to values");
                    return;
                }

                var fromUser = await _userService.GetUserByNameAsync(from);
                var toUser = await _userService.GetUserByNameAsync(to);

                if (fromUser?.ConnectionId == null || toUser?.ConnectionId == null)
                {
                    _logger.LogWarning($"Trade request failed - users not found or not connected: {from} -> {to}");
                    return;
                }

                var fromSocket = _connectionManager.GetClient(fromUser.ConnectionId);
                var toSocket = _connectionManager.GetClient(toUser.ConnectionId);

                if (fromSocket == null || toSocket == null)
                {
                    _logger.LogWarning($"Trade request failed - sockets not found: {from} -> {to}");
                    return;
                }

                // Verificar se algum dos usuários já está em trade
                var existingTrade = await _tradeService.GetTradeByPlayerAsync(from);
                if (existingTrade != null)
                {
                    await SendTradeError(fromSocket, existingTrade.TradeId, "USER_ALREADY_IN_TRADE", "Você já está em um trade");
                    return;
                }

                existingTrade = await _tradeService.GetTradeByPlayerAsync(to);
                if (existingTrade != null)
                {
                    await SendTradeError(fromSocket, 0, "PARTNER_ALREADY_IN_TRADE", "O jogador já está em um trade");
                    return;
                }

                // Apenas enviar convite, não criar trade ainda
                await _connectionManager.SendAsync(toSocket, new { type = "trade_invite", from = from });
                //await _connectionManager.SendAsync(fromSocket, new { type = "trade_request_sent", to = to });

                _logger.LogInfo($"Trade invite sent from {from} to {to}");
            }
            catch (Exception ex)
            {
                _logger.LogError("Error handling trade request", ex);
            }
        }

        public async Task HandleTradeAccept(JsonElement json)
        {
            try
            {
                if (!json.TryGetProperty("from", out var fromProp) ||
                    !json.TryGetProperty("to", out var toProp))
                {
                    _logger.LogWarning("Trade accept missing from/to properties");
                    return;
                }

                var from = fromProp.GetString();
                var to = toProp.GetString();

                if (string.IsNullOrEmpty(from) || string.IsNullOrEmpty(to))
                {
                    _logger.LogWarning("Trade accept with empty from/to values");
                    return;
                }

                var fromUser = await _userService.GetUserByNameAsync(from);
                var toUser = await _userService.GetUserByNameAsync(to);

                if (fromUser?.ConnectionId == null || toUser?.ConnectionId == null)
                {
                    _logger.LogWarning($"Trade accept failed - users not found: {from} -> {to}");
                    return;
                }

                var fromSocket = _connectionManager.GetClient(fromUser.ConnectionId);
                var toSocket = _connectionManager.GetClient(toUser.ConnectionId);

                if (fromSocket == null || toSocket == null)
                {
                    _logger.LogWarning($"Trade accept failed - sockets not found: {from} -> {to}");
                    return;
                }

                // Verificar se algum dos usuários já está em trade antes de aceitar
                var existingTrade = await _tradeService.GetTradeByPlayerAsync(from);
                if (existingTrade != null)
                {
                    await SendTradeError(fromSocket, existingTrade.TradeId, "USER_ALREADY_IN_TRADE", "Você já está em um trade");
                    return;
                }

                existingTrade = await _tradeService.GetTradeByPlayerAsync(to);
                if (existingTrade != null)
                {
                    await SendTradeError(toSocket, existingTrade.TradeId, "PARTNER_ALREADY_IN_TRADE", "O jogador já está em um trade");
                    return;
                }

                var trade = await _tradeService.CreateTradeAsync(from, to);

                // Enviar trade_started para ambos os jogadores
                var tradeStartedMessage = new { 
                    type = "trade_started", 
                    tradeId = trade.TradeId, 
                    players = new[] { from, to } 
                };

                await _connectionManager.SendAsync(fromSocket, tradeStartedMessage);
                await _connectionManager.SendAsync(toSocket, tradeStartedMessage);

                _logger.LogInfo($"Trade started between {from} and {to} (Trade ID: {trade.TradeId})");
            }
            catch (Exception ex)
            {
                _logger.LogError("Error handling trade accept", ex);
            }
        }

        public async Task HandleTradeAddItem(JsonElement json)
        {
            try
            {
                if (!json.TryGetProperty("tradeId", out var tradeIdProp) ||
                    !json.TryGetProperty("item", out var itemProp))
                {
                    _logger.LogWarning("Trade add item missing tradeId/item properties");
                    return;
                }

                var tradeId = tradeIdProp.GetInt32();
                var trade = await _tradeService.GetTradeByIdAsync(tradeId);

                if (trade == null)
                {
                    _logger.LogWarning($"Trade not found: {tradeId}");
                    // Tentar enviar erro para qualquer usuário conectado relacionado ao tradeId
                    await SendTradeErrorToAllConnectedPlayers(tradeId, "TRADE_NOT_FOUND", "Trade não encontrado");
                    return;
                }

                // Parse item data
                var item = ParseItemFromJson(itemProp);
                if (item == null)
                {
                    _logger.LogWarning("Failed to parse item data");
                    return;
                }

                // Determine which player is adding the item and notify the other
                var otherPlayer = json.TryGetProperty("player", out var playerProp) ? playerProp.GetString() : null;
                var otherUser = await _userService.GetUserByNameAsync(otherPlayer ?? "");
                
                if (otherUser?.ConnectionId != null)
                {
                    var otherSocket = _connectionManager.GetClient(otherUser.ConnectionId);
                    if (otherSocket != null)
                    {
                        await _connectionManager.SendAsync(otherSocket, new { type = "trade_item_added", item = item });
                    }
                }

                _logger.LogInfo($"Item added to trade {tradeId}");
            }
            catch (Exception ex)
            {
                _logger.LogError("Error handling trade add item", ex);
            }
        }

        public async Task HandleTradeCancel(JsonElement json)
        {
            try
            {
                if (!json.TryGetProperty("tradeId", out var tradeIdProp))
                {
                    _logger.LogWarning("Trade cancel missing tradeId property");
                    return;
                }

                var tradeId = tradeIdProp.GetInt32();
                var trade = await _tradeService.GetTradeByIdAsync(tradeId);

                if (trade == null)
                {
                    _logger.LogWarning($"Trade not found for cancel: {tradeId}");
                    await SendTradeErrorToAllConnectedPlayers(tradeId, "TRADE_NOT_FOUND", "Trade não encontrado para cancelamento");
                    return;
                }

                var partnerName = json.TryGetProperty("partner", out var partnerProp) ? partnerProp.GetString() : null;
                var partnerUser = await _userService.GetUserByNameAsync(partnerName ?? "");

                if (partnerUser?.ConnectionId != null)
                {
                    var partnerSocket = _connectionManager.GetClient(partnerUser.ConnectionId);
                    if (partnerSocket != null)
                    {
                        await _connectionManager.SendAsync(partnerSocket, new { type = "trade_cancel" });
                    }
                }

                await _tradeService.CancelTradeAsync(tradeId);
                _logger.LogInfo($"Trade {tradeId} cancelled");
            }
            catch (Exception ex)
            {
                _logger.LogError("Error handling trade cancel", ex);
            }
        }

        public async Task HandleOfferUpdate(JsonElement json)
        {
            try
            {
                if (!json.TryGetProperty("tradeId", out var tradeIdProp))
                {
                    _logger.LogWarning("Trade offer update missing tradeId property");
                    return;
                }

                var tradeId = tradeIdProp.GetInt32();
                var trade = await _tradeService.GetTradeByIdAsync(tradeId);

                if (trade == null)
                {
                    _logger.LogWarning($"Trade not found for offer update: {tradeId}");
                    await SendTradeErrorToAllConnectedPlayers(tradeId, "TRADE_NOT_FOUND", "Trade não encontrado para atualização de oferta");
                    return;
                }

                // Extrair informações da oferta
                var playerName = json.TryGetProperty("player", out var playerProp) ? playerProp.GetString() : null;
                var items = json.TryGetProperty("items", out var itemsProp) ? itemsProp : default;
                var gold = json.TryGetProperty("gold", out var goldProp) ? goldProp.GetInt32() : 0;

                if (string.IsNullOrEmpty(playerName))
                {
                    _logger.LogWarning("Trade offer update missing player name");
                    return;
                }

                // Determinar o parceiro do trade
                var partnerName = trade.Initiator == playerName ? trade.Partner : trade.Initiator;
                var partnerUser = await _userService.GetUserByNameAsync(partnerName);

                if (partnerUser?.ConnectionId != null)
                {
                    var partnerSocket = _connectionManager.GetClient(partnerUser.ConnectionId);
                    if (partnerSocket != null)
                    {
                        // Enviar atualização da oferta para o parceiro
                        var updateMessage = new
                        {
                            type = "trade_offer_update",
                            tradeId = tradeId,
                            player = playerName,
                            items = items,
                            gold = gold
                        };

                        await _connectionManager.SendAsync(partnerSocket, updateMessage);
                        _logger.LogInfo($"Trade offer update sent for trade {tradeId} from {playerName} to {partnerName}");
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError("Error handling trade offer update", ex);
            }
        }

        public async Task HandleTradeOfferAccept(JsonElement json)
        {
            try
            {
                if (!json.TryGetProperty("tradeId", out var tradeIdProp) ||
                    !json.TryGetProperty("player", out var playerProp))
                {
                    _logger.LogWarning("Trade offer accept missing tradeId/player properties");
                    return;
                }

                if (!tradeIdProp.TryGetInt32(out var tradeId))
                {
                    _logger.LogWarning("Trade offer accept with invalid tradeId");
                    return;
                }

                var player = playerProp.GetString();
                if (string.IsNullOrEmpty(player))
                {
                    _logger.LogWarning("Trade offer accept with empty player name");
                    return;
                }

                var trade = await _tradeService.GetTradeByIdAsync(tradeId);
                if (trade == null)
                {
                    _logger.LogWarning($"Trade offer accept failed - trade not found: {tradeId}");
                    return;
                }

                // Determinar se é o initiator ou partner que está aceitando
                if (player == trade.Initiator)
                {
                    trade.InitiatorAcceptOffer = true;
                    _logger.LogInfo($"Initiator {player} accepted trade offer {tradeId}");
                }
                else if (player == trade.Partner)
                {
                    trade.PartnerAcceptOffer = true;
                    _logger.LogInfo($"Partner {player} accepted trade offer {tradeId}");
                }
                else
                {
                    _logger.LogWarning($"Player {player} is not part of trade {tradeId}");
                    return;
                }

                // Verificar se ambos os jogadores aceitaram
                if (trade.InitiatorAcceptOffer && trade.PartnerAcceptOffer)
                {
                    _logger.LogInfo($"Both players accepted trade offer {tradeId}. Completing trade...");
                    
                    // Completar o trade
                    await _tradeService.CompleteTrade(tradeId);
                    
                    // Enviar mensagem trade_commit para ambos os jogadores
                    var commitMessage = new { 
                        type = "trade_commit", 
                        tradeId = tradeId 
                    };

                    var initiatorUser = await _userService.GetUserByNameAsync(trade.Initiator);
                    var partnerUser = await _userService.GetUserByNameAsync(trade.Partner);

                    if (initiatorUser?.ConnectionId != null)
                    {
                        var initiatorSocket = _connectionManager.GetClient(initiatorUser.ConnectionId);
                        if (initiatorSocket != null)
                        {
                            await _connectionManager.SendAsync(initiatorSocket, commitMessage);
                        }
                    }

                    if (partnerUser?.ConnectionId != null)
                    {
                        var partnerSocket = _connectionManager.GetClient(partnerUser.ConnectionId);
                        if (partnerSocket != null)
                        {
                            await _connectionManager.SendAsync(partnerSocket, commitMessage);
                        }
                    }

                    _logger.LogInfo($"Trade {tradeId} completed successfully");
                }
                else
                {
                    // Enviar para o jogador que ainda não aceitou
                    var acceptMessage = new { 
                        type = "trade_offer_accept", 
                        tradeId = tradeId,
                        player = player
                    };

                    var targetPlayer = player == trade.Initiator ? trade.Partner : trade.Initiator;
                    var targetUser = await _userService.GetUserByNameAsync(targetPlayer);

                    if (targetUser?.ConnectionId != null)
                    {
                        var targetSocket = _connectionManager.GetClient(targetUser.ConnectionId);
                        if (targetSocket != null)
                        {
                            await _connectionManager.SendAsync(targetSocket, acceptMessage);
                        }
                    }

                    _logger.LogInfo($"Trade {tradeId} - {player} accepted, waiting for {targetPlayer} (Initiator: {trade.InitiatorAcceptOffer}, Partner: {trade.PartnerAcceptOffer})");
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error handling trade offer accept: {ex.Message}");
            }
        }

        public async Task HandleTradeCommit(JsonElement json)
        {
            try
            {
                if (!json.TryGetProperty("tradeId", out var tradeIdProp))
                {
                    _logger.LogWarning("Trade commit missing tradeId property");
                    return;
                }

                var tradeId = tradeIdProp.GetInt32();
                var trade = await _tradeService.GetTradeByIdAsync(tradeId);

                if (trade == null)
                {
                    _logger.LogWarning($"Trade not found for commit: {tradeId}");
                    await SendTradeErrorToAllConnectedPlayers(tradeId, "TRADE_NOT_FOUND", "Trade não encontrado para confirmação");
                    return;
                }

                var playerName = json.TryGetProperty("player", out var playerProp) ? playerProp.GetString() : null;
                var confirmed = json.TryGetProperty("confirmed", out var confirmedProp) ? confirmedProp.GetBoolean() : false;

                if (string.IsNullOrEmpty(playerName))
                {
                    _logger.LogWarning("Trade commit missing player name");
                    return;
                }

                // Determinar o parceiro do trade
                var partnerName = trade.Initiator == playerName ? trade.Partner : trade.Initiator;
                var partnerUser = await _userService.GetUserByNameAsync(partnerName);

                if (partnerUser?.ConnectionId != null)
                {
                    var partnerSocket = _connectionManager.GetClient(partnerUser.ConnectionId);
                    if (partnerSocket != null)
                    {
                        if (confirmed)
                        {
                            // Notificar parceiro sobre confirmação
                            await _connectionManager.SendAsync(partnerSocket, new
                            {
                                type = "trade_commit_update",
                                tradeId = tradeId,
                                player = playerName,
                                confirmed = true
                            });

                            // Verificar se ambos confirmaram (isso seria implementado no TradeService)
                            // Por agora, apenas loggar
                            _logger.LogInfo($"Trade {tradeId}: {playerName} confirmed the trade");

                            // Se ambos confirmaram, completar o trade
                            // Isso requer lógica adicional no TradeService para rastrear confirmações
                            try
                            {
                                await _tradeService.CompleteTrade(tradeId);
                                
                                // Notificar ambos sobre conclusão
                                var playerUser = await _userService.GetUserByNameAsync(playerName);
                                if (playerUser?.ConnectionId != null)
                                {
                                    var playerSocket = _connectionManager.GetClient(playerUser.ConnectionId);
                                    if (playerSocket != null)
                                    {
                                        await _connectionManager.SendAsync(playerSocket, new { type = "trade_completed", tradeId = tradeId });
                                    }
                                }

                                await _connectionManager.SendAsync(partnerSocket, new { type = "trade_completed", tradeId = tradeId });
                                _logger.LogInfo($"Trade {tradeId} completed successfully");
                            }
                            catch (Exception completionEx)
                            {
                                _logger.LogError($"Error completing trade {tradeId}", completionEx);
                                
                                // Notificar sobre erro
                                await SendTradeError(partnerSocket, tradeId, "TRADE_COMPLETION_ERROR", "Erro ao completar trade");
                                var playerUser = await _userService.GetUserByNameAsync(playerName);
                                if (playerUser?.ConnectionId != null)
                                {
                                    var playerSocket = _connectionManager.GetClient(playerUser.ConnectionId);
                                    if (playerSocket != null)
                                    {
                                        await SendTradeError(playerSocket, tradeId, "TRADE_COMPLETION_ERROR", "Erro ao completar trade");
                                    }
                                }
                            }
                        }
                        else
                        {
                            // Notificar parceiro sobre cancelamento da confirmação
                            await _connectionManager.SendAsync(partnerSocket, new
                            {
                                type = "trade_commit_update",
                                tradeId = tradeId,
                                player = playerName,
                                confirmed = false
                            });

                            _logger.LogInfo($"Trade {tradeId}: {playerName} cancelled confirmation");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError("Error handling trade commit", ex);
            }
        }

        private ItemDto? ParseItemFromJson(JsonElement itemElement)
        {
            try
            {
                if (!itemElement.TryGetProperty("name", out var nameProp) ||
                    !itemElement.TryGetProperty("x", out var xProp) ||
                    !itemElement.TryGetProperty("y", out var yProp) ||
                    !itemElement.TryGetProperty("width", out var widthProp) ||
                    !itemElement.TryGetProperty("height", out var heightProp) ||
                    !itemElement.TryGetProperty("quantity", out var qtyProp) ||
                    !itemElement.TryGetProperty("color", out var colorProp))
                {
                    return null;
                }

                return new ItemDto
                {
                    Name = nameProp.GetString() ?? "",
                    X = xProp.GetInt32(),
                    Y = yProp.GetInt32(),
                    Width = widthProp.GetInt32(),
                    Height = heightProp.GetInt32(),
                    Quantity = qtyProp.GetInt32(),
                    Color = colorProp.GetInt32()
                };
            }
            catch (Exception ex)
            {
                _logger.LogError("Error parsing item from JSON", ex);
                return null;
            }
        }

        private async Task SendTradeError(WebSocket socket, int tradeId, string errorCode, string message)
        {
            try
            {
                var errorMessage = new
                {
                    type = "trade_error",
                    tradeId = tradeId,
                    error = errorCode,
                    message = message
                };

                await _connectionManager.SendAsync(socket, errorMessage);
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error sending trade error message: {errorCode}", ex);
            }
        }

        private async Task SendTradeErrorToAllConnectedPlayers(int tradeId, string errorCode, string message)
        {
            try
            {
                // Buscar todos os usuários conectados e enviar a mensagem de erro
                // Este é um fallback quando não sabemos exatamente quem precisa receber o erro
                var allUsers = await _userService.GetAllUsersAsync();
                var errorMessage = new
                {
                    type = "trade_error",
                    tradeId = tradeId,
                    error = errorCode,
                    message = message
                };

                foreach (var user in allUsers)
                {
                    if (!string.IsNullOrEmpty(user.ConnectionId))
                    {
                        var socket = _connectionManager.GetClient(user.ConnectionId);
                        if (socket != null)
                        {
                            await _connectionManager.SendAsync(socket, errorMessage);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Error broadcasting trade error: {errorCode}", ex);
            }
        }
    }
}
