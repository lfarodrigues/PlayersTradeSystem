namespace TradeSystem.Examples
{
    partial class RefactoredGameExample
    {
        private System.ComponentModel.IContainer components = null;
        private Button btnConnect;
        private Button btnDisconnect;
        private Button btnLogin;
        private Button btnSendTradeRequest;
        private Button btnTestTrade;
        private TextBox txtUsername;
        private ListBox listPlayers;
        private Label lblStatus;
        private Label lblCurrentUser;
        private Label lblPlayerCount;
        private Label lblTradeStatus;
        private GroupBox groupConnection;
        private GroupBox groupPlayers;
        private GroupBox groupTrade;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.btnConnect = new Button();
            this.btnDisconnect = new Button();
            this.btnLogin = new Button();
            this.btnSendTradeRequest = new Button();
            this.btnTestTrade = new Button();
            this.txtUsername = new TextBox();
            this.listPlayers = new ListBox();
            this.lblStatus = new Label();
            this.lblCurrentUser = new Label();
            this.lblPlayerCount = new Label();
            this.lblTradeStatus = new Label();
            this.groupConnection = new GroupBox();
            this.groupPlayers = new GroupBox();
            this.groupTrade = new GroupBox();
            this.groupConnection.SuspendLayout();
            this.groupPlayers.SuspendLayout();
            this.groupTrade.SuspendLayout();
            this.SuspendLayout();
            
            // groupConnection
            this.groupConnection.Controls.Add(this.btnConnect);
            this.groupConnection.Controls.Add(this.btnDisconnect);
            this.groupConnection.Controls.Add(this.btnLogin);
            this.groupConnection.Controls.Add(this.txtUsername);
            this.groupConnection.Controls.Add(this.lblStatus);
            this.groupConnection.Controls.Add(this.lblCurrentUser);
            this.groupConnection.Location = new Point(12, 12);
            this.groupConnection.Name = "groupConnection";
            this.groupConnection.Size = new Size(360, 120);
            this.groupConnection.TabIndex = 0;
            this.groupConnection.TabStop = false;
            this.groupConnection.Text = "Conexão";
            
            // btnConnect
            this.btnConnect.Location = new Point(6, 22);
            this.btnConnect.Name = "btnConnect";
            this.btnConnect.Size = new Size(75, 23);
            this.btnConnect.TabIndex = 0;
            this.btnConnect.Text = "Conectar";
            this.btnConnect.UseVisualStyleBackColor = true;
            this.btnConnect.Click += new EventHandler(this.btnConnect_Click);
            
            // btnDisconnect
            this.btnDisconnect.Location = new Point(87, 22);
            this.btnDisconnect.Name = "btnDisconnect";
            this.btnDisconnect.Size = new Size(75, 23);
            this.btnDisconnect.TabIndex = 1;
            this.btnDisconnect.Text = "Desconectar";
            this.btnDisconnect.UseVisualStyleBackColor = true;
            this.btnDisconnect.Click += new EventHandler(this.btnDisconnect_Click);
            
            // txtUsername
            this.txtUsername.Location = new Point(6, 51);
            this.txtUsername.Name = "txtUsername";
            this.txtUsername.PlaceholderText = "Nome de usuário";
            this.txtUsername.Size = new Size(156, 23);
            this.txtUsername.TabIndex = 2;
            
            // btnLogin
            this.btnLogin.Location = new Point(168, 51);
            this.btnLogin.Name = "btnLogin";
            this.btnLogin.Size = new Size(75, 23);
            this.btnLogin.TabIndex = 3;
            this.btnLogin.Text = "Login";
            this.btnLogin.UseVisualStyleBackColor = true;
            this.btnLogin.Click += new EventHandler(this.btnLogin_Click);
            
            // lblStatus
            this.lblStatus.AutoSize = true;
            this.lblStatus.Location = new Point(6, 80);
            this.lblStatus.Name = "lblStatus";
            this.lblStatus.Size = new Size(87, 15);
            this.lblStatus.TabIndex = 4;
            this.lblStatus.Text = "Status: Desconectado";
            
            // lblCurrentUser
            this.lblCurrentUser.AutoSize = true;
            this.lblCurrentUser.Location = new Point(6, 95);
            this.lblCurrentUser.Name = "lblCurrentUser";
            this.lblCurrentUser.Size = new Size(84, 15);
            this.lblCurrentUser.TabIndex = 5;
            this.lblCurrentUser.Text = "Usuário: Nenhum";
            
            // groupPlayers
            this.groupPlayers.Controls.Add(this.listPlayers);
            this.groupPlayers.Controls.Add(this.lblPlayerCount);
            this.groupPlayers.Location = new Point(12, 138);
            this.groupPlayers.Name = "groupPlayers";
            this.groupPlayers.Size = new Size(360, 200);
            this.groupPlayers.TabIndex = 1;
            this.groupPlayers.TabStop = false;
            this.groupPlayers.Text = "Jogadores";
            
            // listPlayers
            this.listPlayers.FormattingEnabled = true;
            this.listPlayers.ItemHeight = 15;
            this.listPlayers.Location = new Point(6, 37);
            this.listPlayers.Name = "listPlayers";
            this.listPlayers.SelectionMode = SelectionMode.One;
            this.listPlayers.Size = new Size(348, 139);
            this.listPlayers.TabIndex = 0;
            this.listPlayers.SelectedIndexChanged += new EventHandler(this.listPlayers_SelectedIndexChanged);
            this.listPlayers.DoubleClick += new EventHandler(this.listPlayers_DoubleClick);
            
            // lblPlayerCount
            this.lblPlayerCount.AutoSize = true;
            this.lblPlayerCount.Location = new Point(6, 19);
            this.lblPlayerCount.Name = "lblPlayerCount";
            this.lblPlayerCount.Size = new Size(107, 15);
            this.lblPlayerCount.TabIndex = 1;
            this.lblPlayerCount.Text = "Jogadores online: 0";
            
            // groupTrade
            this.groupTrade.Controls.Add(this.btnSendTradeRequest);
            this.groupTrade.Controls.Add(this.btnTestTrade);
            this.groupTrade.Controls.Add(this.lblTradeStatus);
            this.groupTrade.Location = new Point(12, 344);
            this.groupTrade.Name = "groupTrade";
            this.groupTrade.Size = new Size(360, 110);
            this.groupTrade.TabIndex = 2;
            this.groupTrade.TabStop = false;
            this.groupTrade.Text = "Trade";
            
            // btnSendTradeRequest
            this.btnSendTradeRequest.Location = new Point(6, 22);
            this.btnSendTradeRequest.Name = "btnSendTradeRequest";
            this.btnSendTradeRequest.Size = new Size(120, 23);
            this.btnSendTradeRequest.TabIndex = 0;
            this.btnSendTradeRequest.Text = "Solicitar Trade";
            this.btnSendTradeRequest.UseVisualStyleBackColor = true;
            this.btnSendTradeRequest.Click += new EventHandler(this.btnSendTradeRequest_Click);
            
            // btnTestTrade
            this.btnTestTrade.Location = new Point(132, 22);
            this.btnTestTrade.Name = "btnTestTrade";
            this.btnTestTrade.Size = new Size(120, 23);
            this.btnTestTrade.TabIndex = 1;
            this.btnTestTrade.Text = "Testar Trade";
            this.btnTestTrade.UseVisualStyleBackColor = true;
            this.btnTestTrade.Click += new EventHandler(this.btnTestTrade_Click);
            
            // lblTradeStatus
            this.lblTradeStatus.AutoSize = true;
            this.lblTradeStatus.Location = new Point(6, 51);
            this.lblTradeStatus.Name = "lblTradeStatus";
            this.lblTradeStatus.Size = new Size(98, 15);
            this.lblTradeStatus.TabIndex = 2;
            this.lblTradeStatus.Text = "Status: Nenhum trade";
            
            // RefactoredGameExample
            this.AutoScaleDimensions = new SizeF(7F, 15F);
            this.AutoScaleMode = AutoScaleMode.Font;
            this.ClientSize = new Size(384, 466);
            this.Controls.Add(this.groupTrade);
            this.Controls.Add(this.groupPlayers);
            this.Controls.Add(this.groupConnection);
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.Name = "RefactoredGameExample";
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Text = "Trade System - Exemplo Refatorado";
            this.FormClosing += new FormClosingEventHandler(this.RefactoredGameExample_FormClosing);
            this.groupConnection.ResumeLayout(false);
            this.groupConnection.PerformLayout();
            this.groupPlayers.ResumeLayout(false);
            this.groupPlayers.PerformLayout();
            this.groupTrade.ResumeLayout(false);
            this.groupTrade.PerformLayout();
            this.ResumeLayout(false);
        }
    }
}
