using BattleRoyaleServer.Models;
using System.Collections.Concurrent;

namespace BattleRoyaleServer.Services
{
    public class PlayerService
    {
        private readonly ConcurrentDictionary<string, Player> _onlinePlayers = new();
        private readonly ConcurrentDictionary<string, string> _connectionToPlayer = new();
        
        public async Task<Player> CreatePlayer(string connectionId, string username)
        {
            var player = new Player
            {
                Id = Guid.NewGuid().ToString(),
                Username = username,
                ConnectionId = connectionId,
                State = PlayerState.Lobby,
                Health = 100f,
                IsAlive = true,
                LastUpdate = DateTime.UtcNow,
                Stats = new PlayerStats()
            };
            
            _onlinePlayers[player.Id] = player;
            _connectionToPlayer[connectionId] = player.Id;
            
            Console.WriteLine($"Player created: {username} ({player.Id})");
            
            return player;
        }
        
        public Player GetPlayer(string playerId)
        {
            _onlinePlayers.TryGetValue(playerId, out var player);
            return player;
        }
        
        public Player GetPlayerByConnection(string connectionId)
        {
            if (_connectionToPlayer.TryGetValue(connectionId, out var playerId))
            {
                return GetPlayer(playerId);
            }
            return null;
        }
        
        public List<Player> GetAllOnlinePlayers()
        {
            return _onlinePlayers.Values.ToList();
        }
        
        public List<Player> GetPlayersInLobby()
        {
            return _onlinePlayers.Values
                .Where(p => p.State == PlayerState.Lobby)
                .ToList();
        }
        
        public bool UpdatePlayerState(string playerId, PlayerState newState)
        {
            if (_onlinePlayers.TryGetValue(playerId, out var player))
            {
                player.State = newState;
                player.LastUpdate = DateTime.UtcNow;
                return true;
            }
            return false;
        }
        
        public bool UpdatePlayerPosition(string playerId, Vector3 position)
        {
            if (_onlinePlayers.TryGetValue(playerId, out var player))
            {
                player.Position = position;
                player.LastUpdate = DateTime.UtcNow;
                return true;
            }
            return false;
        }
        
        public bool UpdatePlayerHealth(string playerId, float health)
        {
            if (_onlinePlayers.TryGetValue(playerId, out var player))
            {
                player.Health = Math.Max(0, Math.Min(100, health));
                player.IsAlive = player.Health > 0;
                player.LastUpdate = DateTime.UtcNow;
                return true;
            }
            return false;
        }
        
        public void RemovePlayer(string playerId)
        {
            if (_onlinePlayers.TryRemove(playerId, out var player))
            {
                _connectionToPlayer.TryRemove(player.ConnectionId, out _);
                Console.WriteLine($"Player removed: {player.Username} ({playerId})");
            }
        }
        
        public void RemovePlayerByConnection(string connectionId)
        {
            if (_connectionToPlayer.TryGetValue(connectionId, out var playerId))
            {
                RemovePlayer(playerId);
            }
        }
        
        public async Task<PlayerStats> GetPlayerStats(string playerId)
        {
            var player = GetPlayer(playerId);
            return player?.Stats ?? new PlayerStats();
        }
        
        public async Task UpdatePlayerStats(string playerId, PlayerStats stats)
        {
            if (_onlinePlayers.TryGetValue(playerId, out var player))
            {
                player.Stats = stats;
                
                // Save to database
                // await _database.SavePlayerStats(playerId, stats);
            }
        }
        
        public List<Player> GetLeaderboard(int count = 10)
        {
            return _onlinePlayers.Values
                .OrderByDescending(p => p.Stats.Wins)
                .ThenByDescending(p => p.Stats.Kills)
                .Take(count)
                .ToList();
        }
        
        public bool IsPlayerOnline(string playerId)
        {
            return _onlinePlayers.ContainsKey(playerId);
        }
        
        public int GetOnlinePlayerCount()
        {
            return _onlinePlayers.Count;
        }
        
        public List<Player> GetNearbyPlayers(string playerId, float radius)
        {
            var player = GetPlayer(playerId);
            if (player == null) return new List<Player>();
            
            return _onlinePlayers.Values
                .Where(p => p.Id != playerId && 
                           p.Position.Distance(player.Position) <= radius)
                .ToList();
        }
        
        public void BroadcastToAll(string message, object data = null)
        {
            // Implementation would depend on your SignalR hub
            Console.WriteLine($"Broadcasting to {_onlinePlayers.Count} players: {message}");
        }
        
        public void SendToPlayer(string playerId, string message, object data = null)
        {
            var player = GetPlayer(playerId);
            if (player != null)
            {
                // Implementation would depend on your SignalR hub
                Console.WriteLine($"Sending to {player.Username}: {message}");
            }
        }
        
        public void SendToNearbyPlayers(string playerId, float radius, string message, object data = null)
        {
            var nearbyPlayers = GetNearbyPlayers(playerId, radius);
            foreach (var player in nearbyPlayers)
            {
                SendToPlayer(player.Id, message, data);
            }
        }
        
        // Cleanup inactive players
        public void CleanupInactivePlayers(TimeSpan inactiveThreshold)
        {
            var now = DateTime.UtcNow;
            var inactivePlayers = _onlinePlayers.Values
                .Where(p => now - p.LastUpdate > inactiveThreshold)
                .ToList();
                
            foreach (var player in inactivePlayers)
            {
                RemovePlayer(player.Id);
            }
            
            if (inactivePlayers.Count > 0)
            {
                Console.WriteLine($"Cleaned up {inactivePlayers.Count} inactive players");
            }
        }
        
        // Friend system (basic implementation)
        public async Task<bool> SendFriendRequest(string fromPlayerId, string toPlayerId)
        {
            // Implementation would involve database operations
            Console.WriteLine($"Friend request from {fromPlayerId} to {toPlayerId}");
            return true;
        }
        
        public async Task<List<Player>> GetPlayerFriends(string playerId)
        {
            // Implementation would involve database operations
            return new List<Player>();
        }
        
        // Team system (basic implementation)
        public async Task<string> CreateTeam(string leaderId, string teamName)
        {
            var teamId = Guid.NewGuid().ToString();
            // Implementation would involve team management
            Console.WriteLine($"Team created: {teamName} by {leaderId}");
            return teamId;
        }
        
        public async Task<bool> JoinTeam(string playerId, string teamId)
        {
            // Implementation would involve team management
            Console.WriteLine($"Player {playerId} joined team {teamId}");
            return true;
        }
        
        // Player reporting system
        public async Task<bool> ReportPlayer(string reporterId, string reportedId, string reason)
        {
            Console.WriteLine($"Player report: {reporterId} reported {reportedId} for {reason}");
            
            // Log to database for admin review
            // await _database.SavePlayerReport(reporterId, reportedId, reason);
            
            return true;
        }
        
        // Player achievements
        public async Task<bool> UnlockAchievement(string playerId, string achievementId)
        {
            var player = GetPlayer(playerId);
            if (player != null)
            {
                Console.WriteLine($"Achievement unlocked: {player.Username} - {achievementId}");
                // Save to database and notify player
                return true;
            }
            return false;
        }
    }
}