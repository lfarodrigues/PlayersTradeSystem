using System.Text.Json.Serialization;

namespace GameServer.Models
{
    public class User
    {
        public int Id { get; set; }
        public string ConnectionId { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;

        public User() { }

        public User(int id, string name, string displayName)
        {
            Id = id;
            Name = name;
            DisplayName = displayName;
        }
    }

    public class PlayerInfo
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;
        
        [JsonPropertyName("x")]
        public int X { get; set; }
        
        [JsonPropertyName("y")]
        public int Y { get; set; }
        
        [JsonPropertyName("color")]
        public string Color { get; set; } = "#FFFFFF";

        public DateTime LastUpdate { get; set; } = DateTime.UtcNow;

        public PlayerInfo() { }

        public PlayerInfo(string name, int x, int y, string color)
        {
            Name = name;
            X = x;
            Y = y;
            Color = color;
            LastUpdate = DateTime.UtcNow;
        }

        public string Serialize()
        {
            return System.Text.Json.JsonSerializer.Serialize(this, new System.Text.Json.JsonSerializerOptions
            {
                PropertyNamingPolicy = System.Text.Json.JsonNamingPolicy.CamelCase
            });
        }
    }

    public class Trade
    {
        public int TradeId { get; }
        public string Initiator { get; }
        public string Partner { get; }
        public IReadOnlyList<string> Players { get; }
        public DateTime CreatedAt { get; }
        public TradeStatus Status { get; set; }
        public bool InitiatorAcceptOffer { get; set; }
        public bool PartnerAcceptOffer { get; set; }

        public Trade(string initiator, string partner)
        {
            TradeId = new Random().Next();
            Initiator = initiator;
            Partner = partner;
            Players = new List<string> { Initiator, Partner }.AsReadOnly();
            CreatedAt = DateTime.UtcNow;
            Status = TradeStatus.Active;
            InitiatorAcceptOffer = false;
            PartnerAcceptOffer = false;
        }
    }

    public enum TradeStatus
    {
        Active,
        Cancelled,
        Completed
    }

    public class ItemDto
    {
        [JsonPropertyName("Name")]
        public string Name { get; set; } = string.Empty;
        
        [JsonPropertyName("X")]
        public int X { get; set; }
        
        [JsonPropertyName("Y")]
        public int Y { get; set; }
        
        [JsonPropertyName("Width")]
        public int Width { get; set; }
        
        [JsonPropertyName("Height")]
        public int Height { get; set; }
        
        [JsonPropertyName("Quantity")]
        public int Quantity { get; set; }
        
        [JsonPropertyName("Color")]
        public int Color { get; set; } // ARGB
    }
}
