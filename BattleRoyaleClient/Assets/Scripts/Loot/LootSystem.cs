using UnityEngine;
using Mirror;
using System.Collections.Generic;
using BattleRoyale.Inventory;

namespace BattleRoyale.Loot
{
    public class LootSystem : NetworkBehaviour
    {
        [Header("Loot Settings")]
        public LootTable[] lootTables;
        public Transform[] lootSpawnPoints;
        public float lootRespawnTime = 300f; // 5 minutes
        
        [Header("Loot Zones")]
        public LootZone[] lootZones;
        
        private List<GameObject> spawnedLoot = new List<GameObject>();
        private Dictionary<Vector3, float> lootSpawnTimes = new Dictionary<Vector3, float>();
        
        void Start()
        {
            if (isServer)
            {
                SpawnInitialLoot();
                InvokeRepeating(nameof(CheckLootRespawn), lootRespawnTime, lootRespawnTime);
            }
        }
        
        [Server]
        void SpawnInitialLoot()
        {
            foreach (var spawnPoint in lootSpawnPoints)
            {
                SpawnLootAtPoint(spawnPoint.position);
            }
            
            // Spawn loot in zones
            foreach (var zone in lootZones)
            {
                SpawnLootInZone(zone);
            }
        }
        
        [Server]
        void SpawnLootAtPoint(Vector3 position)
        {
            // Determine loot table based on zone
            LootTable table = GetLootTableForPosition(position);
            if (table == null) return;
            
            // Roll for loot
            var lootItems = RollLootTable(table);
            
            foreach (var item in lootItems)
            {
                SpawnLootItem(item, position + Random.insideUnitSphere * 2f);
            }
        }
        
        [Server]
        void SpawnLootInZone(LootZone zone)
        {
            int itemCount = Random.Range(zone.minItems, zone.maxItems + 1);
            
            for (int i = 0; i < itemCount; i++)
            {
                Vector3 randomPos = GetRandomPositionInZone(zone);
                var lootItems = RollLootTable(zone.lootTable);
                
                foreach (var item in lootItems)
                {
                    SpawnLootItem(item, randomPos);
                }
            }
        }
        
        Vector3 GetRandomPositionInZone(LootZone zone)
        {
            Vector3 center = zone.transform.position;
            float radius = zone.radius;
            
            Vector2 randomCircle = Random.insideUnitCircle * radius;
            Vector3 randomPos = center + new Vector3(randomCircle.x, 0, randomCircle.y);
            
            // Raycast to ground
            if (Physics.Raycast(randomPos + Vector3.up * 100f, Vector3.down, out RaycastHit hit, 200f))
            {
                return hit.point;
            }
            
            return randomPos;
        }
        
        LootTable GetLootTableForPosition(Vector3 position)
        {
            // Check which zone this position belongs to
            foreach (var zone in lootZones)
            {
                float distance = Vector3.Distance(position, zone.transform.position);
                if (distance <= zone.radius)
                {
                    return zone.lootTable;
                }
            }
            
            // Default loot table
            return lootTables.Length > 0 ? lootTables[0] : null;
        }
        
        List<ItemData> RollLootTable(LootTable table)
        {
            List<ItemData> results = new List<ItemData>();
            
            foreach (var entry in table.lootEntries)
            {
                float roll = Random.Range(0f, 100f);
                if (roll <= entry.dropChance)
                {
                    results.Add(entry.itemData);
                }
            }
            
            return results;
        }
        
        [Server]
        void SpawnLootItem(ItemData itemData, Vector3 position)
        {
            if (itemData.worldPrefab == null) return;
            
            GameObject lootObject = Instantiate(itemData.worldPrefab, position, Quaternion.identity);
            NetworkServer.Spawn(lootObject);
            
            var lootItem = lootObject.GetComponent<LootItem>();
            if (lootItem != null)
            {
                lootItem.Initialize(itemData);
            }
            
            spawnedLoot.Add(lootObject);
            lootSpawnTimes[position] = Time.time;
        }
        
        [Server]
        void CheckLootRespawn()
        {
            List<Vector3> positionsToRespawn = new List<Vector3>();
            
            foreach (var kvp in lootSpawnTimes)
            {
                if (Time.time - kvp.Value >= lootRespawnTime)
                {
                    // Check if loot still exists at this position
                    bool lootExists = false;
                    foreach (var loot in spawnedLoot)
                    {
                        if (loot != null && Vector3.Distance(loot.transform.position, kvp.Key) < 5f)
                        {
                            lootExists = true;
                            break;
                        }
                    }
                    
                    if (!lootExists)
                    {
                        positionsToRespawn.Add(kvp.Key);
                    }
                }
            }
            
            foreach (var pos in positionsToRespawn)
            {
                SpawnLootAtPoint(pos);
            }
        }
        
        [Server]
        public void OnLootPickedUp(GameObject lootObject)
        {
            spawnedLoot.Remove(lootObject);
            NetworkServer.Destroy(lootObject);
        }
        
        // Special loot events
        [Server]
        public void SpawnAirdrop(Vector3 position)
        {
            // Spawn high-tier loot
            var airdropTable = GetAirdropLootTable();
            var lootItems = RollLootTable(airdropTable);
            
            foreach (var item in lootItems)
            {
                Vector3 spawnPos = position + Random.insideUnitSphere * 5f;
                SpawnLootItem(item, spawnPos);
            }
            
            RpcNotifyAirdrop(position);
        }
        
        [ClientRpc]
        void RpcNotifyAirdrop(Vector3 position)
        {
            // Show airdrop notification to all players
            UIManager.Instance?.ShowAirdropNotification(position);
        }
        
        LootTable GetAirdropLootTable()
        {
            // Return high-tier loot table for airdrops
            return lootTables.Length > 1 ? lootTables[1] : lootTables[0];
        }
    }
    
    [System.Serializable]
    public class LootZone : MonoBehaviour
    {
        [Header("Zone Settings")]
        public string zoneName;
        public float radius = 50f;
        public LootTable lootTable;
        public int minItems = 3;
        public int maxItems = 8;
        
        [Header("Zone Type")]
        public ZoneType zoneType;
        public float lootQualityMultiplier = 1f;
        
        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
    
    public enum ZoneType
    {
        Residential,    // Houses, low-tier loot
        Military,       // High-tier weapons and armor
        Industrial,     // Materials and tools
        Medical,        // Health items
        Commercial,     // Mixed loot
        HighRisk        // Best loot, dangerous areas
    }
}