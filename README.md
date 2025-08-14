# PlayersTradeSystem

Um sistema de trade em tempo real desenvolvido em C# com arquitetura cliente-servidor usando WebSockets.

## 📋 Visão Geral

Este projeto implementa um sistema de trade entre jogadores com interface gráfica WinForms para o cliente e servidor ASP.NET Core com comunicação WebSocket em tempo real.

## 🏗️ Arquitetura

### Cliente (TradeSystem)
- **Framework**: .NET 8.0 Windows
- **Interface**: Windows Forms
- **Comunicação**: WebSocket Client
- **Padrão**: MVC com Dependency Injection

### Servidor (GameServer)
- **Framework**: ASP.NET Core 8.0
- **Comunicação**: WebSocket Server
- **Banco**: Entity Framework Core (In-Memory)
- **Padrão**: Clean Architecture

## 🚀 Funcionalidades

### ✅ Sistema de Trade
- Envio e aceitação de convites de trade
- Interface gráfica de drag-and-drop para itens
- Sistema de ofertas de gold
- Aceitação mútua com confirmação visual
- Transferência automática de itens e gold
- Cancelamento de trades

### ✅ Comunicação em Tempo Real
- WebSocket para comunicação bidirecional
- Eventos síncronos entre cliente e servidor
- Mensagens tipadas com JSON

### ✅ Interface de Usuário
- Grid visual de inventário
- Painéis separados para ofertas próprias e do parceiro
- Indicadores visuais de status do trade
- Controles de gold com validação

## 📁 Estrutura do Projeto

```
PlayersTradeSystem/
├── TradeSystem/                    # Cliente WinForms
│   ├── Controllers/                # Controladores de lógica
│   ├── Interfaces/                 # Contratos e interfaces
│   ├── Models/                     # Modelos de dados
│   ├── Services/                   # Serviços de negócio
│   ├── Wins/                      # Formulários Windows
│   └── Examples/                   # Exemplos de uso
├── GameServer/                     # Servidor ASP.NET Core
│   ├── Controllers/                # Controllers da API
│   ├── Handlers/                   # Handlers de WebSocket
│   ├── Models/                     # Modelos do servidor
│   ├── Services/                   # Serviços do servidor
│   └── Data/                      # Contexto do banco
└── README.md
```

## 🛠️ Tecnologias Utilizadas

- **C# 12** / **.NET 8.0**
- **Windows Forms** - Interface gráfica
- **ASP.NET Core** - Servidor web
- **WebSockets** - Comunicação em tempo real
- **Entity Framework Core** - ORM
- **System.Text.Json** - Serialização JSON
- **Dependency Injection** - Injeção de dependências

## 📦 Instalação e Execução

### Pré-requisitos
- .NET 8.0 SDK
- Visual Studio 2022 ou VS Code
- Windows (para o cliente WinForms)

### 1. Clone o repositório
```bash
git clone <repository-url>
cd PlayersTradeSystem
```

### 2. Executar o Servidor
```bash
cd GameServer
dotnet run
```
O servidor estará disponível em `https://localhost:7139`

### 3. Executar o Cliente
```bash
cd TradeSystem
dotnet run
```

## 🎮 Como Usar

### 1. Conectar ao Servidor
- Execute o cliente
- Faça login com um username
- O cliente se conectará automaticamente ao servidor

### 2. Iniciar um Trade
- Selecione um jogador online
- Clique em "Enviar Convite de Trade"
- Aguarde a aceitação do outro jogador

### 3. Fazer Ofertas
- Arraste itens do inventário para o painel de oferta
- Defina a quantidade de gold a ofertar
- Visualize as ofertas do parceiro em tempo real

### 4. Finalizar Trade
- Clique em "Aceitar" quando satisfeito com as ofertas
- Aguarde o parceiro também aceitar
- O trade será finalizado automaticamente

## 📡 Protocolo de Comunicação

### Mensagens do Cliente para Servidor
- `login` - Autenticação do usuário
- `trade_request` - Solicitar trade
- `trade_accept` - Aceitar convite
- `trade_offer_update` - Atualizar oferta
- `trade_offer_accept` - Aceitar ofertas
- `trade_cancel` - Cancelar trade

### Mensagens do Servidor para Cliente
- `login_ok` - Confirmação de login
- `players_list` - Lista de jogadores online
- `trade_invite` - Convite de trade recebido
- `trade_started` - Trade iniciado
- `trade_offer_accept` - Parceiro aceitou
- `trade_commit` - Finalização do trade
- `trade_error` - Erro no trade

## 🔧 Configuração

### Servidor (appsettings.json)
```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information"
    }
  },
  "AllowedHosts": "*"
}
```

### Cliente
A conexão WebSocket é configurada automaticamente para `ws://localhost:5012/ws`

## 🤝 Contribuição

1. Fork o projeto
2. Crie uma branch para sua feature (`git checkout -b feature/AmazingFeature`)
3. Commit suas mudanças (`git commit -m 'Add some AmazingFeature'`)
4. Push para a branch (`git push origin feature/AmazingFeature`)
5. Abra um Pull Request

## 👥 Autores

- **Desenvolvedor Principal** - *Trabalho inicial* - [lfarodrigues](https://github.com/lfarodrigues)
