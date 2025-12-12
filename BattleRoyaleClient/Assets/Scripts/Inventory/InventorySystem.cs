using UnityEngine;
using Mirror;
using System.Collections.Generic;
using BattleRoyale.Weapons;

namespace BattleRoyale.Inventory
{
    public class InventorySystem : NetworkBehaviour
    {
        [Header("Inventory Settings")]
        public int maxInventorySlots = 20;
        public int maxWeaponSlots = 2;
        
        [Header("Equipment Slots")]
        public Transform[] weaponSlots;
        public Transform helmetSlot;
        public Transform armorSlot;
        public Transform backpackSlot;
        
        [SyncVar]
        public int currentWeaponIndex = 0;
        
        private readonly SyncList<InventoryItem> items = new SyncList<InventoryItem>();
        private readonly SyncList<WeaponSlot> weapons = new SyncList<WeaponSlot>();
        
        private WeaponSystem weaponSystem;
        
        public System.Action<List<InventoryItem>> OnInventoryChanged;
        public System.Action<List<WeaponSlot>> OnWeaponsChanged;
        
        void Start()
        {
            weaponSystem = GetComponent<WeaponSystem>();
            
            // Initialize weapon slots
            for (int i = 0; i < maxWeaponSlots; i++)
            {
                weapons.Add(new WeaponSlot());
            }
            
            // Subscribe to sync list changes
            items.Callback += OnItemsChanged;
            weapons.Callback += OnWeaponsChanged_Internal;
        }
        
        void OnItemsChanged(SyncList<InventoryItem>.Operation op, int index, InventoryItem oldItem, InventoryItem newItem)
        {
            OnInventoryChanged?.Invoke(new List<InventoryItem>(items));
        }
        
        void OnWeaponsChanged_Internal(SyncList<WeaponSlot>.Operation op, int index, WeaponSlot oldWeapon, WeaponSlot newWeapon)
        {
            OnWeaponsChanged?.Invoke(new List<WeaponSlot>(weapons));
            
            // Update current weapon if it's the active one
            if (index == currentWeaponIndex && weaponSystem != null)
            {
                if (newWeapon.weaponData != null)
                {
                    weaponSystem.EquipWeapon(newWeapon.weaponData);
                }
            }
        }
        
        [Server]
        public bool AddItem(ItemData itemData, int quantity = 1)
        {
            if (itemData == null) return false;
            
            // Check if item can stack
            if (itemData.isStackable)
            {
                for (int i = 0; i < items.Count; i++)
                {
                    if (items[i].itemData == itemData && items[i].quantity < itemData.maxStackSize)
                    {
                        var item = items[i];
                        int addAmount = Mathf.Min(quantity, itemData.maxStackSize - item.quantity);
                        item.quantity += addAmount;
                        items[i] = item;
                        quantity -= addAmount;
                        
                        if (quantity <= 0) return true;
                    }
                }
            }
            
            // Add new item slots
            while (quantity > 0 && items.Count < maxInventorySlots)
            {
                int addAmount = Mathf.Min(quantity, itemData.maxStackSize);
                items.Add(new InventoryItem
                {
                    itemData = itemData,
                    quantity = addAmount
                });
                quantity -= addAmount;
            }
            
            return quantity <= 0;
        }
        
        [Server]
        public bool RemoveItem(ItemData itemData, int quantity = 1)
        {
            int remainingToRemove = quantity;
            
            for (int i = items.Count - 1; i >= 0; i--)
            {
                if (items[i].itemData == itemData)
                {
                    var item = items[i];
                    int removeAmount = Mathf.Min(remainingToRemove, item.quantity);
                    
                    item.quantity -= removeAmount;
                    remainingToRemove -= removeAmount;
                    
                    if (item.quantity <= 0)
                    {
                        items.RemoveAt(i);
                    }
                    else
                    {
                        items[i] = item;
                    }
                    
                    if (remainingToRemove <= 0) break;
                }
            }
            
            return remainingToRemove <= 0;
        }
        
