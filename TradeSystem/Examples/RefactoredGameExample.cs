using System;
using System.Windows.Forms;
using TradeSystem.Controllers;
using TradeSystem.Interfaces;
using TradeSystem.Services;
using TradeSystem.Models;

namespace TradeSystem.Examples
{
    /// <summary>
    /// Exemplo de como usar o sistema refatorado
    /// </summary>
    public partial class RefactoredGameExample : Form
    {
        private readonly GameController _gameController;
        private readonly TradeController _tradeController;
        private readonly ILogger _logger;

        public RefactoredGameExample()
        {
            InitializeComponent();
            
            // Obter serviços do container
            var gameStateManager = ServiceLocator.GetService<IGameStateManager>();
            var webSocketClient = ServiceLocator.GetService<IWebSocketClient>();
            var tradeService = ServiceLocator.GetService<ITradeService>();
            _logger = ServiceLocator.GetService<ILogger>();

            // Criar controllers
            _gameController = new GameController(gameStateManager, webSocketClient, _logger);
            _tradeController = new TradeController(tradeService, webSocketClient, _logger);

            // Registrar eventos
            RegisterEventHandlers();
        }

        private void RegisterEventHandlers()
        {
            // Eventos de conexão
            _gameController.OnConnectionEstablished += OnConnectionEstablished;
            _gameController.OnConnectionLost += OnConnectionLost;
            
            // Eventos de usuário
            _gameController.OnUserLogin += OnUserLogin;
            _gameController.OnUserLogout += OnUserLogout;
            
            // Eventos de jogadores
            _gameController.OnPlayerJoined += OnPlayerJoined;
            _gameController.OnPlayerLeft += OnPlayerLeft;
            _gameController.OnPlayersUpdated += OnPlayersUpdated;
            
            // Eventos de trade
            _tradeController.OnTradeInviteReceived += OnTradeInviteReceived;
            _tradeController.OnTradeStartedFromServer += OnTradeStartedFromServer;
            _tradeController.OnTradeStarted += OnTradeStarted;
            _tradeController.OnTradeCanceled += OnTradeCanceled;
            _tradeController.OnTradeCompleted += OnTradeCompleted;
            _tradeController.OnOfferUpdated += OnOfferUpdated;
            _tradeController.OnTradeError += OnTradeError;
        }

        private async void btnConnect_Click(object sender, EventArgs e)
        {
            try
            {
                btnConnect.Enabled = false;
                await _gameController.ConnectAsync("ws://localhost:5102/ws");
                UpdateUI();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro ao conectar: {ex.Message}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                btnConnect.Enabled = true;
            }
        }

