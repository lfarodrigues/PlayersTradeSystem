using System.Configuration.Internal;

namespace TradeSystem.Models;
// Classe User
public class User
{
    public const int InventoryColumns = 10;
    public const int InventoryRows = 6;
    public PlayerInfo PlayerInfo { get; set; }
    public List<Item> Inventory { get; set; } = new();
    public int Gold { get; set; }

    public User(PlayerInfo playerInfo)
    {
        PlayerInfo = playerInfo ?? throw new ArgumentNullException(nameof(playerInfo), "PlayerInfo não pode ser nulo");

        // Itens iniciais
        var starterItems = new List<Item>
        {
            new Item
            {
                Name = "Sword",
                Quantity = 1,
                Width = 1,
                Height = 4,
                Color = Color.Brown,
                ImageName = "sword1.png" // coloque o nome do arquivo correto
            },
            new Item
            {
                Name = "Armor",
                Quantity = 5,
                Width = 2,
                Height = 2,
                Color = Color.Red,
                ImageName = "armor1.png"
            },
            new Item
            {
                Name = "Helm",
                Quantity = 1,
                Width = 1,
                Height = 1,
                Color = Color.Gray,
                ImageName = "helm1.png"
            }
        };

        // Ouro inicial
        Gold = 100;

        foreach (var item in starterItems)
        {
            bool placed = TryPlaceItemInInventory(item, User.InventoryRows, User.InventoryColumns);
            if (!placed)
            {
                // Item não pôde ser posicionado no inventário
            }
        }
    }
    private bool TryPlaceItemInInventory(Item item, int gridRows, int gridCols)
    {
        for (int y = 0; y <= gridRows - item.Height; y++)
        {
            for (int x = 0; x <= gridCols - item.Width; x++)
            {
                if (CanPlaceItem(item, x, y, gridRows, gridCols))
                {
                    item.X = x;
                    item.Y = y;
                    this.Inventory.Add(item);
                    return true;
                }
            }
        }
        return false;
    }


    public bool CanPlaceItem(Item item, int x, int y, int gridRows, int gridCols)
    {
        if (x + item.Width > gridCols || y + item.Height > gridRows)
            return false;

        foreach (var invItem in this.Inventory)
        {

            bool noOverlap = x + item.Width <= invItem.X ||
                             x >= invItem.X + invItem.Width ||
                             y + item.Height <= invItem.Y ||
                             y >= invItem.Y + invItem.Height;
            if (!noOverlap) return false;
        }

        return true;
    }
}