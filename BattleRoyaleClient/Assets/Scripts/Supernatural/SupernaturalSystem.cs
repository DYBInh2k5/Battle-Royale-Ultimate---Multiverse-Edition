using UnityEngine;
using Mirror;
using System.Collections;
using System.Collections.Generic;

namespace BattleRoyale.Supernatural
{
    public class SupernaturalSystem : NetworkBehaviour
    {
        [Header("Supernatural Events")]
        public float eventChance = 0.1f; // 10% chance per minute
        public SupernaturalEvent[] possibleEvents;
        
        [Header("Zombie Apocalypse")]
        public GameObject zombiePrefab;
        public int maxZombies = 50;
        public float zombieSpawnRadius = 100f;
        
        [Header("Alien Invasion")]
        public GameObject ufoPrefab;
        public GameObject alienPrefab;
        public ParticleSystem abductionBeam;
        
        [Header("Time Rifts")]
        public GameObject timeRiftPrefab;
        public Material timeDistortionMaterial;
        
        [Header("Supernatural Powers")]
        public SuperPower[] availablePowers;
        
        private List<GameObject> activeZombies = new List<GameObject>();
        private List<GameObject> activeUFOs = new List<GameObject>();
        private List<GameObject> activeRifts = new List<GameObject>();
        
        [SyncVar]
        public SupernaturalEventType currentEvent = SupernaturalEventType.None;
        
        void Start()
        {
            if (isServer)
            {
                StartCoroutine(SupernaturalEventLoop());
            }
        }
        
        IEnumerator SupernaturalEventLoop()
        {
            while (true)
            {
                yield return new WaitForSeconds(60f); // Check every minute
                
                if (Random.Range(0f, 1f) < eventChance && currentEvent == SupernaturalEventType.None)
                {
                    TriggerRandomEvent();
                }
            }
        }
        
