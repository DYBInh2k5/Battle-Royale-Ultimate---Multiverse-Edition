using UnityEngine;
using Mirror;
using System.Collections;

namespace BattleRoyale.Weapons
{
    public class WeaponSystem : NetworkBehaviour
    {
        [Header("Weapon Settings")]
        public WeaponData currentWeapon;
        public Transform weaponHolder;
        public Transform muzzlePoint;
        public LayerMask hitLayers = -1;
        
        [Header("Audio")]
        public AudioSource audioSource;
        public AudioClip[] shootSounds;
        public AudioClip reloadSound;
        
        [Header("Effects")]
        public ParticleSystem muzzleFlash;
        public GameObject bulletTrail;
        public GameObject hitEffect;
        
        [SyncVar]
        public int currentAmmo;
        [SyncVar]
        public int reserveAmmo;
        [SyncVar]
        public bool isReloading;
        
        private float lastShotTime;
        private Camera playerCamera;
        private PlayerController playerController;
        
        void Start()
        {
            playerCamera = Camera.main;
            playerController = GetComponent<PlayerController>();
            
            if (currentWeapon != null)
            {
                currentAmmo = currentWeapon.magazineSize;
                reserveAmmo = currentWeapon.maxAmmo;
            }
        }
        
        void Update()
        {
            if (!isLocalPlayer) return;
            
            HandleInput();
        }
        
        void HandleInput()
        {
            // Shooting
            if (Input.GetMouseButton(0) && CanShoot())
            {
                if (currentWeapon.fireMode == FireMode.Auto || Input.GetMouseButtonDown(0))
                {
                    CmdShoot();
                }
            }
            
            // Reloading
            if (Input.GetKeyDown(KeyCode.R) && CanReload())
            {
                CmdReload();
            }
            
            // Weapon switching
            if (Input.GetKeyDown(KeyCode.Alpha1))
            {
                CmdSwitchWeapon(0);
            }
            else if (Input.GetKeyDown(KeyCode.Alpha2))
            {
                CmdSwitchWeapon(1);
            }
        }
        
        bool CanShoot()
        {
            return currentWeapon != null && 
                   currentAmmo > 0 && 
                   !isReloading && 
                   Time.time >= lastShotTime + (1f / currentWeapon.fireRate) &&
                   playerController.isAlive;
        }
        
        bool CanReload()
        {
            return currentWeapon != null && 
                   currentAmmo < currentWeapon.magazineSize && 
                   reserveAmmo > 0 && 
                   !isReloading;
        }
        
        [Command]
        void CmdShoot()
        {
            if (!CanShoot()) return;
            
            lastShotTime = Time.time;
            currentAmmo--;
            
            // Raycast for hit detection
            Vector3 shootDirection = GetShootDirection();
            
            if (Physics.Raycast(playerCamera.transform.position, shootDirection, out RaycastHit hit, currentWeapon.range, hitLayers))
            {
                // Check if hit a player
                PlayerController hitPlayer = hit.collider.GetComponent<PlayerController>();
                if (hitPlayer != null && hitPlayer != playerController)
                {
                    float damage = CalculateDamage(hit.distance, hit.collider.tag);
                    hitPlayer.TakeDamage(damage);
                    
                    // Hit marker
                    RpcShowHitMarker(hit.point, damage > 50f);
                }
                
                // Show hit effect
                RpcShowHitEffect(hit.point, hit.normal);
            }
            
            // Show muzzle flash and play sound
            RpcShowShootEffects();
            
            // Apply recoil
            RpcApplyRecoil();
        }
        
        Vector3 GetShootDirection()
        {
            // Add weapon spread
            Vector3 forward = playerCamera.transform.forward;
            
            if (currentWeapon.spread > 0)
            {
                float spreadX = Random.Range(-currentWeapon.spread, currentWeapon.spread);
                float spreadY = Random.Range(-currentWeapon.spread, currentWeapon.spread);
                
                forward += playerCamera.transform.right * spreadX;
                forward += playerCamera.transform.up * spreadY;
                forward.Normalize();
            }
            
            return forward;
        }
        
        float CalculateDamage(float distance, string hitTag)
        {
            float baseDamage = currentWeapon.damage;
            
            // Headshot multiplier
            if (hitTag == "Head")
            {
                baseDamage *= 2f;
            }
            
            // Distance falloff
            float falloffMultiplier = Mathf.Lerp(1f, 0.5f, distance / currentWeapon.range);
            
            return baseDamage * falloffMultiplier;
        }
        
