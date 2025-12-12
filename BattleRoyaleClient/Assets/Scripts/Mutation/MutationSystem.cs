using UnityEngine;
using Mirror;
using System.Collections;
using System.Collections.Generic;

namespace BattleRoyale.Mutation
{
    public class MutationSystem : NetworkBehaviour
    {
        [Header("Mutation Settings")]
        public float mutationChance = 0.05f; // 5% chance per kill
        public float radiationMutationChance = 0.2f; // 20% in radiation zones
        public MutationType[] availableMutations;
        
        [Header("Radiation Zones")]
        public RadiationZone[] radiationZones;
        public Material radiationMaterial;
        public ParticleSystem radiationParticles;
        
        [Header("Mutation Effects")]
        public GameObject[] mutationEffectPrefabs;
        public AudioClip[] mutationSounds;
        
        private Dictionary<uint, List<MutationType>> playerMutations = new Dictionary<uint, List<MutationType>>();
        
        void Start()
        {
            if (isServer)
            {
                StartCoroutine(RadiationZoneUpdate());
            }
        }
        
        IEnumerator RadiationZoneUpdate()
        {
            while (true)
            {
                CheckPlayersInRadiation();
                yield return new WaitForSeconds(5f); // Check every 5 seconds
            }
        }
        
        void CheckPlayersInRadiation()
        {
            var players = FindObjectsOfType<PlayerController>();
            
            foreach (var player in players)
            {
                if (!player.isAlive) continue;
                
                foreach (var zone in radiationZones)
                {
                    if (zone.IsPlayerInZone(player.transform.position))
                    {
                        // Apply radiation damage
                        player.TakeDamage(2f); // 2 damage per 5 seconds
                        
                        // Chance for mutation
                        if (Random.Range(0f, 1f) < radiationMutationChance * Time.deltaTime)
                        {
                            TriggerMutation(player);
                        }
                        
                        break;
                    }
                }
            }
        }
        
        [Server]
        public void OnPlayerKill(PlayerController killer, PlayerController victim)
        {
            if (Random.Range(0f, 1f) < mutationChance)
            {
                TriggerMutation(killer);
            }
        }
        
        [Server]
        void TriggerMutation(PlayerController player)
        {
            var availableMutationTypes = GetAvailableMutations(player);
            if (availableMutationTypes.Count == 0) return;
            
            var mutationType = availableMutationTypes[Random.Range(0, availableMutationTypes.Count)];
            ApplyMutation(player, mutationType);
        }
        
        List<MutationType> GetAvailableMutations(PlayerController player)
        {
            var available = new List<MutationType>();
            var playerMutationList = GetPlayerMutations(player.netId);
            
            foreach (var mutation in availableMutations)
            {
                if (!playerMutationList.Contains(mutation) && 
                    CanApplyMutation(player, mutation))
                {
                    available.Add(mutation);
                }
            }
            
            return available;
        }
        
        bool CanApplyMutation(PlayerController player, MutationType mutation)
        {
            var playerMutationList = GetPlayerMutations(player.netId);
            
            // Check for conflicting mutations
            switch (mutation)
            {
                case MutationType.GiantSize:
                    return !playerMutationList.Contains(MutationType.MiniSize);
                case MutationType.MiniSize:
                    return !playerMutationList.Contains(MutationType.GiantSize);
                case MutationType.IronSkin:
                    return !playerMutationList.Contains(MutationType.GlassBones);
                case MutationType.GlassBones:
                    return !playerMutationList.Contains(MutationType.IronSkin);
                default:
                    return true;
            }
        }
        
        [Server]
        void ApplyMutation(PlayerController player, MutationType mutation)
        {
            var playerMutationList = GetPlayerMutations(player.netId);
            playerMutationList.Add(mutation);
            
            var mutationController = player.GetComponent<MutationController>();
            if (mutationController == null)
            {
                mutationController = player.gameObject.AddComponent<MutationController>();
            }
            
            mutationController.AddMutation(mutation);
            
            RpcNotifyMutation(player.netId, mutation);
        }
        
        List<MutationType> GetPlayerMutations(uint playerId)
        {
            if (!playerMutations.ContainsKey(playerId))
            {
                playerMutations[playerId] = new List<MutationType>();
            }
            return playerMutations[playerId];
        }
        
        [ClientRpc]
        void RpcNotifyMutation(uint playerId, MutationType mutation)
        {
            var player = NetworkClient.spawned[playerId];
            if (player != null)
            {
                ShowMutationEffect(player.gameObject, mutation);
                
                if (player.hasAuthority)
                {
                    UIManager.Instance?.ShowMutationNotification(mutation);
                }
            }
        }
        
        void ShowMutationEffect(GameObject player, MutationType mutation)
        {
            // Play mutation sound
            var audioSource = player.GetComponent<AudioSource>();
            if (audioSource != null && mutationSounds.Length > 0)
            {
                var sound = mutationSounds[Random.Range(0, mutationSounds.Length)];
                audioSource.PlayOneShot(sound);
            }
            
            // Show visual effect
            if (mutationEffectPrefabs.Length > 0)
            {
                var effectPrefab = mutationEffectPrefabs[Random.Range(0, mutationEffectPrefabs.Length)];
                var effect = Instantiate(effectPrefab, player.transform.position, Quaternion.identity);
                Destroy(effect, 3f);
            }
        }
        
        [Server]
        public void RemoveAllMutations(PlayerController player)
        {
            var playerMutationList = GetPlayerMutations(player.netId);
            playerMutationList.Clear();
            
            var mutationController = player.GetComponent<MutationController>();
            if (mutationController != null)
            {
                mutationController.RemoveAllMutations();
            }
        }
        
        public List<MutationType> GetPlayerMutationList(uint playerId)
        {
            return new List<MutationType>(GetPlayerMutations(playerId));
        }
    }
    
    [System.Serializable]
    public class RadiationZone
    {
        public Transform center;
        public float radius;
        public float radiationLevel;
        
        public bool IsPlayerInZone(Vector3 playerPosition)
        {
            return Vector3.Distance(center.position, playerPosition) <= radius;
        }
        
        public void OnDrawGizmosSelected()
        {
            if (center != null)
            {
                Gizmos.color = Color.green;
                Gizmos.DrawWireSphere(center.position, radius);
            }
        }
    }
    
    public enum MutationType
    {
        // Size mutations
        GiantSize,      // 2x size, more health, slower movement
        MiniSize,       // 0.5x size, less health, faster movement, harder to hit
        
        // Physical mutations
        IronSkin,       // Reduced damage taken, slower movement
        GlassBones,     // Increased damage taken, faster movement
        ExtraArms,      // Faster reload, can dual wield
        Wings,          // Can glide/fly for short periods
        
        // Sensory mutations
        NightVision,    // Can see in complete darkness
        XRayVision,     // Can see through walls
        EagleEyes,      // Increased weapon range and accuracy
        Echolocation,   // Can detect enemies through sound
        
        // Metabolic mutations
        Regeneration,   // Slowly heal over time
        Vampirism,      // Heal by dealing damage to enemies
        PhotoSynthesis, // Heal when in sunlight
        ColdBlooded,    // Move slower in cold, faster in heat
        
        // Weapon mutations
        PoisonTouch,    // Melee attacks poison enemies
        ElectricSkin,   // Damage attackers in melee range
        AcidBlood,      // Damage enemies when taking damage
        ExplosiveBody,  // Explode when killed
        
        // Mental mutations
        Telepathy,      // Can see enemy health bars
        Precognition,   // Brief warning before being shot at
        Berserker,      // Increased damage when low health
        Pacifist        // Cannot deal damage but move much faster
    }
}