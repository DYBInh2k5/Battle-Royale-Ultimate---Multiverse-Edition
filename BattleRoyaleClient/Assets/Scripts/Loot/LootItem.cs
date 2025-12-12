using UnityEngine;
using Mirror;
using BattleRoyale.Inventory;

namespace BattleRoyale.Loot
{
    public class LootItem : NetworkBehaviour
    {
        [Header("Loot Settings")]
        public ItemData itemData;
        public int quantity = 1;
        public float interactionRange = 3f;
        public float despawnTime = 300f; // 5 minutes
        
        [Header("Visual")]
        public MeshRenderer meshRenderer;
        public Collider itemCollider;
        public GameObject glowEffect;
        public AudioSource audioSource;
        
        [Header("Animation")]
        public float bobSpeed = 2f;
        public float bobHeight = 0.5f;
        public float rotateSpeed = 45f;
        
        private Vector3 startPosition;
        private bool isPickedUp = false;
        private float spawnTime;
        
        void Start()
        {
            startPosition = transform.position;
            spawnTime = Time.time;
            
            if (isServer)
            {
                // Auto-despawn after time
                Invoke(nameof(DespawnItem), despawnTime);
            }
            
            UpdateVisuals();
        }
        
        void Update()
        {
            if (!isPickedUp)
            {
                AnimateItem();
            }
        }
        
        void AnimateItem()
        {
            // Bobbing animation
            float newY = startPosition.y + Mathf.Sin(Time.time * bobSpeed) * bobHeight;
            transform.position = new Vector3(startPosition.x, newY, startPosition.z);
            
            // Rotation animation
            transform.Rotate(Vector3.up, rotateSpeed * Time.deltaTime);
        }
        
        public void Initialize(ItemData data, int qty = 1)
        {
            itemData = data;
            quantity = qty;
            UpdateVisuals();
        }
        
        void UpdateVisuals()
        {
            if (itemData == null) return;
            
            // Update glow effect based on rarity
            if (glowEffect != null)
            {
                var renderer = glowEffect.GetComponent<Renderer>();
                if (renderer != null)
                {
                    renderer.material.color = itemData.GetRarityColor();
                }
            }
            
            // Update mesh if available
            if (meshRenderer != null && itemData.worldPrefab != null)
            {
                var prefabRenderer = itemData.worldPrefab.GetComponent<MeshRenderer>();
                if (prefabRenderer != null)
                {
                    meshRenderer.material = prefabRenderer.material;
                }
            }
        }
        
        void OnTriggerEnter(Collider other)
        {
            if (!isServer) return;
            
            var player = other.GetComponent<PlayerController>();
            if (player != null && player.isLocalPlayer)
            {
                ShowPickupPrompt(player);
            }
        }
        
        void OnTriggerExit(Collider other)
        {
            if (!isServer) return;
            
            var player = other.GetComponent<PlayerController>();
            if (player != null && player.isLocalPlayer)
            {
                HidePickupPrompt(player);
            }
        }
        
        void ShowPickupPrompt(PlayerController player)
        {
            // Show pickup UI to player
            RpcShowPickupPrompt(player.netId, itemData.itemName, quantity);
        }
        
        void HidePickupPrompt(PlayerController player)
        {
            RpcHidePickupPrompt(player.netId);
        }
        
        [ClientRpc]
        void RpcShowPickupPrompt(uint playerId, string itemName, int qty)
        {
            var localPlayer = NetworkClient.localPlayer;
            if (localPlayer != null && localPlayer.netId == playerId)
            {
                string text = qty > 1 ? $"{itemName} x{qty}" : itemName;
                UIManager.Instance?.ShowPickupPrompt(text, itemData?.GetRarityColor() ?? Color.white);
            }
        }
        
        [ClientRpc]
        void RpcHidePickupPrompt(uint playerId)
        {
            var localPlayer = NetworkClient.localPlayer;
            if (localPlayer != null && localPlayer.netId == playerId)
            {
                UIManager.Instance?.HidePickupPrompt();
            }
        }
        
        [Server]
        public bool TryPickup(PlayerController player)
        {
            if (isPickedUp || itemData == null) return false;
            
            var inventory = player.GetComponent<InventorySystem>();
            if (inventory == null) return false;
            
            bool success = false;
            
            // Try to add to inventory
            if (itemData.itemType == ItemType.Weapon)
            {
                var weaponData = itemData as WeaponData;
                if (weaponData != null)
                {
                    success = inventory.AddWeapon(weaponData);
                }
            }
            else
            {
                success = inventory.AddItem(itemData, quantity);
            }
            
            if (success)
            {
                isPickedUp = true;
                RpcPlayPickupEffect();
                
                // Notify loot system
                var lootSystem = FindObjectOfType<LootSystem>();
                if (lootSystem != null)
                {
                    lootSystem.OnLootPickedUp(gameObject);
                }
                
                return true;
            }
            
            return false;
        }
        
        [ClientRpc]
        void RpcPlayPickupEffect()
        {
            // Play pickup sound
            if (audioSource != null && itemData?.pickupSound != null)
            {
                audioSource.PlayOneShot(itemData.pickupSound);
            }
            
            // Hide visual
            if (meshRenderer != null)
            {
                meshRenderer.enabled = false;
            }
            
            if (itemCollider != null)
            {
                itemCollider.enabled = false;
            }
            
            if (glowEffect != null)
            {
                glowEffect.SetActive(false);
            }
        }
        
        [Server]
        void DespawnItem()
        {
            if (!isPickedUp)
            {
                NetworkServer.Destroy(gameObject);
            }
        }
        
        // Manual pickup command
        [Command(requiresAuthority = false)]
        public void CmdPickupItem(NetworkConnectionToClient sender = null)
        {
            if (sender?.identity != null)
            {
                var player = sender.identity.GetComponent<PlayerController>();
                if (player != null)
                {
                    float distance = Vector3.Distance(transform.position, player.transform.position);
                    if (distance <= interactionRange)
                    {
                        TryPickup(player);
                    }
                }
            }
        }
    }
}