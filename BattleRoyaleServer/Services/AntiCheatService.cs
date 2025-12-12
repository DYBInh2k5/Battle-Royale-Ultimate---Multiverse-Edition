using System.Collections.Concurrent;
using BattleRoyaleServer.Models;

namespace BattleRoyaleServer.Services
{
    public class AntiCheatService
    {
        private readonly ConcurrentDictionary<string, PlayerAntiCheatData> _playerData = new();
        private readonly Timer _validationTimer;
        
        // Thresholds
        private const float MAX_SPEED = 15f; // m/s
        private const float MAX_ACCELERATION = 20f; // m/s²
        private const int MAX_SHOTS_PER_SECOND = 20;
        private const float MIN_SHOT_INTERVAL = 0.05f; // 50ms
        private const float MAX_HEADSHOT_RATIO = 0.8f; // 80% headshots is suspicious
        private const int VALIDATION_INTERVAL_MS = 1000; // 1 second
        
        public AntiCheatService()
        {
            _validationTimer = new Timer(ValidateAllPlayers, null, VALIDATION_INTERVAL_MS, VALIDATION_INTERVAL_MS);
        }
        
        public void RegisterPlayer(string playerId)
        {
            _playerData[playerId] = new PlayerAntiCheatData
            {
                PlayerId = playerId,
                LastPosition = new Vector3(),
                LastUpdateTime = DateTime.UtcNow,
                ShotHistory = new Queue<DateTime>(),
                HeadshotCount = 0,
                TotalShots = 0,
                ViolationCount = 0
            };
        }
        
        public void UnregisterPlayer(string playerId)
        {
            _playerData.TryRemove(playerId, out _);
        }
        
        public AntiCheatResult ValidateMovement(string playerId, Vector3 newPosition, DateTime timestamp)
        {
            if (!_playerData.TryGetValue(playerId, out var playerData))
            {
                return AntiCheatResult.Valid();
            }
            
            var timeDelta = (timestamp - playerData.LastUpdateTime).TotalSeconds;
            if (timeDelta <= 0) return AntiCheatResult.Valid();
            
            // Calculate speed
            var distance = newPosition.Distance(playerData.LastPosition);
            var speed = distance / (float)timeDelta;
            
            // Calculate acceleration
            var acceleration = Math.Abs(speed - playerData.LastSpeed) / (float)timeDelta;
            
            // Check for speed hacking
            if (speed > MAX_SPEED)
            {
                playerData.ViolationCount++;
                return AntiCheatResult.Violation(
                    AntiCheatViolationType.SpeedHack,
                    $"Speed: {speed:F2} m/s (max: {MAX_SPEED})"
                );
            }
            
            // Check for teleportation
            if (acceleration > MAX_ACCELERATION && timeDelta < 1.0)
            {
                playerData.ViolationCount++;
                return AntiCheatResult.Violation(
                    AntiCheatViolationType.Teleportation,
                    $"Acceleration: {acceleration:F2} m/s² (max: {MAX_ACCELERATION})"
                );
            }
            
            // Update player data
            playerData.LastPosition = newPosition;
            playerData.LastSpeed = speed;
            playerData.LastUpdateTime = timestamp;
            
            return AntiCheatResult.Valid();
        }
        
        public AntiCheatResult ValidateShot(string playerId, bool isHeadshot, DateTime timestamp)
        {
            if (!_playerData.TryGetValue(playerId, out var playerData))
            {
                return AntiCheatResult.Valid();
            }
            
            // Check shot rate
            playerData.ShotHistory.Enqueue(timestamp);
            
            // Remove old shots (older than 1 second)
            while (playerData.ShotHistory.Count > 0 && 
                   (timestamp - playerData.ShotHistory.Peek()).TotalSeconds > 1.0)
            {
                playerData.ShotHistory.Dequeue();
            }
            
            // Check for rapid fire
            if (playerData.ShotHistory.Count > MAX_SHOTS_PER_SECOND)
            {
                playerData.ViolationCount++;
                return AntiCheatResult.Violation(
                    AntiCheatViolationType.RapidFire,
                    $"Shots per second: {playerData.ShotHistory.Count} (max: {MAX_SHOTS_PER_SECOND})"
                );
            }
            
            // Check minimum interval between shots
            if (playerData.ShotHistory.Count >= 2)
            {
                var shots = playerData.ShotHistory.ToArray();
                var lastInterval = (shots[shots.Length - 1] - shots[shots.Length - 2]).TotalSeconds;
                
                if (lastInterval < MIN_SHOT_INTERVAL)
                {
                    playerData.ViolationCount++;
                    return AntiCheatResult.Violation(
                        AntiCheatViolationType.RapidFire,
                        $"Shot interval: {lastInterval * 1000:F0}ms (min: {MIN_SHOT_INTERVAL * 1000}ms)"
                    );
                }
            }
            
            // Track headshot statistics
            playerData.TotalShots++;
            if (isHeadshot)
            {
                playerData.HeadshotCount++;
            }
            
            // Check headshot ratio (only after significant number of shots)
            if (playerData.TotalShots >= 50)
            {
                var headshotRatio = (float)playerData.HeadshotCount / playerData.TotalShots;
                if (headshotRatio > MAX_HEADSHOT_RATIO)
                {
                    playerData.ViolationCount++;
                    return AntiCheatResult.Violation(
                        AntiCheatViolationType.Aimbot,
                        $"Headshot ratio: {headshotRatio:P1} (max: {MAX_HEADSHOT_RATIO:P1})"
                    );
                }
            }
            
            return AntiCheatResult.Valid();
        }
        
