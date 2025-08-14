using System.Text.Json.Serialization;

namespace TradeSystem.Models.Messages
{
    public class LoginRequest : BaseMessage
    {
        public override string Type => "login";
        
        [JsonPropertyName("username")]
        public string Username { get; set; } = string.Empty;
    }

    public class MoveRequest : BaseMessage
    {
        public override string Type => "move";
        
        [JsonPropertyName("username")]
        public string Username { get; set; } = string.Empty;
        
        [JsonPropertyName("x")]
        public int X { get; set; }
        
        [JsonPropertyName("y")]
        public int Y { get; set; }
    }

    public class TradeRequestMessage : BaseMessage
    {
        public override string Type => "trade_request";
        
        [JsonPropertyName("from")]
        public string From { get; set; } = string.Empty;
        
        [JsonPropertyName("to")]
        public string To { get; set; } = string.Empty;
    }

    public class TradeAcceptRequest : BaseMessage
    {
        public override string Type => "trade_accept";
        
        [JsonPropertyName("from")]
        public string From { get; set; } = string.Empty;
        
        [JsonPropertyName("to")]
        public string To { get; set; } = string.Empty;
    }

    public class TradeOfferAcceptRequest : BaseMessage
    {
        public override string Type => "trade_offer_accept";
        
        [JsonPropertyName("tradeId")]
        public int TradeId { get; set; }
        
        [JsonPropertyName("player")]
        public string Player { get; set; } = string.Empty;
    }

    public class TradeOfferUpdateRequest : BaseMessage
    {
        public override string Type => "trade_offer_update";
        
        [JsonPropertyName("tradeId")]
        public int TradeId { get; set; }
        
        [JsonPropertyName("player")]
        public string Player { get; set; } = string.Empty;
        
        [JsonPropertyName("items")]
        public Item[] Items { get; set; } = Array.Empty<Item>();
        
        [JsonPropertyName("gold")]
        public int Gold { get; set; }
    }

    public class TradeCancelRequest : BaseMessage
    {
        public override string Type => "trade_cancel";
        
        [JsonPropertyName("tradeId")]
        public int TradeId { get; set; }
    }

    public class TradeCommitRequest : BaseMessage
    {
        public override string Type => "trade_commit";
        
        [JsonPropertyName("tradeId")]
        public int TradeId { get; set; }
    }
}