        [Server]
        public bool AddWeapon(WeaponData weaponData)
        {
            if (weaponData == null) return false;
            
            // Find empty weapon slot
            for (int i = 0; i < weapons.Count; i++)
            {
                if (weapons[i].weaponData == null)
                {
                    var weaponSlot = weapons[i];
                    weaponSlot.weaponData = weaponData;
                    weaponSlot.ammo = weaponData.magazineSize;
                    weapons[i] = weaponSlot;
                    
                    // Auto-equip if no weapon is equipped
                    if (currentWeaponIndex == -1 || weapons[currentWeaponIndex].weaponData == null)
                    {
                        SwitchWeapon(i);
                    }
                    
                    return true;
                }
            }
            
            return false; // No empty slots
        }
        
        [Server]
        public void SwitchWeapon(int weaponIndex)
        {
            if (weaponIndex >= 0 && weaponIndex < weapons.Count)
            {
                currentWeaponIndex = weaponIndex;
                RpcSwitchWeapon(weaponIndex);
            }
        }
        
        [ClientRpc]
        void RpcSwitchWeapon(int weaponIndex)
        {
            if (weaponSystem != null && weaponIndex < weapons.Count)
            {
                var weaponSlot = weapons[weaponIndex];
                if (weaponSlot.weaponData != null)
                {
                    weaponSystem.EquipWeapon(weaponSlot.weaponData);
                }
            }
        }
        
        [Command]
        public void CmdUseItem(int itemIndex)
        {
            if (itemIndex >= 0 && itemIndex < items.Count)
            {
                var item = items[itemIndex];
                UseItem(item.itemData);
                
                // Remove one from stack
                var updatedItem = item;
                updatedItem.quantity--;
                
                if (updatedItem.quantity <= 0)
                {
                    items.RemoveAt(itemIndex);
                }
                else
                {
                    items[itemIndex] = updatedItem;
                }
            }
        }
        
        void UseItem(ItemData itemData)
        {
            var playerController = GetComponent<PlayerController>();
            if (playerController == null) return;
            
            switch (itemData.itemType)
            {
                case ItemType.HealthKit:
                    playerController.Heal(itemData.healAmount);
                    break;
                    
                case ItemType.Ammo:
                    // Add ammo to current weapon
                    if (weaponSystem != null && weaponSystem.currentWeapon != null)
                    {
                        weaponSystem.reserveAmmo += itemData.ammoAmount;
                    }
                    break;
                    
                case ItemType.Armor:
                    // Equip armor
                    EquipArmor(itemData);
                    break;
            }
        }
        
        void EquipArmor(ItemData armorData)
        {
            // Implementation for equipping armor
            var playerController = GetComponent<PlayerController>();
            if (playerController != null)
            {
                playerController.AddArmor(armorData.armorValue);
            }
        }
        
        [Command]
        public void CmdDropItem(int itemIndex)
        {
            if (itemIndex >= 0 && itemIndex < items.Count)
            {
                var item = items[itemIndex];
                
                // Spawn item in world
                SpawnItemInWorld(item.itemData, transform.position + transform.forward * 2f);
                
                // Remove from inventory
                items.RemoveAt(itemIndex);
            }
        }
        
        [Server]
        void SpawnItemInWorld(ItemData itemData, Vector3 position)
        {
            if (itemData.worldPrefab != null)
            {
                GameObject worldItem = Instantiate(itemData.worldPrefab, position, Quaternion.identity);
                NetworkServer.Spawn(worldItem);
                
                var lootItem = worldItem.GetComponent<LootItem>();
                if (lootItem != null)
                {
                    lootItem.Initialize(itemData);
                }
            }
        }
        
        public int GetItemCount(ItemData itemData)
        {
            int count = 0;
            foreach (var item in items)
            {
                if (item.itemData == itemData)
                {
                    count += item.quantity;
                }
            }
            return count;
        }
        
        public List<InventoryItem> GetAllItems()
        {
            return new List<InventoryItem>(items);
        }
        
        public List<WeaponSlot> GetAllWeapons()
        {
            return new List<WeaponSlot>(weapons);
        }
    }
    
    [System.Serializable]
    public struct InventoryItem
    {
        public ItemData itemData;
        public int quantity;
    }
    
    [System.Serializable]
    public struct WeaponSlot
    {
        public WeaponData weaponData;
        public int ammo;
        public List<AttachmentData> attachments;
    }
}