using BattleRoyaleServer.Models;
using System.Collections.Concurrent;

namespace BattleRoyaleServer.Services
{
    public class GameStateService
    {
        private readonly ConcurrentDictionary<string, GameMatch> _activeMatches = new();
        private readonly Timer _gameUpdateTimer;
        private readonly AntiCheatService _antiCheatService;
        
        public GameStateService(AntiCheatService antiCheatService)
        {
            _antiCheatService = antiCheatService;
            _gameUpdateTimer = new Timer(UpdateAllMatches, null, 1000, 1000); // Update every second
        }
        
        public async Task<GameMatch> StartMatch(GameMatch match)
        {
            match.State = MatchState.InProgress;
            match.StartedAt = DateTime.UtcNow;
            
            _activeMatches[match.Id] = match;
            
            // Initialize safe zone
            match.SafeZone = new SafeZone
            {
                Center = new Vector3(0, 0, 0), // Map center
                CurrentRadius = 2000f,
                TargetRadius = 2000f,
                NextShrinkTime = DateTime.UtcNow.AddMinutes(2)
            };
            
            // Register players for anti-cheat
            foreach (var player in match.Players)
            {
                _antiCheatService.RegisterPlayer(player.Id);
            }
            
            Console.WriteLine($"Match {match.Id} started with {match.Players.Count} players");
            
            return match;
        }
        
        public async Task EndMatch(string matchId, string winnerId = null)
        {
            if (_activeMatches.TryGetValue(matchId, out var match))
            {
                match.State = MatchState.Finished;
                match.EndedAt = DateTime.UtcNow;
                match.WinnerId = winnerId;
                
                // Unregister players from anti-cheat
                foreach (var player in match.Players)
                {
                    _antiCheatService.UnregisterPlayer(player.Id);
                }
                
                // Calculate match statistics
                await CalculateMatchStats(match);
                
                // Remove from active matches after delay
                _ = Task.Delay(TimeSpan.FromMinutes(5)).ContinueWith(_ =>
                {
                    _activeMatches.TryRemove(matchId, out _);
                });
                
                Console.WriteLine($"Match {matchId} ended. Winner: {winnerId ?? "None"}");
            }
        }
        
        public bool UpdatePlayerPosition(string matchId, string playerId, Vector3 position)
        {
            if (!_activeMatches.TryGetValue(matchId, out var match))
                return false;
                
            var player = match.Players.FirstOrDefault(p => p.Id == playerId);
            if (player == null) return false;
            
            // Anti-cheat validation
            var result = _antiCheatService.ValidateMovement(playerId, position, DateTime.UtcNow);
            if (!result.IsValid)
            {
                Console.WriteLine($"Anti-cheat violation: {playerId} - {result.ViolationType}: {result.Details}");
                // Handle violation (kick, ban, etc.)
                return false;
            }
            
            player.Position = position;
            player.LastUpdate = DateTime.UtcNow;
            
            // Check if player is outside safe zone
            CheckSafeZoneViolation(match, player);
            
            return true;
        }
        
        public bool ProcessPlayerShot(string matchId, string playerId, string targetId, float damage, bool isHeadshot)
        {
            if (!_activeMatches.TryGetValue(matchId, out var match))
                return false;
                
            var shooter = match.Players.FirstOrDefault(p => p.Id == playerId);
            var target = match.Players.FirstOrDefault(p => p.Id == targetId);
            
            if (shooter == null || target == null) return false;
            
            // Calculate distance
            float distance = shooter.Position.Distance(target.Position);
            
            // Anti-cheat validations
            var shotResult = _antiCheatService.ValidateShot(playerId, isHeadshot, DateTime.UtcNow);
            if (!shotResult.IsValid)
            {
                Console.WriteLine($"Shot validation failed: {playerId} - {shotResult.Details}");
                return false;
            }
            
            var damageResult = _antiCheatService.ValidateDamage(playerId, targetId, damage, distance);
            if (!damageResult.IsValid)
            {
                Console.WriteLine($"Damage validation failed: {playerId} - {damageResult.Details}");
                return false;
            }
            
            // Apply damage
            target.Health -= damage;
            target.Stats.DamageTaken += damage;
            shooter.Stats.DamageDealt += damage;
            
            if (isHeadshot)
            {
                // Bonus stats for headshot
            }
            
            // Check if target died
            if (target.Health <= 0)
            {
                ProcessPlayerDeath(match, target, shooter);
            }
            
            return true;
        }
        
        private void ProcessPlayerDeath(GameMatch match, Player victim, Player killer)
        {
            victim.IsAlive = false;
            victim.State = PlayerState.Spectating;
            
            killer.Stats.Kills++;
            victim.Stats.Deaths++;
            
            // Calculate survival time
            if (match.StartedAt.HasValue)
            {
                victim.Stats.SurvivalTime = DateTime.UtcNow - match.StartedAt.Value;
            }
            
            // Check win condition
            var alivePlayers = match.Players.Where(p => p.IsAlive).ToList();
            if (alivePlayers.Count <= 1)
            {
                string winnerId = alivePlayers.FirstOrDefault()?.Id;
                _ = EndMatch(match.Id, winnerId);
            }
            
            Console.WriteLine($"Player {victim.Username} eliminated by {killer.Username}. {alivePlayers.Count} players remaining.");
        }
        