        private async void btnLogin_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtUsername.Text))
            {
                MessageBox.Show("Digite um nome de usuário", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                btnLogin.Enabled = false;
                await _gameController.LoginAsync(txtUsername.Text);
                UpdateUI();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro ao fazer login: {ex.Message}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
                btnLogin.Enabled = true;
            }
        }

        private async void btnDisconnect_Click(object sender, EventArgs e)
        {
            try
            {
                await _gameController.DisconnectAsync();
                UpdateUI();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro ao desconectar: {ex.Message}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private async void btnSendTradeRequest_Click(object sender, EventArgs e)
        {
            await SendTradeRequestToSelectedPlayer();
        }

        // Método de teste para simular o início de um trade
        private async void btnTestTrade_Click(object sender, EventArgs e)
        {
            if (_gameController.CurrentUser == null)
            {
                MessageBox.Show("Você precisa estar logado para testar o trade.", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                // Simular o início de um trade
                var tradeId = new Random().Next(1000, 9999);
                var players = new[] { _gameController.CurrentUser.PlayerInfo.Name, "TestPartner" };
                
                // Disparar o evento como se viesse do servidor
                await Task.Run(() => OnTradeStartedFromServer(tradeId, players));
                
                _logger.LogInfo("Trade de teste iniciado");
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro ao iniciar trade de teste: {ex.Message}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // Event handlers
        private void OnConnectionEstablished(string connectionId)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<string>(OnConnectionEstablished), connectionId);
                return;
            }

            lblStatus.Text = $"Conectado (ID: {connectionId})";
            UpdateUI();
        }

        private void OnConnectionLost(string reason)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<string>(OnConnectionLost), reason);
                return;
            }

            lblStatus.Text = $"Desconectado: {reason}";
            UpdateUI();
        }

        private void OnUserLogin(User user)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<User>(OnUserLogin), user);
                return;
            }

            lblCurrentUser.Text = $"Usuário: {user.PlayerInfo.Name}";
            UpdateUI();
        }

        private void OnUserLogout()
        {
            if (InvokeRequired)
            {
                Invoke(new Action(OnUserLogout));
                return;
            }

            lblCurrentUser.Text = "Usuário: Nenhum";
            UpdateUI();
        }

        private void OnPlayerJoined(PlayerInfo player)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<PlayerInfo>(OnPlayerJoined), player);
                return;
            }

            _logger.LogInfo($"Jogador entrou: {player.Name}");
            UpdatePlayersList();
        }

        private void OnPlayerLeft(string playerName)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<string>(OnPlayerLeft), playerName);
                return;
            }

            _logger.LogInfo($"Jogador saiu: {playerName}");
            UpdatePlayersList();
        }

        private void OnPlayersUpdated(System.Collections.Generic.List<PlayerInfo> players)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<System.Collections.Generic.List<PlayerInfo>>(OnPlayersUpdated), players);
                return;
            }

            UpdatePlayersList();
        }

        private void OnTradeInviteReceived(string fromPlayer)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<string>(OnTradeInviteReceived), fromPlayer);
                return;
            }

            var result = MessageBox.Show(
                $"Você recebeu uma solicitação de trade de {fromPlayer}. Aceitar?",
                "Solicitação de Trade",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (result == DialogResult.Yes)
            {
                Task.Run(async () =>
                {
                    try
                    {
                        await _tradeController.AcceptTradeRequestAsync(fromPlayer);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError($"Erro ao aceitar trade: {ex.Message}");
                    }
                });
            }
        }

        private void OnTradeStartedFromServer(int tradeId, string[] players)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<int, string[]>(OnTradeStartedFromServer), tradeId, players);
                return;
            }

            _logger.LogInfo($"Trade iniciado pelo servidor - ID: {tradeId}, Jogadores: {string.Join(", ", players)}");
            
            // Tentar criar uma sessão de trade com dados simulados para teste
            try
            {
                var currentUser = _gameController.CurrentUser;
                if (currentUser != null)
                {
                    // Para teste, vamos criar um usuário parceiro fictício
                    var partnerName = players.FirstOrDefault(p => p != currentUser.PlayerInfo.Name) ?? "Partner";
                    var partnerPlayerInfo = new PlayerInfo { Name = partnerName };
                    var partner = new User(partnerPlayerInfo);

                    // Criar a sessão de trade
                    Task.Run(async () =>
                    {
                        try
                        {
                            await _tradeController.CreateTradeSessionAsync(tradeId, currentUser, partner);
                            
                            // Abrir a janela de trade no thread da UI
                            Invoke(new Action(() =>
                            {
                                var tradeWindow = new TradeWindow(_tradeController);
                                tradeWindow.Show();
                            }));
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError($"Erro ao criar sessão de trade: {ex.Message}");
                        }
                    });
                }
            }
            catch (Exception ex)
            {
                _logger.LogError($"Erro ao processar trade iniciado pelo servidor: {ex.Message}");
                MessageBox.Show($"Erro ao processar trade: {ex.Message}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void OnTradeStarted()
        {
            if (InvokeRequired)
            {
                Invoke(new Action(OnTradeStarted));
                return;
            }

            lblTradeStatus.Text = "Trade ativo";
        }

        private void OnTradeCanceled()
        {
            if (InvokeRequired)
            {
                Invoke(new Action(OnTradeCanceled));
                return;
            }

            lblTradeStatus.Text = "Trade cancelado";
        }

        private void OnTradeCompleted()
        {
            if (InvokeRequired)
            {
                Invoke(new Action(OnTradeCompleted));
                return;
            }

            lblTradeStatus.Text = "Trade concluído";
        }

        private void OnOfferUpdated(System.Collections.Generic.IReadOnlyList<Item> myOffer, int myGold, 
                                  System.Collections.Generic.IReadOnlyList<Item> partnerOffer, int partnerGold)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<System.Collections.Generic.IReadOnlyList<Item>, int, 
                       System.Collections.Generic.IReadOnlyList<Item>, int>(OnOfferUpdated), 
                       myOffer, myGold, partnerOffer, partnerGold);
                return;
            }

            lblTradeStatus.Text = $"Ofertas atualizadas - Meu: {myOffer.Count} itens, {myGold} ouro | " +
                                 $"Parceiro: {partnerOffer.Count} itens, {partnerGold} ouro";
        }

        private void OnTradeError(int tradeId, string error, string message)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<int, string, string>(OnTradeError), tradeId, error, message);
                return;
            }

            _logger.LogError($"Erro no trade {tradeId}: {error} - {message}");
            lblTradeStatus.Text = $"Erro no trade: {error}";
            
            MessageBox.Show($"Erro no trade:\n\nTipo: {error}\nMensagem: {message}", 
                           "Erro de Trade", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        private void UpdateUI()
        {
            btnConnect.Enabled = !_gameController.IsConnected;
            btnDisconnect.Enabled = _gameController.IsConnected;
            btnLogin.Enabled = _gameController.CanLogin();
            txtUsername.Enabled = !_gameController.IsLoggedIn;
            btnSendTradeRequest.Enabled = _gameController.IsLoggedIn && listPlayers.SelectedItem != null;
        }

        private void UpdatePlayersList()
        {
            // Salvar seleção atual se existir
            string? selectedPlayer = null;
            if (listPlayers.SelectedItem != null)
            {
                selectedPlayer = listPlayers.SelectedItem.ToString();
            }

            listPlayers.Items.Clear();
            
            var otherPlayers = _gameController.GetPlayersExceptCurrent();
            foreach (var player in otherPlayers)
            {
                listPlayers.Items.Add(player.Name);
            }
            
            // Restaurar seleção se o jogador ainda estiver na lista
            if (!string.IsNullOrEmpty(selectedPlayer))
            {
                for (int i = 0; i < listPlayers.Items.Count; i++)
                {
                    if (listPlayers.Items[i].ToString() == selectedPlayer)
                    {
                        listPlayers.SelectedIndex = i;
                        break;
                    }
                }
            }
            
            lblPlayerCount.Text = $"Jogadores online: {_gameController.GetPlayerCount()}";
            UpdateUI();
        }

        private void listPlayers_SelectedIndexChanged(object sender, EventArgs e)
        {
            UpdateUI();
        }

        private async void listPlayers_DoubleClick(object sender, EventArgs e)
        {
            if (listPlayers.SelectedItem != null)
            {
                await SendTradeRequestToSelectedPlayer();
            }
        }

        private async Task SendTradeRequestToSelectedPlayer()
        {
            if (listPlayers.SelectedItem == null)
            {
                MessageBox.Show("Selecione um jogador para enviar solicitação de trade", "Aviso", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                var selectedPlayer = listPlayers.SelectedItem.ToString();
                if (!string.IsNullOrEmpty(selectedPlayer))
                {
                    await _tradeController.SendTradeRequestAsync(selectedPlayer);
                    _logger.LogInfo($"Solicitação de trade enviada para {selectedPlayer}");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Erro ao enviar solicitação de trade: {ex.Message}", "Erro", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void RefactoredGameExample_FormClosing(object sender, FormClosingEventArgs e)
        {
            Task.Run(async () =>
            {
                try
                {
                    await _gameController.DisconnectAsync();
                }
                catch (Exception ex)
                {
                    _logger.LogError($"Erro ao desconectar na saída: {ex.Message}");
                }
            });
        }
    }
}
