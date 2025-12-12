using Microsoft.AspNetCore.SignalR;
using BattleRoyaleServer.Services;
using BattleRoyaleServer.Models;

namespace BattleRoyaleServer.Hubs
{
    public class GameHub : Hub
    {
        private readonly MatchmakingService _matchmakingService;
        private readonly GameStateService _gameStateService;
        private readonly PlayerService _playerService;
        private readonly AntiCheatService _antiCheatService;
        
        public GameHub(
            MatchmakingService matchmakingService,
            GameStateService gameStateService,
            PlayerService playerService,
            AntiCheatService antiCheatService)
        {
            _matchmakingService = matchmakingService;
            _gameStateService = gameStateService;
            _playerService = playerService;
            _antiCheatService = antiCheatService;
        }
        
        public override async Task OnConnectedAsync()
        {
            Console.WriteLine($"Client connected: {Context.ConnectionId}");
            await base.OnConnectedAsync();
        }
        
        public override async Task OnDisconnectedAsync(Exception exception)
        {
            var player = _playerService.GetPlayerByConnection(Context.ConnectionId);
            if (player != null)
            {
                // Remove from matchmaking queue
                _matchmakingService.RemovePlayerFromQueue(player.Id);
                
                // Remove from any active match
                var activeMatches = _gameStateService.GetAllActiveMatches();
                foreach (var match in activeMatches)
                {
                    if (match.Players.Any(p => p.Id == player.Id))
                    {
                        _gameStateService.RemovePlayerFromMatch(match.Id, player.Id);
                        break;
                    }
                }
                
                // Remove player
                _playerService.RemovePlayer(player.Id);
            }
            
            Console.WriteLine($"Client disconnected: {Context.ConnectionId}");
            await base.OnDisconnectedAsync(exception);
        }
        
        // Player Management
        public async Task<string> JoinLobby(string username)
        {
            try
            {
                var player = await _playerService.CreatePlayer(Context.ConnectionId, username);
                
                await Groups.AddToGroupAsync(Context.ConnectionId, "Lobby");
                await Clients.Caller.SendAsync("JoinedLobby", player.Id);
                await Clients.Group("Lobby").SendAsync("PlayerJoinedLobby", player.Username);
                
                return player.Id;
            }
            catch (Exception ex)
            {
                await Clients.Caller.SendAsync("Error", $"Failed to join lobby: {ex.Message}");
                return null;
            }
        }
        
        public async Task LeaveLobby()
        {
            var player = _playerService.GetPlayerByConnection(Context.ConnectionId);
            if (player != null)
            {
                await Groups.RemoveFromGroupAsync(Context.ConnectionId, "Lobby");
                await Clients.Group("Lobby").SendAsync("PlayerLeftLobby", player.Username);
                _playerService.RemovePlayer(player.Id);
            }
        }
        
        // Matchmaking
        public async Task JoinMatchmaking()
        {
            var player = _playerService.GetPlayerByConnection(Context.ConnectionId);
            if (player == null)
            {
                await Clients.Caller.SendAsync("Error", "Player not found");
                return;
            }
            
            var success = await _matchmakingService.AddPlayerToQueue(player);
            if (success)
            {
                _playerService.UpdatePlayerState(player.Id, PlayerState.InQueue);
                await Clients.Caller.SendAsync("JoinedMatchmaking");
                await Clients.Caller.SendAsync("MatchmakingStatus", $"In queue... ({_matchmakingService.GetQueueSize()} players)");
            }
            else
            {
                await Clients.Caller.SendAsync("Error", "Failed to join matchmaking");
            }
        }
        
        public async Task LeaveMatchmaking()
        {
            var player = _playerService.GetPlayerByConnection(Context.ConnectionId);
            if (player != null)
            {
                _matchmakingService.RemovePlayerFromQueue(player.Id);
                _playerService.UpdatePlayerState(player.Id, PlayerState.Lobby);
                await Clients.Caller.SendAsync("LeftMatchmaking");
            }
        }
        
        // Game Actions
        public async Task UpdatePosition(string matchId, float x, float y, float z)
        {
            var player = _playerService.GetPlayerByConnection(Context.ConnectionId);
            if (player == null) return;
            
            var position = new Vector3(x, y, z);
            var success = _gameStateService.UpdatePlayerPosition(matchId, player.Id, position);
            
            if (success)
            {
                // Broadcast position to nearby players
                var nearbyPlayers = _playerService.GetNearbyPlayers(player.Id, 100f);
                foreach (var nearbyPlayer in nearbyPlayers)
                {
                    await Clients.Client(nearbyPlayer.ConnectionId).SendAsync("PlayerMoved", player.Id, x, y, z);
                }
            }
            else
            {
                // Position update failed (possibly anti-cheat violation)
                await Clients.Caller.SendAsync("PositionRejected", "Invalid position update");
            }
        }
        