        private void UpdateAllMatches(object state)
        {
            var now = DateTime.UtcNow;
            
            foreach (var match in _activeMatches.Values.ToList())
            {
                if (match.State != MatchState.InProgress) continue;
                
                // Update safe zone
                UpdateSafeZone(match, now);
                
                // Check match time limit
                if (match.StartedAt.HasValue && 
                    (now - match.StartedAt.Value).TotalSeconds >= match.MatchDuration)
                {
                    _ = EndMatch(match.Id);
                }
                
                // Update player survival times
                UpdatePlayerStats(match, now);
            }
        }
        
        private void UpdateSafeZone(GameMatch match, DateTime now)
        {
            var safeZone = match.SafeZone;
            
            if (now >= safeZone.NextShrinkTime)
            {
                // Shrink safe zone
                float shrinkAmount = (safeZone.CurrentRadius - 50f) * 0.2f; // Shrink by 20%
                safeZone.TargetRadius = Math.Max(50f, safeZone.CurrentRadius - shrinkAmount);
                safeZone.NextShrinkTime = now.AddSeconds(safeZone.ShrinkDuration);
                
                Console.WriteLine($"Safe zone shrinking to {safeZone.TargetRadius}m in match {match.Id}");
            }
            
            // Gradually shrink to target radius
            if (safeZone.CurrentRadius > safeZone.TargetRadius)
            {
                float shrinkRate = (safeZone.CurrentRadius - safeZone.TargetRadius) / safeZone.ShrinkDuration;
                safeZone.CurrentRadius = Math.Max(safeZone.TargetRadius, 
                    safeZone.CurrentRadius - shrinkRate);
            }
        }
        
        private void CheckSafeZoneViolation(GameMatch match, Player player)
        {
            float distanceFromCenter = player.Position.Distance(match.SafeZone.Center);
            
            if (distanceFromCenter > match.SafeZone.CurrentRadius)
            {
                // Player is outside safe zone - apply damage
                float damage = 5f; // Damage per second outside zone
                player.Health -= damage;
                
                if (player.Health <= 0)
                {
                    ProcessPlayerDeath(match, player, null); // Death by zone
                }
            }
        }
        
        private void UpdatePlayerStats(GameMatch match, DateTime now)
        {
            if (!match.StartedAt.HasValue) return;
            
            foreach (var player in match.Players.Where(p => p.IsAlive))
            {
                player.Stats.SurvivalTime = now - match.StartedAt.Value;
            }
        }
        
        private async Task CalculateMatchStats(GameMatch match)
        {
            // Calculate final statistics
            foreach (var player in match.Players)
            {
                player.Stats.MatchesPlayed++;
                
                if (player.Id == match.WinnerId)
                {
                    player.Stats.Wins++;
                }
                
                // Save to database
                // await _playerStatsRepository.UpdatePlayerStats(player.Stats);
            }
            
            // Generate match report
            var matchReport = new
            {
                MatchId = match.Id,
                Duration = match.EndedAt - match.StartedAt,
                PlayerCount = match.Players.Count,
                Winner = match.Players.FirstOrDefault(p => p.Id == match.WinnerId)?.Username,
                TotalKills = match.Players.Sum(p => p.Stats.Kills),
                AverageSurvivalTime = match.Players.Average(p => p.Stats.SurvivalTime.TotalMinutes)
            };
            
            Console.WriteLine($"Match Report: {System.Text.Json.JsonSerializer.Serialize(matchReport)}");
        }
        
        public GameMatch GetMatch(string matchId)
        {
            _activeMatches.TryGetValue(matchId, out var match);
            return match;
        }
        
        public List<GameMatch> GetAllActiveMatches()
        {
            return _activeMatches.Values.ToList();
        }
        
        public Player GetPlayer(string matchId, string playerId)
        {
            var match = GetMatch(matchId);
            return match?.Players.FirstOrDefault(p => p.Id == playerId);
        }
        
        public bool AddPlayerToMatch(string matchId, Player player)
        {
            if (_activeMatches.TryGetValue(matchId, out var match))
            {
                if (match.Players.Count < match.MaxPlayers)
                {
                    match.Players.Add(player);
                    _antiCheatService.RegisterPlayer(player.Id);
                    return true;
                }
            }
            return false;
        }
        
        public bool RemovePlayerFromMatch(string matchId, string playerId)
        {
            if (_activeMatches.TryGetValue(matchId, out var match))
            {
                var player = match.Players.FirstOrDefault(p => p.Id == playerId);
                if (player != null)
                {
                    match.Players.Remove(player);
                    _antiCheatService.UnregisterPlayer(playerId);
                    
                    // Check if match should end
                    var alivePlayers = match.Players.Where(p => p.IsAlive).ToList();
                    if (alivePlayers.Count <= 1)
                    {
                        _ = EndMatch(matchId, alivePlayers.FirstOrDefault()?.Id);
                    }
                    
                    return true;
                }
            }
            return false;
        }
        
        public void Dispose()
        {
            _gameUpdateTimer?.Dispose();
        }
    }
}