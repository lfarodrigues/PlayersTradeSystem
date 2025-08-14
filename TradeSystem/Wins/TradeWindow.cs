using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using TradeSystem.Controllers;
using TradeSystem.Models;

namespace TradeSystem
{
    public partial class TradeWindow : Form
    {
        const int CellSize = 40;
        const int GridCols = 10;
        const int GridRows = 6;

        private readonly TradeController tradeController;

        private Panel inventoryPanel = null!;
        private Panel userOfferPanel = null!;
        private Panel partnerOfferPanel = null!;
        private Panel partnerInventoryPanel = null!;

        private Label labelUserGold = null!;
        private Label labelPartnerGoldOffer = null!;
        private PictureBox pictureGoldIcon = null!;
        private NumericUpDown nudOfferGold = null!;

        private Button userAcceptButton = null!;
        private Button userDeclineButton = null!;
        private Button partnerAcceptButton = null!;
        private Button partnerDeclineButton = null!;

        private bool userAccepted = false;
        private bool partnerAccepted = false;
        private bool sentOffer = false;

        private Dictionary<string, Image> itemImages = new();

        public TradeWindow(TradeController controller)
        {
            tradeController = controller ?? throw new ArgumentNullException(nameof(controller));

            InitializeComponent();
            LoadItemImages();

            InitializeUI();
            AttachTradeControllerEvents();

            // Verificar se há uma sessão ativa
            if (!tradeController.IsTradeActive)
            {
                MessageBox.Show("Aviso: Não há uma sessão de trade ativa. A janela pode não funcionar corretamente.", 
                    "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }

            DrawAll();
            UpdateGoldDisplay();
        }

        private void AttachTradeControllerEvents()
        {
            tradeController.OnOfferUpdated += (myOffer, myGold, partnerOffer, partnerGold) =>
            {
                Invoke((Action)(() =>
                {
                    // Debug temporário
                    Console.WriteLine($"DEBUG: OnOfferUpdated - Partner Gold = {partnerGold}");
                    System.Diagnostics.Debug.WriteLine($"DEBUG: OnOfferUpdated - Partner Gold = {partnerGold}");
                    
                    DrawAll();
                    UpdateGoldDisplay();
                }));
            };

            tradeController.OnTradeCanceled += () =>
            {
                Invoke((Action)(() =>
                {
                    // Restaurar gold ofertado quando trade é cancelado
                    RestoreOfferedGold();
                    MessageBox.Show("Troca cancelada.");
                    Close();
                }));
            };

            tradeController.OnTradeCompleted += () =>
            {
                Invoke((Action)(() =>
                {
                    MessageBox.Show("Troca concluída com sucesso!");
                    Close();
                }));
            };

            tradeController.OnTradeError += (tradeId, error, message) =>
            {
                Invoke((Action)(() =>
                {
                    MessageBox.Show($"Erro no trade:\n\nTipo: {error}\nMensagem: {message}", 
                                   "Erro de Trade", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    Close();
                }));
            };

            tradeController.OnTradeOfferAccept += (tradeId, player) =>
            {
                Invoke((Action)(() =>
                {
                    // Atualizar UI para mostrar que o parceiro aceitou
                    partnerAccepted = true;
                    partnerAcceptButton.BackColor = Color.LightGreen;
                    partnerAcceptButton.Text = "Parceiro Aceitou ✓";
                }));
            };
        }

        private void InitializeUI()
        {
            Text = "Sistema de Trocas";
            Size = new Size(1000, 750);

            inventoryPanel = CreateGridPanel("Seu Inventário", 20, 20);
            inventoryPanel.MouseClick += InventoryPanel_MouseClick;

            userOfferPanel = CreateGridPanel("Sua Oferta", 20, 340);
            userOfferPanel.MouseClick += UserOfferPanel_MouseClick;

            partnerInventoryPanel = CreateGridPanel("Inventário do Parceiro", 470, 20);
            partnerInventoryPanel.Enabled = false;

            partnerOfferPanel = CreateGridPanel("Oferta do Parceiro", 470, 340);
            partnerOfferPanel.Enabled = false;

            InitializeGoldDisplay();

            userAcceptButton = new Button { Text = "Aceitar", Location = new Point(20, 670), Width = 100 };
            userAcceptButton.Click += async (s, e) =>
            {
                if (!userAccepted)
                {
                    userAccepted = true;
                    userAcceptButton.BackColor = Color.LightGreen;
                    userAcceptButton.Text = "Você Aceitou ✓";
                    
                    // Enviar aceitação para o servidor
                    var currentSession = tradeController.CurrentSession;
                    if (currentSession != null)
                    {
                        var currentUser = tradeController.GetCurrentUser();
                        if (currentUser != null)
                        {
                            await tradeController.SendTradeOfferAcceptAsync(currentSession.TradeId, currentUser.PlayerInfo.Name);
                        }
                    }
                }
            };

            userDeclineButton = new Button { Text = "Cancelar", Location = new Point(140, 670), Width = 100 };
            userDeclineButton.Click += async (s, e) =>
            {
                RestoreOfferedGold();
                await tradeController.CancelTradeAsync();
                Close();
            };

            partnerAcceptButton = new Button { Text = "Parceiro Aceitou", Location = new Point(470, 620), Width = 150, Enabled = false };
            partnerDeclineButton = new Button { Text = "Parceiro Cancelou", Location = new Point(630, 620), Width = 150, Enabled = false };

            // Controles para oferta de Gold - posicionados abaixo do painel de oferta do usuário
            var goldOfferLabel = new Label
            {
                Text = "Ofertar Gold:",
                Location = new Point(20, userOfferPanel.Bottom + 10),
                AutoSize = true
            };

            var currentUser = tradeController.GetCurrentUser();
            nudOfferGold = new NumericUpDown
            {
                Minimum = 0,
                Maximum = currentUser?.Gold ?? 0,
                Value = 0,
                Width = 100,
                Location = new Point(goldOfferLabel.Right + 10, userOfferPanel.Bottom + 7)
            };
            nudOfferGold.ValueChanged += (s, e) => OnGoldOfferChanged();

            var goldOfferApplyButton = new Button
            {
                Text = "Aplicar",
                Location = new Point(nudOfferGold.Right + 10, userOfferPanel.Bottom + 6),
                Width = 70,
                Height = 23
            };
            goldOfferApplyButton.Click += async (s, e) => await ApplyGoldOffer();

            // Label para mostrar oferta de gold do parceiro
            labelPartnerGoldOffer = new Label
            {
                Text = "Parceiro oferece: 0 Gold",
                Location = new Point(470, partnerOfferPanel.Bottom + 10),
                AutoSize = true,
                ForeColor = Color.Red,
                Font = new Font(SystemFonts.DefaultFont.FontFamily, 10, FontStyle.Bold),
                BackColor = Color.LightYellow
            };

            Controls.AddRange(new Control[] {
                inventoryPanel, userOfferPanel, partnerInventoryPanel, partnerOfferPanel,
                userAcceptButton, userDeclineButton,
                partnerAcceptButton, partnerDeclineButton,
                goldOfferLabel, nudOfferGold, goldOfferApplyButton, labelPartnerGoldOffer
            });
        }

        private void InitializeGoldDisplay()
        {
            try
            {
                if (File.Exists("gold.png"))
                {
                    pictureGoldIcon = new PictureBox
                    {
                        Image = Image.FromFile("gold.png"),
                        SizeMode = PictureBoxSizeMode.StretchImage,
                        Size = new Size(32, 32),
                        Location = new Point(20, 290)
                    };
                }
                else
                {
                    // Criar um placeholder simples se a imagem não existir
                    pictureGoldIcon = new PictureBox
                    {
                        BackColor = Color.Gold,
                        Size = new Size(32, 32),
                        Location = new Point(20, 290)
                    };
                }
            }
            catch (Exception)
            {
                // Se a imagem não existir, criar um placeholder
                pictureGoldIcon = new PictureBox
                {
                    BackColor = Color.Gold,
                    Size = new Size(32, 32),
                    Location = new Point(20, 290)
                };
            }

            labelUserGold = new Label
            {
                AutoSize = true,
                Location = new Point(pictureGoldIcon.Right + 5, pictureGoldIcon.Top + 8),
                Text = "Gold: 0"
            };

            Controls.Add(pictureGoldIcon);
            Controls.Add(labelUserGold);
        }

        private Panel CreateGridPanel(string title, int x, int y)
        {
            var container = new Panel
            {
                Location = new Point(x, y),
                Size = new Size(GridCols * CellSize, GridRows * CellSize),
                BorderStyle = BorderStyle.FixedSingle
            };

            var label = new Label
            {
                Text = title,
                Location = new Point(x, y - 20),
                AutoSize = true
            };

            Controls.Add(label);

            return container;
        }

        private void DrawAll()
        {
            var currentUser = tradeController.GetCurrentUser();
            var partner = tradeController.GetPartner();
            
            if (currentUser != null)
            {
                DrawInventory(currentUser.Inventory, inventoryPanel);
            }
            else
            {
                DrawInventory(new List<Item>(), inventoryPanel);
            }
            
            DrawInventory(tradeController.GetMyOffer(), userOfferPanel);
            
            if (partner != null)
            {
                DrawInventory(partner.Inventory, partnerInventoryPanel);
            }
            else
            {
                DrawInventory(new List<Item>(), partnerInventoryPanel);
            }
            
            DrawInventory(tradeController.GetPartnerOffer(), partnerOfferPanel);
        }

        private void DrawInventory(List<Item> items, Panel panel)
        {
            if (panel == null)
            {
                return;
            }

            Bitmap bmp = new(panel.Width, panel.Height);
            using Graphics g = Graphics.FromImage(bmp);
            g.Clear(Color.White);

            // Desenhar grade
            for (int i = 0; i < GridCols; i++)
                for (int j = 0; j < GridRows; j++)
                    g.DrawRectangle(Pens.Black, i * CellSize, j * CellSize, CellSize, CellSize);

            // Desenhar itens
            foreach (var item in items)
            {
                var rect = new Rectangle(item.X * CellSize, item.Y * CellSize, item.Width * CellSize, item.Height * CellSize);

                if (item.ImageName != null && itemImages.TryGetValue(item.Name, out var img))
                {
                    g.DrawImage(img, rect);
                }
                else
                {
                    using var brush = new SolidBrush(item.Color);
                    g.FillRectangle(brush, rect);
                }
                g.DrawRectangle(Pens.Black, rect);
            }

            // Disposar da imagem anterior se existir
            if (panel.BackgroundImage != null)
            {
                panel.BackgroundImage.Dispose();
            }
            
            panel.BackgroundImage = bmp;
            panel.Invalidate(); // Força o redesenho
        }

        private async void InventoryPanel_MouseClick(object? sender, MouseEventArgs e)
        {
            int col = e.X / CellSize;
            int row = e.Y / CellSize;

            var currentUser = tradeController.GetCurrentUser();
            if (currentUser == null) return;

            // Encontrar o item clicado no inventário
            var item = currentUser.Inventory.FirstOrDefault(i => IsInside(i, col, row));
            if (item == null)
                return;

            // Verifica tamanho do item
            if (item.Width > GridCols || item.Height > GridRows)
            {
                MessageBox.Show("O item é grande demais para a oferta.", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // encontra posição livre na oferta
            var currentOffer = tradeController.GetMyOffer();
            var pos = FindFirstFreePosition(currentOffer, item);

            if (pos == null)
            {
                MessageBox.Show("Não há espaço suficiente na sua oferta para este item.", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            var newOffer = currentOffer.ToList();
            currentUser.Inventory.Remove(item);
            item.X = pos.Value.X;
            item.Y = pos.Value.Y;
            newOffer.Add(item);

            ResetAcceptance();
            DrawAll();
            await tradeController.UpdateMyOfferAsync(newOffer, (int)nudOfferGold.Value);
        }

        private async void UserOfferPanel_MouseClick(object? sender, MouseEventArgs e)
        {
            int col = e.X / CellSize;
            int row = e.Y / CellSize;
            
            var currentOffer = tradeController.GetMyOffer();
            var currentUser = tradeController.GetCurrentUser();
            
            var item = currentOffer.FirstOrDefault(i => IsInside(i, col, row));
            if (item != null && currentUser != null)
            {
                var newOffer = currentOffer.ToList();
                newOffer.Remove(item);
                currentUser.Inventory.Add(item);
                
                ResetAcceptance();
                await tradeController.UpdateMyOfferAsync(newOffer, (int)nudOfferGold.Value);
                DrawAll();
            }
        }


        private bool IsInside(Item item, int col, int row)
        {
            return col >= item.X && col < item.X + item.Width &&
                   row >= item.Y && row < item.Y + item.Height;
        }

        private void ResetAcceptance()
        {
            userAccepted = false;
            partnerAccepted = false;
            userAcceptButton.BackColor = SystemColors.Control;
            partnerAcceptButton.BackColor = SystemColors.Control;
        }

        private void OnGoldOfferChanged()
        {
            var currentUser = tradeController.GetCurrentUser();
            if (currentUser == null) return;

            // Validar limites
            if (nudOfferGold.Value < 0)
            {
                nudOfferGold.Value = 0;
                return;
            }

            if (nudOfferGold.Value > currentUser.Gold)
            {
                nudOfferGold.Value = currentUser.Gold;
                return;
            }

            // Resetar aceitação quando a oferta muda
            ResetAcceptance();
        }

        private async Task ApplyGoldOffer()
        {
            var currentUser = tradeController.GetCurrentUser();
            if (currentUser == null) return;

            // Validar limites novamente antes de aplicar
            var goldAmount = (int)nudOfferGold.Value;
            
            if (goldAmount < 0)
            {
                goldAmount = 0;
                nudOfferGold.Value = 0;
            }
            else if (goldAmount > currentUser.Gold)
            {
                goldAmount = currentUser.Gold;
                nudOfferGold.Value = currentUser.Gold;
            }

            try
            {
                // Obter oferta anterior para restaurar o gold se necessário
                var previousGoldOffer = tradeController.GetMyGoldOffer();
                
                // Restaurar gold da oferta anterior
                if (previousGoldOffer > 0)
                {
                    currentUser.Gold += previousGoldOffer;
                }
                
                // Descontar o novo valor de gold ofertado
                if (goldAmount > 0)
                {
                    currentUser.Gold -= goldAmount;
                }

                // Enviar atualização da oferta com o novo valor de gold
                await tradeController.UpdateMyOfferAsync(tradeController.GetMyOffer(), goldAmount);
                
                // Atualizar display do gold
                UpdateGoldDisplay();
                
                // Resetar aceitação
                ResetAcceptance();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro ao atualizar oferta de gold: {ex.Message}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private Point? FindFirstFreePosition(List<Item> items, Item itemToPlace)
        {
            var testItem = new Item
            {
                Name = itemToPlace.Name,
                Width = itemToPlace.Width,
                Height = itemToPlace.Height
            };

            for (int y = 0; y <= GridRows - testItem.Height; y++)
            {
                for (int x = 0; x <= GridCols - testItem.Width; x++)
                {
                    if (CanPlaceItem(items, testItem, x, y))
                        return new Point(x, y);
                }
            }

            return null; // sem posi��o dispon�vel
        }


        private bool CanPlaceItem(List<Item> items, Item itemToPlace, int x, int y)
        {
            if (x + itemToPlace.Width > GridCols || y + itemToPlace.Height > GridRows)
                return false;

            foreach (var item in items)
            {
                bool noOverlap = x + itemToPlace.Width <= item.X ||
                                 x >= item.X + item.Width ||
                                 y + itemToPlace.Height <= item.Y ||
                                 y >= item.Y + item.Height;
                if (!noOverlap)
                    return false;
            }

            return true;
        }

        private async Task TryFinalizeTradeAsync()
        {
            if (!userAccepted || !partnerAccepted)
                return;

            var currentUser = tradeController.GetCurrentUser();
            var partner = tradeController.GetPartner();
            var myOffer = tradeController.GetMyOffer();
            var partnerOffer = tradeController.GetPartnerOffer();

            if (currentUser == null || partner == null)
            {
                MessageBox.Show("Erro: Informações de usuário não disponíveis.", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                ResetAcceptance();
                return;
            }

            if (!CanPlaceAllItems(partner.Inventory.ToList(), myOffer.ToList()) ||
                !CanPlaceAllItems(currentUser.Inventory.ToList(), partnerOffer.ToList()))
            {
                MessageBox.Show("Não há espaço suficiente no inventário para realizar a troca.",
                                "Erro de espaço", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                ResetAcceptance();
                return;
            }

            if (currentUser.Gold < (int)nudOfferGold.Value)
            {
                MessageBox.Show("Você não possui gold suficiente.", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                ResetAcceptance();
                return;
            }

            // Finaliza a troca
            await tradeController.CompleteTradeAsync();
            ResetAcceptance();
            DrawAll();
        }

        private bool CanPlaceAllItems(List<Item> inventory, List<Item> itemsToPlace)
        {
            List<Item> tempInventory = new List<Item>(inventory);
            foreach (var item in itemsToPlace)
            {
                var tempItem = new Item
                {
                    Name = item.Name,
                    Quantity = item.Quantity,
                    Color = item.Color,
                    Width = item.Width,
                    Height = item.Height
                };

                bool placed = false;
                for (int y = 0; y <= GridRows - tempItem.Height; y++)
                {
                    for (int x = 0; x <= GridCols - tempItem.Width; x++)
                    {
                        if (CanPlaceItem(tempInventory, tempItem, x, y))
                        {
                            tempItem.X = x;
                            tempItem.Y = y;
                            tempInventory.Add(tempItem);
                            placed = true;
                            break;
                        }
                    }
                    if (placed) break;
                }
                if (!placed) return false;
            }
            return true;
        }

        private void UpdateGoldDisplay()
        {
            var currentUser = tradeController.GetCurrentUser();
            if (currentUser != null)
            {
                // Gold disponível = Gold total - Gold ofertado
                var myGoldOffer = tradeController.GetMyGoldOffer();
                var availableGold = currentUser.Gold;
                
                labelUserGold.Text = $"Gold: {availableGold} (Ofertado: {myGoldOffer})";
                
                // O máximo que pode ofertar é o gold total disponível + o que já está ofertado
                nudOfferGold.Maximum = availableGold + myGoldOffer;

                // Se o valor do NumericUpDown for maior que o gold disponível total, ajusta
                if (nudOfferGold.Value > nudOfferGold.Maximum)
                    nudOfferGold.Value = nudOfferGold.Maximum;
            }
            else
            {
                labelUserGold.Text = "Gold: 0";
                nudOfferGold.Maximum = 0;
                nudOfferGold.Value = 0;
            }

            // Atualizar também o valor atual da oferta de gold baseado no TradeController
            var currentOfferValue = tradeController.GetMyGoldOffer();
            if (nudOfferGold.Value != currentOfferValue)
            {
                nudOfferGold.Value = currentOfferValue;
            }

            // Atualizar display da oferta de gold do parceiro
            var partnerGoldOffer = tradeController.GetPartnerGoldOffer();
            labelPartnerGoldOffer.Text = $"Parceiro oferece: {partnerGoldOffer} Gold";
            
            // Debug temporário
            Console.WriteLine($"DEBUG: Partner Gold Offer = {partnerGoldOffer}");
            System.Diagnostics.Debug.WriteLine($"DEBUG: Partner Gold Offer = {partnerGoldOffer}");
        }

        private void RestoreOfferedGold()
        {
            var currentUser = tradeController.GetCurrentUser();
            if (currentUser == null) return;

            var offeredGold = tradeController.GetMyGoldOffer();
            if (offeredGold > 0)
            {
                currentUser.Gold += offeredGold;
            }
        }

        private void LoadItemImages()
        {
            try
            {
                if (File.Exists("sword1.png"))
                    itemImages["Sword"] = Image.FromFile("sword1.png");
                if (File.Exists("armor1.png"))
                    itemImages["Armor"] = Image.FromFile("armor1.png");
                if (File.Exists("helm1.png"))
                    itemImages["Helm"] = Image.FromFile("helm1.png");
            }
            catch (Exception)
            {
                // Se as imagens não existirem, usar cores como fallback
            }
        }
    }
}
