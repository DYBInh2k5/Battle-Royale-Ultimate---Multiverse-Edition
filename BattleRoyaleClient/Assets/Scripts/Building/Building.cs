using UnityEngine;
using Mirror;

namespace BattleRoyale.Building
{
    public class Building : NetworkBehaviour
    {
        [Header("Building Stats")]
        [SyncVar]
        public float health = 100f;
        [SyncVar]
        public float maxHealth = 100f;
        [SyncVar]
        public uint ownerId;
        
        [Header("Visual")]
        public GameObject[] healthStages; // Different models for damage levels
        public ParticleSystem destructionEffect;
        public AudioSource audioSource;
        public AudioClip[] hitSounds;
        public AudioClip destroySound;
        
        private BuildingData buildingData;
        private Collider buildingCollider;
        
        void Start()
        {
            buildingCollider = GetComponent<Collider>();
            UpdateVisualState();
        }
        
        public void Initialize(BuildingData data)
        {
            buildingData = data;
            health = data.health;
            ownerId = data.ownerId;
        }
        
        [Server]
        public void TakeDamage(float damage, uint attackerId)
        {
            // Friendly fire protection (optional)
            if (attackerId == ownerId) return;
            
            health -= damage;
            health = Mathf.Max(0, health);
            
            RpcPlayHitEffect();
            
            if (health <= 0)
            {
                DestroyBuilding();
            }
            else
            {
                RpcUpdateVisualState(health / maxHealth);
            }
        }
        
        [Server]
        void DestroyBuilding()
        {
            // Drop some materials
            DropMaterials();
            
            RpcPlayDestroyEffect();
            
            // Remove from building system
            var buildingSystem = FindObjectOfType<BuildingSystem>();
            if (buildingSystem != null)
            {
                buildingSystem.DestroyBuilding(buildingData.id);
            }
            
            // Destroy after effect
            Invoke(nameof(DestroyObject), 2f);
        }
        
        [Server]
        void DropMaterials()
        {
            // Drop 50% of materials used
            int woodDrop = Mathf.RoundToInt(GetWoodCost() * 0.5f);
            int stoneDrop = Mathf.RoundToInt(GetStoneCost() * 0.5f);
            int metalDrop = Mathf.RoundToInt(GetMetalCost() * 0.5f);
            
            // Spawn material items in world
            if (woodDrop > 0) SpawnMaterial(MaterialType.Wood, woodDrop);
            if (stoneDrop > 0) SpawnMaterial(MaterialType.Stone, stoneDrop);
            if (metalDrop > 0) SpawnMaterial(MaterialType.Metal, metalDrop);
        }
        
        void SpawnMaterial(MaterialType type, int amount)
        {
            // This would spawn material items that players can pick up
            // Implementation depends on your item system
        }
        
        [ClientRpc]
        void RpcPlayHitEffect()
        {
            // Play hit sound
            if (audioSource != null && hitSounds.Length > 0)
            {
                AudioClip sound = hitSounds[Random.Range(0, hitSounds.Length)];
                audioSource.PlayOneShot(sound);
            }
            
            // Show hit particles
            if (destructionEffect != null)
            {
                destructionEffect.Play();
            }
        }
        
        [ClientRpc]
        void RpcPlayDestroyEffect()
        {
            // Play destruction sound
            if (audioSource != null && destroySound != null)
            {
                audioSource.PlayOneShot(destroySound);
            }
            
            // Show destruction particles
            if (destructionEffect != null)
            {
                var main = destructionEffect.main;
                main.startLifetime = 2f;
                destructionEffect.Play();
            }
            
            // Disable collider
            if (buildingCollider != null)
            {
                buildingCollider.enabled = false;
            }
        }
        
        [ClientRpc]
        void RpcUpdateVisualState(float healthPercentage)
        {
            UpdateVisualState();
        }
        
        void UpdateVisualState()
        {
            if (healthStages.Length == 0) return;
            
            float healthPercentage = health / maxHealth;
            
            // Disable all stages first
            foreach (var stage in healthStages)
            {
                if (stage != null) stage.SetActive(false);
            }
            
            // Enable appropriate stage based on health
            int stageIndex = Mathf.FloorToInt((1f - healthPercentage) * healthStages.Length);
            stageIndex = Mathf.Clamp(stageIndex, 0, healthStages.Length - 1);
            
            if (healthStages[stageIndex] != null)
            {
                healthStages[stageIndex].SetActive(true);
            }
        }
        
        void DestroyObject()
        {
            NetworkServer.Destroy(gameObject);
        }
        
        // Helper methods to get material costs
        int GetWoodCost()
        {
            // This should return the wood cost based on building type
            return 10; // Default value
        }
        
        int GetStoneCost()
        {
            return 0; // Default value
        }
        
        int GetMetalCost()
        {
            return 0; // Default value
        }
        
        // Interaction for repairs
        void OnTriggerEnter(Collider other)
        {
            if (!isServer) return;
            
            var player = other.GetComponent<PlayerController>();
            if (player != null && player.netId == ownerId)
            {
                // Show repair prompt to owner
                RpcShowRepairPrompt(player.netId);
            }
        }
        
        void OnTriggerExit(Collider other)
        {
            if (!isServer) return;
            
            var player = other.GetComponent<PlayerController>();
            if (player != null)
            {
                RpcHideRepairPrompt(player.netId);
            }
        }
        
        [ClientRpc]
        void RpcShowRepairPrompt(uint playerId)
        {
            var localPlayer = NetworkClient.localPlayer;
            if (localPlayer != null && localPlayer.netId == playerId && health < maxHealth)
            {
                UIManager.Instance?.ShowRepairPrompt(maxHealth - health);
            }
        }
        
        [ClientRpc]
        void RpcHideRepairPrompt(uint playerId)
        {
            var localPlayer = NetworkClient.localPlayer;
            if (localPlayer != null && localPlayer.netId == playerId)
            {
                UIManager.Instance?.HideRepairPrompt();
            }
        }
        
        [Command(requiresAuthority = false)]
        public void CmdRepairBuilding(NetworkConnectionToClient sender = null)
        {
            if (sender?.identity == null) return;
            
            var player = sender.identity.GetComponent<PlayerController>();
            var buildingSystem = player.GetComponent<BuildingSystem>();
            
            if (buildingSystem != null && player.netId == ownerId)
            {
                // Calculate repair cost
                float repairAmount = 25f;
                int woodCost = Mathf.RoundToInt(repairAmount * 0.1f);
                
                if (buildingSystem.wood >= woodCost)
                {
                    buildingSystem.wood -= woodCost;
                    health = Mathf.Min(maxHealth, health + repairAmount);
                    
                    RpcUpdateVisualState(health / maxHealth);
                }
            }
        }
    }
}