        public async Task FireWeapon(string matchId, string targetId, float damage, bool isHeadshot)
        {
            var player = _playerService.GetPlayerByConnection(Context.ConnectionId);
            if (player == null) return;
            
            var success = _gameStateService.ProcessPlayerShot(matchId, player.Id, targetId, damage, isHeadshot);
            
            if (success)
            {
                // Notify target of damage
                var target = _playerService.GetPlayer(targetId);
                if (target != null)
                {
                    await Clients.Client(target.ConnectionId).SendAsync("TookDamage", damage, player.Id);
                    
                    // Check if target died
                    if (target.Health <= 0)
                    {
                        await Clients.Client(target.ConnectionId).SendAsync("PlayerDied", player.Id);
                        await Clients.Caller.SendAsync("PlayerKilled", targetId);
                    }
                }
                
                // Broadcast shot to nearby players
                var nearbyPlayers = _playerService.GetNearbyPlayers(player.Id, 200f);
                foreach (var nearbyPlayer in nearbyPlayers)
                {
                    await Clients.Client(nearbyPlayer.ConnectionId).SendAsync("WeaponFired", player.Id);
                }
            }
            else
            {
                await Clients.Caller.SendAsync("ShotRejected", "Invalid shot");
            }
        }
        
        public async Task UseItem(string matchId, string itemId)
        {
            var player = _playerService.GetPlayerByConnection(Context.ConnectionId);
            if (player == null) return;
            
            // Process item usage
            // This would involve inventory validation and item effects
            
            await Clients.Caller.SendAsync("ItemUsed", itemId);
        }
        
        public async Task PickupItem(string matchId, string itemId, float x, float y, float z)
        {
            var player = _playerService.GetPlayerByConnection(Context.ConnectionId);
            if (player == null) return;
            
            // Validate pickup distance
            var itemPosition = new Vector3(x, y, z);
            var distance = player.Position.Distance(itemPosition);
            
            if (distance <= 5f) // Max pickup range
            {
                // Process item pickup
                await Clients.Caller.SendAsync("ItemPickedUp", itemId);
                
                // Remove item from world for nearby players
                var nearbyPlayers = _playerService.GetNearbyPlayers(player.Id, 50f);
                foreach (var nearbyPlayer in nearbyPlayers)
                {
                    await Clients.Client(nearbyPlayer.ConnectionId).SendAsync("ItemRemoved", itemId);
                }
            }
            else
            {
                await Clients.Caller.SendAsync("PickupFailed", "Item too far away");
            }
        }
        
        // Voice Chat
        public async Task SendVoiceData(byte[] audioData)
        {
            var player = _playerService.GetPlayerByConnection(Context.ConnectionId);
            if (player == null) return;
            
            // Send voice data to nearby players
            var nearbyPlayers = _playerService.GetNearbyPlayers(player.Id, 50f); // Voice range
            
            foreach (var nearbyPlayer in nearbyPlayers)
            {
                await Clients.Client(nearbyPlayer.ConnectionId).SendAsync("ReceiveVoiceData", audioData, player.Id);
            }
        }
        
        // Chat
        public async Task SendChatMessage(string message)
        {
            var player = _playerService.GetPlayerByConnection(Context.ConnectionId);
            if (player == null) return;
            
            // Basic chat filtering
            if (string.IsNullOrWhiteSpace(message) || message.Length > 200)
            {
                await Clients.Caller.SendAsync("Error", "Invalid message");
                return;
            }
            
            // Broadcast to nearby players or team
            var nearbyPlayers = _playerService.GetNearbyPlayers(player.Id, 100f);
            
            foreach (var nearbyPlayer in nearbyPlayers)
            {
                await Clients.Client(nearbyPlayer.ConnectionId).SendAsync("ChatMessage", player.Username, message);
            }
        }
        
        // Admin Commands
        public async Task ForceStartMatch()
        {
            // This would require admin authentication
            _matchmakingService.ProcessMatchmaking(null, null);
            await Clients.All.SendAsync("AdminMessage", "Match force started");
        }
        
        public async Task GetServerStats()
        {
            var stats = new
            {
                OnlinePlayers = _playerService.GetOnlinePlayerCount(),
                ActiveMatches = _gameStateService.GetAllActiveMatches().Count,
                QueueSize = _matchmakingService.GetQueueSize()
            };
            
            await Clients.Caller.SendAsync("ServerStats", stats);
        }
        
        // Player Stats
        public async Task GetPlayerStats(string playerId = null)
        {
            var player = _playerService.GetPlayerByConnection(Context.ConnectionId);
            if (player == null) return;
            
            var targetId = playerId ?? player.Id;
            var stats = await _playerService.GetPlayerStats(targetId);
            
            await Clients.Caller.SendAsync("PlayerStats", stats);
        }
        
        public async Task GetLeaderboard()
        {
            var leaderboard = _playerService.GetLeaderboard(10);
            await Clients.Caller.SendAsync("Leaderboard", leaderboard);
        }
        
        // Error Handling
        private async Task SendError(string message)
        {
            await Clients.Caller.SendAsync("Error", message);
        }
    }
}