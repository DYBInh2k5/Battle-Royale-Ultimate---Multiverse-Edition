using UnityEngine;

namespace BattleRoyale.Weapons
{
    [CreateAssetMenu(fileName = "New Weapon", menuName = "Battle Royale/Weapon Data")]
    public class WeaponData : ScriptableObject
    {
        [Header("Basic Info")]
        public string weaponName;
        public WeaponType weaponType;
        public WeaponRarity rarity;
        public GameObject weaponPrefab;
        public Sprite weaponIcon;
        
        [Header("Combat Stats")]
        public float damage = 25f;
        public float range = 100f;
        public float fireRate = 600f; // Rounds per minute
        public int magazineSize = 30;
        public int maxAmmo = 300;
        public float reloadTime = 2.5f;
        
        [Header("Accuracy")]
        public float spread = 0.1f;
        public float aimSpread = 0.05f;
        public Vector2 recoilPattern = new Vector2(0.5f, 1f);
        
        [Header("Positioning")]
        public Vector3 holdPosition;
        public Vector3 holdRotation;
        public Vector3 aimPosition;
        public Vector3 aimRotation;
        
        [Header("Fire Mode")]
        public FireMode fireMode = FireMode.Auto;
        public bool canAim = true;
        
        [Header("Attachments")]
        public bool canAttachScope = true;
        public bool canAttachGrip = true;
        public bool canAttachMuzzle = true;
        public bool canAttachStock = true;
        
        [Header("Audio")]
        public AudioClip[] shootSounds;
        public AudioClip reloadSound;
        public AudioClip equipSound;
    }
    
    public enum WeaponType
    {
        AssaultRifle,
        Shotgun,
        SniperRifle,
        Pistol,
        SMG,
        LMG,
        Melee,
        Grenade
    }
    
    public enum WeaponRarity
    {
        Common,
        Uncommon,
        Rare,
        Epic,
        Legendary
    }
    
    public enum FireMode
    {
        Single,
        Burst,
        Auto
    }
}