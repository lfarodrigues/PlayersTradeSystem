using System.Text.Json.Serialization;

namespace TradeSystem.Models.Messages
{
    public abstract class BaseMessage
    {
        [JsonPropertyName("type")]
        public abstract string Type { get; }
    }

    public class ConnectionMessage : BaseMessage
    {
        public override string Type => "connection";
        
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;
    }

    public class LoginOkMessage : BaseMessage
    {
        public override string Type => "login_ok";
        
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;
        
        [JsonPropertyName("username")]
        public string Username { get; set; } = string.Empty;
    }

    public class PlayersListMessage : BaseMessage
    {
        public override string Type => "players_list";
        
        [JsonPropertyName("players")]
        public PlayerInfo[] Players { get; set; } = Array.Empty<PlayerInfo>();
    }

    public class NewPlayerMessage : BaseMessage
    {
        public override string Type => "new_player";
        
        [JsonPropertyName("player")]
        public PlayerInfo Player { get; set; } = new();
    }

    public class TradeInviteMessage : BaseMessage
    {
        public override string Type => "trade_invite";
        
        [JsonPropertyName("from")]
        public string From { get; set; } = string.Empty;
    }

    public class TradeAcceptMessage : BaseMessage
    {
        public override string Type => "trade_accept";
        
        [JsonPropertyName("from")]
        public string From { get; set; } = string.Empty;
    }

    public class TradeStartedMessage : BaseMessage
    {
        public override string Type => "trade_started";
        
        [JsonPropertyName("tradeId")]
        public int TradeId { get; set; }
        
        [JsonPropertyName("players")]
        public string[] Players { get; set; } = Array.Empty<string>();
    }

    public class TradeOfferUpdateMessage : BaseMessage
    {
        public override string Type => "trade_offer_update";
        
        [JsonPropertyName("tradeId")]
        public int TradeId { get; set; }
        
        [JsonPropertyName("items")]
        public Item[] Items { get; set; } = Array.Empty<Item>();
        
        [JsonPropertyName("gold")]
        public int Gold { get; set; }
    }

    public class TradeCancelMessage : BaseMessage
    {
        public override string Type => "trade_cancel";
        
        [JsonPropertyName("tradeId")]
        public int TradeId { get; set; }
    }

    public class TradeOfferAcceptMessage : BaseMessage
    {
        public override string Type => "trade_offer_accept";
        
        [JsonPropertyName("tradeId")]
        public int TradeId { get; set; }
        
        [JsonPropertyName("player")]
        public string Player { get; set; } = string.Empty;
    }

    public class TradeCommitMessage : BaseMessage
    {
        public override string Type => "trade_commit";
        
        [JsonPropertyName("tradeId")]
        public int TradeId { get; set; }
    }

    public class TradeErrorMessage : BaseMessage
    {
        public override string Type => "trade_error";
        
        [JsonPropertyName("tradeId")]
        public int TradeId { get; set; }
        
        [JsonPropertyName("error")]
        public string Error { get; set; } = string.Empty;
        
        [JsonPropertyName("message")]
        public string Message { get; set; } = string.Empty;
    }

    public class SnapshotMessage : BaseMessage
    {
        public override string Type => "snapshot";
        
        [JsonPropertyName("players")]
        public PlayerInfo[] Players { get; set; } = Array.Empty<PlayerInfo>();
    }
}