        [Server]
        void TriggerRandomEvent()
        {
            var eventType = (SupernaturalEventType)Random.Range(1, System.Enum.GetValues(typeof(SupernaturalEventType)).Length);
            
            switch (eventType)
            {
                case SupernaturalEventType.ZombieApocalypse:
                    StartZombieApocalypse();
                    break;
                case SupernaturalEventType.AlienInvasion:
                    StartAlienInvasion();
                    break;
                case SupernaturalEventType.TimeRift:
                    CreateTimeRift();
                    break;
                case SupernaturalEventType.GravityFlip:
                    FlipGravity();
                    break;
                case SupernaturalEventType.PowerAwakening:
                    GrantRandomPowers();
                    break;
            }
            
            currentEvent = eventType;
            RpcAnnounceEvent(eventType);
        }
    }
}      
  
        [Server]
        void StartZombieApocalypse()
        {
            // Spawn zombies around the map
            for (int i = 0; i < maxZombies; i++)
            {
                Vector3 spawnPos = GetRandomMapPosition();
                GameObject zombie = Instantiate(zombiePrefab, spawnPos, Quaternion.identity);
                NetworkServer.Spawn(zombie);
                activeZombies.Add(zombie);
            }
            
            // Zombies hunt players for 5 minutes
            StartCoroutine(ZombieApocalypseTimer());
        }
        
        IEnumerator ZombieApocalypseTimer()
        {
            yield return new WaitForSeconds(300f); // 5 minutes
            
            // Remove all zombies
            foreach (var zombie in activeZombies)
            {
                if (zombie != null)
                {
                    NetworkServer.Destroy(zombie);
                }
            }
            activeZombies.Clear();
            currentEvent = SupernaturalEventType.None;
        }
        
        [Server]
        void StartAlienInvasion()
        {
            // Spawn UFOs that abduct players
            for (int i = 0; i < 3; i++)
            {
                Vector3 spawnPos = GetRandomMapPosition() + Vector3.up * 50f;
                GameObject ufo = Instantiate(ufoPrefab, spawnPos, Quaternion.identity);
                NetworkServer.Spawn(ufo);
                activeUFOs.Add(ufo);
            }
            
            StartCoroutine(AlienInvasionTimer());
        }
        
        IEnumerator AlienInvasionTimer()
        {
            yield return new WaitForSeconds(180f); // 3 minutes
            
            foreach (var ufo in activeUFOs)
            {
                if (ufo != null)
                {
                    NetworkServer.Destroy(ufo);
                }
            }
            activeUFOs.Clear();
            currentEvent = SupernaturalEventType.None;
        }
        
        [Server]
        void CreateTimeRift()
        {
            Vector3 riftPos = GetRandomMapPosition();
            GameObject rift = Instantiate(timeRiftPrefab, riftPos, Quaternion.identity);
            NetworkServer.Spawn(rift);
            activeRifts.Add(rift);
            
            StartCoroutine(TimeRiftTimer());
        }
        
        IEnumerator TimeRiftTimer()
        {
            yield return new WaitForSeconds(120f); // 2 minutes
            
            foreach (var rift in activeRifts)
            {
                if (rift != null)
                {
                    NetworkServer.Destroy(rift);
                }
            }
            activeRifts.Clear();
            currentEvent = SupernaturalEventType.None;
        }
        
        [Server]
        void FlipGravity()
        {
            RpcFlipGravity();
            StartCoroutine(GravityFlipTimer());
        }
        
        IEnumerator GravityFlipTimer()
        {
            yield return new WaitForSeconds(60f); // 1 minute
            RpcRestoreGravity();
            currentEvent = SupernaturalEventType.None;
        }
        
        [Server]
        void GrantRandomPowers()
        {
            var players = FindObjectsOfType<PlayerController>();
            
            foreach (var player in players)
            {
                if (player.isAlive && Random.Range(0f, 1f) < 0.3f) // 30% chance
                {
                    var randomPower = availablePowers[Random.Range(0, availablePowers.Length)];
                    GrantSuperPower(player, randomPower);
                }
            }
            
            StartCoroutine(PowerAwakeningTimer());
        }
        
        IEnumerator PowerAwakeningTimer()
        {
            yield return new WaitForSeconds(240f); // 4 minutes
            
            var players = FindObjectsOfType<PlayerController>();
            foreach (var player in players)
            {
                RemoveAllPowers(player);
            }
            
            currentEvent = SupernaturalEventType.None;
        }
        
        Vector3 GetRandomMapPosition()
        {
            // Generate random position within map bounds
            float x = Random.Range(-1000f, 1000f);
            float z = Random.Range(-1000f, 1000f);
            
            // Raycast to find ground
            if (Physics.Raycast(new Vector3(x, 100f, z), Vector3.down, out RaycastHit hit, 200f))
            {
                return hit.point;
            }
            
            return new Vector3(x, 0f, z);
        }
        
        [ClientRpc]
        void RpcAnnounceEvent(SupernaturalEventType eventType)
        {
            string message = eventType switch
            {
                SupernaturalEventType.ZombieApocalypse => "🧟 ZOMBIE APOCALYPSE! The dead have risen!",
                SupernaturalEventType.AlienInvasion => "👽 ALIEN INVASION! UFOs spotted in the sky!",
                SupernaturalEventType.TimeRift => "⏰ TIME RIFT OPENED! Reality is bending!",
                SupernaturalEventType.GravityFlip => "🌍 GRAVITY REVERSED! Up is down!",
                SupernaturalEventType.PowerAwakening => "⚡ POWER AWAKENING! Some players gained supernatural abilities!",
                _ => "Something supernatural is happening..."
            };
            
            UIManager.Instance?.ShowSupernaturalEvent(message);
        }
        
        [ClientRpc]
        void RpcFlipGravity()
        {
            Physics.gravity = new Vector3(0, 9.81f, 0); // Reverse gravity
            
            // Apply to all rigidbodies
            var rigidbodies = FindObjectsOfType<Rigidbody>();
            foreach (var rb in rigidbodies)
            {
                rb.useGravity = true;
            }
        }
        
        [ClientRpc]
        void RpcRestoreGravity()
        {
            Physics.gravity = new Vector3(0, -9.81f, 0); // Normal gravity
        }
        
        void GrantSuperPower(PlayerController player, SuperPower power)
        {
            var powerComponent = player.GetComponent<SuperPowerController>();
            if (powerComponent == null)
            {
                powerComponent = player.gameObject.AddComponent<SuperPowerController>();
            }
            
            powerComponent.GrantPower(power);
        }
        
        void RemoveAllPowers(PlayerController player)
        {
            var powerComponent = player.GetComponent<SuperPowerController>();
            if (powerComponent != null)
            {
                powerComponent.RemoveAllPowers();
            }
        }
    }
    
    [System.Serializable]
    public class SupernaturalEvent
    {
        public SupernaturalEventType type;
        public string name;
        public string description;
        public float duration;
        public float cooldown;
    }
    
    [System.Serializable]
    public class SuperPower
    {
        public SuperPowerType type;
        public string name;
        public float duration;
        public float cooldown;
        public float strength;
    }
    
    public enum SupernaturalEventType
    {
        None,
        ZombieApocalypse,
        AlienInvasion,
        TimeRift,
        GravityFlip,
        PowerAwakening
    }
    
    public enum SuperPowerType
    {
        Teleportation,
        Invisibility,
        SuperSpeed,
        Flight,
        XRayVision,
        Telekinesis
    }
}