        public AntiCheatResult ValidateInventory(string playerId, List<InventoryItem> items)
        {
            // Check for impossible item quantities
            foreach (var item in items)
            {
                if (item.Quantity > item.MaxStackSize * 10) // Allow some tolerance
                {
                    return AntiCheatResult.Violation(
                        AntiCheatViolationType.ItemDuplication,
                        $"Item {item.ItemId} quantity: {item.Quantity} (max: {item.MaxStackSize})"
                    );
                }
            }
            
            // Check for impossible item combinations
            var weaponCount = items.Count(i => i.ItemType == "Weapon");
            if (weaponCount > 5) // Max 5 weapons seems reasonable
            {
                return AntiCheatResult.Violation(
                    AntiCheatViolationType.ItemDuplication,
                    $"Too many weapons: {weaponCount}"
                );
            }
            
            return AntiCheatResult.Valid();
        }
        
        public AntiCheatResult ValidateDamage(string attackerId, string victimId, float damage, float distance)
        {
            // Check for impossible damage values
            if (damage > 200f) // Max damage per shot
            {
                return AntiCheatResult.Violation(
                    AntiCheatViolationType.DamageHack,
                    $"Damage: {damage} (max: 200)"
                );
            }
            
            // Check for impossible range
            if (distance > 1000f) // Max weapon range
            {
                return AntiCheatResult.Violation(
                    AntiCheatViolationType.DamageHack,
                    $"Shot distance: {distance}m (max: 1000m)"
                );
            }
            
            return AntiCheatResult.Valid();
        }
        
        private void ValidateAllPlayers(object state)
        {
            var now = DateTime.UtcNow;
            
            foreach (var kvp in _playerData)
            {
                var playerData = kvp.Value;
                
                // Check for inactive players (possible disconnect without cleanup)
                if ((now - playerData.LastUpdateTime).TotalMinutes > 5)
                {
                    _playerData.TryRemove(kvp.Key, out _);
                    continue;
                }
                
                // Reset violation count periodically (forgiveness system)
                if ((now - playerData.LastViolationReset).TotalMinutes > 10)
                {
                    playerData.ViolationCount = Math.Max(0, playerData.ViolationCount - 1);
                    playerData.LastViolationReset = now;
                }
                
                // Auto-ban players with too many violations
                if (playerData.ViolationCount >= 10)
                {
                    Console.WriteLine($"Auto-banning player {playerData.PlayerId} for {playerData.ViolationCount} violations");
                    // Implement ban logic here
                }
            }
        }
        
        public PlayerAntiCheatStats GetPlayerStats(string playerId)
        {
            if (!_playerData.TryGetValue(playerId, out var playerData))
            {
                return null;
            }
            
            return new PlayerAntiCheatStats
            {
                PlayerId = playerId,
                ViolationCount = playerData.ViolationCount,
                TotalShots = playerData.TotalShots,
                HeadshotCount = playerData.HeadshotCount,
                HeadshotRatio = playerData.TotalShots > 0 ? (float)playerData.HeadshotCount / playerData.TotalShots : 0f,
                LastActivity = playerData.LastUpdateTime
            };
        }
        
        public void Dispose()
        {
            _validationTimer?.Dispose();
        }
    }
    
    public class PlayerAntiCheatData
    {
        public string PlayerId { get; set; }
        public Vector3 LastPosition { get; set; }
        public float LastSpeed { get; set; }
        public DateTime LastUpdateTime { get; set; }
        public Queue<DateTime> ShotHistory { get; set; }
        public int HeadshotCount { get; set; }
        public int TotalShots { get; set; }
        public int ViolationCount { get; set; }
        public DateTime LastViolationReset { get; set; } = DateTime.UtcNow;
    }
    
    public class AntiCheatResult
    {
        public bool IsValid { get; set; }
        public AntiCheatViolationType ViolationType { get; set; }
        public string Details { get; set; }
        
        public static AntiCheatResult Valid() => new AntiCheatResult { IsValid = true };
        
        public static AntiCheatResult Violation(AntiCheatViolationType type, string details) =>
            new AntiCheatResult
            {
                IsValid = false,
                ViolationType = type,
                Details = details
            };
    }
    
    public class PlayerAntiCheatStats
    {
        public string PlayerId { get; set; }
        public int ViolationCount { get; set; }
        public int TotalShots { get; set; }
        public int HeadshotCount { get; set; }
        public float HeadshotRatio { get; set; }
        public DateTime LastActivity { get; set; }
    }
    
    public class InventoryItem
    {
        public string ItemId { get; set; }
        public string ItemType { get; set; }
        public int Quantity { get; set; }
        public int MaxStackSize { get; set; }
    }
    
    public enum AntiCheatViolationType
    {
        SpeedHack,
        Teleportation,
        RapidFire,
        Aimbot,
        DamageHack,
        ItemDuplication,
        WallHack,
        Other
    }
}