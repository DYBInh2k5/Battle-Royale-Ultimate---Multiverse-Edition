namespace BattleRoyaleServer.Models
{
    public class Player
    {
        public string Id { get; set; } = string.Empty;
        public string Username { get; set; } = string.Empty;
        public string ConnectionId { get; set; } = string.Empty;
        public PlayerState State { get; set; } = PlayerState.Lobby;
        public Vector3 Position { get; set; } = new Vector3();
        public float Health { get; set; } = 100f;
        public bool IsAlive { get; set; } = true;
        public DateTime LastUpdate { get; set; } = DateTime.UtcNow;
        public PlayerStats Stats { get; set; } = new PlayerStats();
    }
    
    public class GameMatch
    {
        public string Id { get; set; } = string.Empty;
        public List<Player> Players { get; set; } = new List<Player>();
        public MatchState State { get; set; } = MatchState.Waiting;
        public DateTime CreatedAt { get; set; }
        public DateTime? StartedAt { get; set; }
        public DateTime? EndedAt { get; set; }
        public int MaxPlayers { get; set; } = 100;
        public SafeZone SafeZone { get; set; } = new SafeZone();
        public string? WinnerId { get; set; }
        public float MatchDuration { get; set; } = 1800f; // 30 minutes
    }
    
    public class SafeZone
    {
        public Vector3 Center { get; set; } = new Vector3(0, 0, 0);
        public float CurrentRadius { get; set; } = 2000f;
        public float TargetRadius { get; set; } = 2000f;
        public DateTime NextShrinkTime { get; set; }
        public float ShrinkDuration { get; set; } = 120f; // 2 minutes
    }
    
    public class Vector3
    {
        public float X { get; set; }
        public float Y { get; set; }
        public float Z { get; set; }
        
        public Vector3() { }
        
        public Vector3(float x, float y, float z)
        {
            X = x;
            Y = y;
            Z = z;
        }
        
        public float Distance(Vector3 other)
        {
            float dx = X - other.X;
            float dy = Y - other.Y;
            float dz = Z - other.Z;
            return (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
        }
    }
    
    public class PlayerStats
    {
        public int Kills { get; set; } = 0;
        public int Deaths { get; set; } = 0;
        public float DamageDealt { get; set; } = 0f;
        public float DamageTaken { get; set; } = 0f;
        public float DistanceTraveled { get; set; } = 0f;
        public TimeSpan SurvivalTime { get; set; } = TimeSpan.Zero;
        public int MatchesPlayed { get; set; } = 0;
        public int Wins { get; set; } = 0;
    }
    
    public class WeaponInfo
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public float Damage { get; set; }
        public float Range { get; set; }
        public float FireRate { get; set; }
        public int AmmoCapacity { get; set; }
        public WeaponType Type { get; set; }
    }
    
    public class LootItem
    {
        public string Id { get; set; } = string.Empty;
        public string Name { get; set; } = string.Empty;
        public LootType Type { get; set; }
        public LootRarity Rarity { get; set; }
        public Vector3 Position { get; set; } = new Vector3();
        public bool IsPickedUp { get; set; } = false;
    }
    
    public enum PlayerState
    {
        Lobby,
        InQueue,
        InMatch,
        Spectating,
        Disconnected
    }
    
    public enum MatchState
    {
        Waiting,
        Starting,
        InProgress,
        Finished,
        Cancelled
    }
    
    public enum WeaponType
    {
        AssaultRifle,
        Shotgun,
        SniperRifle,
        Pistol,
        SMG,
        Melee
    }
    
    public enum LootType
    {
        Weapon,
        Ammo,
        HealthKit,
        Armor,
        Consumable,
        Attachment
    }
    
    public enum LootRarity
    {
        Common,
        Uncommon,
        Rare,
        Epic,
        Legendary
    }
}