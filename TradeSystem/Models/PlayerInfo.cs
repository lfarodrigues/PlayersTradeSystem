using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace TradeSystem.Models
{
    public class PlayerInfo
    {
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;
        
        [JsonIgnore]
        public Point Position { get; set; }
        
        [JsonPropertyName("x")]
        public int X 
        { 
            get => Position.X; 
            set => Position = new Point(value, Position.Y); 
        }
        
        [JsonPropertyName("y")]
        public int Y 
        { 
            get => Position.Y; 
            set => Position = new Point(Position.X, value); 
        }
        
        [JsonIgnore]
        public Color Color { get; set; }
        
        [JsonPropertyName("color")]
        public string ColorString
        {
            get => ColorTranslator.ToHtml(Color);
            set
            {
                try
                {
                    Color = ColorTranslator.FromHtml(value);
                }
                catch
                {
                    Color = Color.White; // Default color
                }
            }
        }

        public PlayerInfo()
        {
            Name = string.Empty;
            Position = new Point(0, 0);
            Color = Color.White;
        }

        public PlayerInfo(string name, int x, int y, Color color)
        {
            Name = name ?? string.Empty;
            Position = new Point(x, y);
            Color = color;
        }

        public string Serialize()
        {
            var options = new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            };
            return JsonSerializer.Serialize(this, options);
        }
    }
}
