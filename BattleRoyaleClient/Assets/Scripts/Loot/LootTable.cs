using UnityEngine;
using BattleRoyale.Inventory;

namespace BattleRoyale.Loot
{
    [CreateAssetMenu(fileName = "New Loot Table", menuName = "Battle Royale/Loot Table")]
    public class LootTable : ScriptableObject
    {
        [Header("Loot Table Info")]
        public string tableName;
        public string description;
        
        [Header("Loot Entries")]
        public LootEntry[] lootEntries;
        
        [Header("Table Settings")]
        public int maxItemsPerRoll = 3;
        public bool guaranteedDrop = false;
        
        public ItemData[] RollLoot()
        {
            System.Collections.Generic.List<ItemData> results = new System.Collections.Generic.List<ItemData>();
            
            foreach (var entry in lootEntries)
            {
                float roll = Random.Range(0f, 100f);
                if (roll <= entry.dropChance)
                {
                    results.Add(entry.itemData);
                    
                    if (results.Count >= maxItemsPerRoll)
                        break;
                }
            }
            
            // Ensure at least one item if guaranteed
            if (guaranteedDrop && results.Count == 0 && lootEntries.Length > 0)
            {
                var guaranteedEntry = lootEntries[Random.Range(0, lootEntries.Length)];
                results.Add(guaranteedEntry.itemData);
            }
            
            return results.ToArray();
        }
    }
    
    [System.Serializable]
    public class LootEntry
    {
        [Header("Item")]
        public ItemData itemData;
        
        [Header("Drop Settings")]
        [Range(0f, 100f)]
        public float dropChance = 10f;
        
        [Header("Quantity")]
        public int minQuantity = 1;
        public int maxQuantity = 1;
        
        [Header("Conditions")]
        public bool requiresSpecialEvent = false;
        public string[] requiredTags;
        
        public int GetRandomQuantity()
        {
            return Random.Range(minQuantity, maxQuantity + 1);
        }
    }
}