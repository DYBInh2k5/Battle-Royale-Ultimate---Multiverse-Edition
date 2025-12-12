using UnityEngine;

namespace BattleRoyale.Inventory
{
    [CreateAssetMenu(fileName = "New Item", menuName = "Battle Royale/Item Data")]
    public class ItemData : ScriptableObject
    {
        [Header("Basic Info")]
        public string itemName;
        public string description;
        public Sprite icon;
        public GameObject worldPrefab;
        public ItemType itemType;
        public ItemRarity rarity;
        
        [Header("Stack Settings")]
        public bool isStackable = true;
        public int maxStackSize = 1;
        
        [Header("Consumable Settings")]
        public float healAmount = 0f;
        public float useTime = 2f;
        public bool canUseInCombat = false;
        
        [Header("Ammo Settings")]
        public AmmoType ammoType;
        public int ammoAmount = 30;
        
        [Header("Armor Settings")]
        public float armorValue = 0f;
        public ArmorType armorType;
        public float durability = 100f;
        
        [Header("Attachment Settings")]
        public AttachmentType attachmentType;
        public WeaponType[] compatibleWeapons;
        
        [Header("Audio")]
        public AudioClip useSound;
        public AudioClip pickupSound;
        
        public Color GetRarityColor()
        {
            return rarity switch
            {
                ItemRarity.Common => Color.white,
                ItemRarity.Uncommon => Color.green,
                ItemRarity.Rare => Color.blue,
                ItemRarity.Epic => new Color(0.5f, 0f, 1f), // Purple
                ItemRarity.Legendary => new Color(1f, 0.5f, 0f), // Orange
                _ => Color.white
            };
        }
    }
    
    public enum ItemType
    {
        Weapon,
        Ammo,
        HealthKit,
        Armor,
        Attachment,
        Consumable,
        Material,
        Key
    }
    
    public enum ItemRarity
    {
        Common,
        Uncommon,
        Rare,
        Epic,
        Legendary
    }
    
    public enum AmmoType
    {
        Light,      // 9mm, .45 ACP
        Medium,     // 5.56mm, 7.62mm
        Heavy,      // .50 cal, .338
        Shotgun,    // 12 gauge
        Energy,     // Laser/plasma
        Explosive   // Rockets, grenades
    }
    
    public enum ArmorType
    {
        Helmet,
        Vest,
        Boots,
        Gloves
    }
    
    public enum AttachmentType
    {
        Scope,
        RedDot,
        Grip,
        Muzzle,
        Stock,
        Magazine,
        Laser
    }
    
    [System.Serializable]
    public class AttachmentData
    {
        public AttachmentType type;
        public string name;
        public Sprite icon;
        public GameObject attachmentPrefab;
        
        [Header("Stat Modifiers")]
        public float damageMultiplier = 1f;
        public float rangeMultiplier = 1f;
        public float accuracyMultiplier = 1f;
        public float recoilMultiplier = 1f;
        public float reloadSpeedMultiplier = 1f;
    }
}