        [Command]
        void CmdReload()
        {
            if (!CanReload()) return;
            
            StartCoroutine(ReloadCoroutine());
        }
        
        IEnumerator ReloadCoroutine()
        {
            isReloading = true;
            RpcPlayReloadSound();
            
            yield return new WaitForSeconds(currentWeapon.reloadTime);
            
            int ammoNeeded = currentWeapon.magazineSize - currentAmmo;
            int ammoToReload = Mathf.Min(ammoNeeded, reserveAmmo);
            
            currentAmmo += ammoToReload;
            reserveAmmo -= ammoToReload;
            
            isReloading = false;
        }
        
        [Command]
        void CmdSwitchWeapon(int weaponIndex)
        {
            // Switch to weapon in inventory
            var inventory = GetComponent<InventorySystem>();
            if (inventory != null)
            {
                inventory.SwitchWeapon(weaponIndex);
            }
        }
        
        [ClientRpc]
        void RpcShowShootEffects()
        {
            // Muzzle flash
            if (muzzleFlash != null)
            {
                muzzleFlash.Play();
            }
            
            // Sound
            if (audioSource != null && shootSounds.Length > 0)
            {
                AudioClip sound = shootSounds[Random.Range(0, shootSounds.Length)];
                audioSource.PlayOneShot(sound);
            }
            
            // Bullet trail
            if (bulletTrail != null && muzzlePoint != null)
            {
                StartCoroutine(ShowBulletTrail());
            }
        }
        
        [ClientRpc]
        void RpcShowHitEffect(Vector3 position, Vector3 normal)
        {
            if (hitEffect != null)
            {
                GameObject effect = Instantiate(hitEffect, position, Quaternion.LookRotation(normal));
                Destroy(effect, 2f);
            }
        }
        
        [ClientRpc]
        void RpcShowHitMarker(Vector3 position, bool isHeadshot)
        {
            // Show hit marker UI
            if (isLocalPlayer)
            {
                UIManager.Instance?.ShowHitMarker(isHeadshot);
            }
        }
        
        [ClientRpc]
        void RpcApplyRecoil()
        {
            if (isLocalPlayer)
            {
                // Apply camera recoil
                var mouseController = GetComponent<MouseLook>();
                if (mouseController != null)
                {
                    mouseController.AddRecoil(currentWeapon.recoilPattern);
                }
            }
        }
        
        [ClientRpc]
        void RpcPlayReloadSound()
        {
            if (audioSource != null && reloadSound != null)
            {
                audioSource.PlayOneShot(reloadSound);
            }
        }
        
        IEnumerator ShowBulletTrail()
        {
            GameObject trail = Instantiate(bulletTrail, muzzlePoint.position, muzzlePoint.rotation);
            
            LineRenderer lr = trail.GetComponent<LineRenderer>();
            if (lr != null)
            {
                lr.SetPosition(0, muzzlePoint.position);
                
                // Animate trail to target
                Vector3 targetPos = muzzlePoint.position + muzzlePoint.forward * currentWeapon.range;
                
                float duration = 0.1f;
                float elapsed = 0f;
                
                while (elapsed < duration)
                {
                    elapsed += Time.deltaTime;
                    float t = elapsed / duration;
                    
                    Vector3 currentPos = Vector3.Lerp(muzzlePoint.position, targetPos, t);
                    lr.SetPosition(1, currentPos);
                    
                    yield return null;
                }
            }
            
            Destroy(trail, 0.5f);
        }
        
        public void EquipWeapon(WeaponData weapon)
        {
            currentWeapon = weapon;
            currentAmmo = weapon.magazineSize;
            
            // Update weapon model
            UpdateWeaponModel();
        }
        
        void UpdateWeaponModel()
        {
            // Clear existing weapon
            foreach (Transform child in weaponHolder)
            {
                Destroy(child.gameObject);
            }
            
            // Instantiate new weapon model
            if (currentWeapon != null && currentWeapon.weaponPrefab != null)
            {
                GameObject weaponModel = Instantiate(currentWeapon.weaponPrefab, weaponHolder);
                weaponModel.transform.localPosition = currentWeapon.holdPosition;
                weaponModel.transform.localRotation = Quaternion.Euler(currentWeapon.holdRotation);
            }
        }
    }
}