using UnityEngine;
using Mirror;
using System.Collections;
using System.Collections.Generic;

namespace BattleRoyale.Mutation
{
    public class MutationController : NetworkBehaviour
    {
        [Header("Active Mutations")]
        public List<MutationType> activeMutations = new List<MutationType>();
        
        [Header("Mutation Visual Effects")]
        public GameObject giantSizeEffect;
        public GameObject miniSizeEffect;
        public GameObject ironSkinEffect;
        public GameObject wingsEffect;
        public GameObject nightVisionEffect;
        
        private PlayerController playerController;
        private WeaponSystem weaponSystem;
        private Vector3 originalScale;
        private float originalHealth;
        private float originalSpeed;
        
        // Mutation timers
        private float regenerationTimer = 0f;
        private float photosynthesisTimer = 0f;
        
        void Start()
        {
            playerController = GetComponent<PlayerController>();
            weaponSystem = GetComponent<WeaponSystem>();
            
            originalScale = transform.localScale;
            originalHealth = playerController.maxHealth;
            originalSpeed = playerController.walkSpeed;
        }
        
        void Update()
        {
            if (!isLocalPlayer) return;
            
            UpdateMutationEffects();
        }
        
        void UpdateMutationEffects()
        {
            foreach (var mutation in activeMutations)
            {
                switch (mutation)
                {
                    case MutationType.Regeneration:
                        UpdateRegeneration();
                        break;
                    case MutationType.PhotoSynthesis:
                        UpdatePhotosynthesis();
                        break;
                    case MutationType.Precognition:
                        UpdatePrecognition();
                        break;
                    case MutationType.Echolocation:
                        UpdateEcholocation();
                        break;
                }
            }
        }
        
        public void AddMutation(MutationType mutation)
        {
            if (activeMutations.Contains(mutation)) return;
            
            activeMutations.Add(mutation);
            ApplyMutationEffect(mutation);
        }
        
        public void RemoveMutation(MutationType mutation)
        {
            if (!activeMutations.Contains(mutation)) return;
            
            activeMutations.Remove(mutation);
            RemoveMutationEffect(mutation);
        }
        
        public void RemoveAllMutations()
        {
            foreach (var mutation in activeMutations.ToArray())
            {
                RemoveMutation(mutation);
            }
        }
        
        void ApplyMutationEffect(MutationType mutation)
        {
            switch (mutation)
            {
                case MutationType.GiantSize:
                    ApplyGiantSize();
                    break;
                case MutationType.MiniSize:
                    ApplyMiniSize();
                    break;
                case MutationType.IronSkin:
                    ApplyIronSkin();
                    break;
                case MutationType.GlassBones:
                    ApplyGlassBones();
                    break;
                case MutationType.ExtraArms:
                    ApplyExtraArms();
                    break;
                case MutationType.Wings:
                    ApplyWings();
                    break;
                case MutationType.NightVision:
                    ApplyNightVision();
                    break;
                case MutationType.XRayVision:
                    ApplyXRayVision();
                    break;
                case MutationType.EagleEyes:
                    ApplyEagleEyes();
                    break;
                case MutationType.Vampirism:
                    ApplyVampirism();
                    break;
                case MutationType.ColdBlooded:
                    ApplyColdBlooded();
                    break;
                case MutationType.PoisonTouch:
                    ApplyPoisonTouch();
                    break;
                case MutationType.ElectricSkin:
                    ApplyElectricSkin();
                    break;
                case MutationType.Telepathy:
                    ApplyTelepathy();
                    break;
                case MutationType.Berserker:
                    ApplyBerserker();
                    break;
                case MutationType.Pacifist:
                    ApplyPacifist();
                    break;
            }
        }
        
        void RemoveMutationEffect(MutationType mutation)
        {
            switch (mutation)
            {
                case MutationType.GiantSize:
                case MutationType.MiniSize:
                    transform.localScale = originalScale;
                    playerController.maxHealth = originalHealth;
                    playerController.walkSpeed = originalSpeed;
                    playerController.runSpeed = originalSpeed * 1.6f;
                    break;
                    
                case MutationType.IronSkin:
                case MutationType.GlassBones:
                    // Reset damage multipliers
                    break;
                    
                case MutationType.Wings:
                    // Remove flight ability
                    break;
                    
                case MutationType.NightVision:
                    // Reset camera settings
                    break;
                    
                // Add more removal logic as needed
            }
        }
        
        void ApplyGiantSize()
        {
            transform.localScale = originalScale * 2f;
            playerController.maxHealth = originalHealth * 2f;
            playerController.health = playerController.maxHealth;
            playerController.walkSpeed = originalSpeed * 0.7f;
            playerController.runSpeed = playerController.walkSpeed * 1.6f;
            
            if (giantSizeEffect != null)
            {
                Instantiate(giantSizeEffect, transform);
            }
        }
        
        void ApplyMiniSize()
        {
            transform.localScale = originalScale * 0.5f;
            playerController.maxHealth = originalHealth * 0.5f;
            playerController.health = playerController.maxHealth;
            playerController.walkSpeed = originalSpeed * 1.5f;
            playerController.runSpeed = playerController.walkSpeed * 1.6f;
            
            if (miniSizeEffect != null)
            {
                Instantiate(miniSizeEffect, transform);
            }
        }
        
        void ApplyIronSkin()
        {
            // Reduce damage taken by 50%
            playerController.walkSpeed = originalSpeed * 0.8f;
            playerController.runSpeed = playerController.walkSpeed * 1.6f;
            
            if (ironSkinEffect != null)
            {
                Instantiate(ironSkinEffect, transform);
            }
        }
        
        void ApplyGlassBones()
        {
            // Increase damage taken by 50%, but move faster
            playerController.walkSpeed = originalSpeed * 1.3f;
            playerController.runSpeed = playerController.walkSpeed * 1.6f;
        }
        
        void ApplyExtraArms()
        {
            // Faster reload speed
            if (weaponSystem != null)
            {
                // Modify reload time multiplier
            }
        }
        
        void ApplyWings()
        {
            // Enable gliding/flight
            if (wingsEffect != null)
            {
                Instantiate(wingsEffect, transform);
            }
        }
        
        void ApplyNightVision()
        {
            if (isLocalPlayer)
            {
                Camera playerCamera = Camera.main;
                if (playerCamera != null)
                {
                    // Increase brightness in dark areas
                    playerCamera.backgroundColor = Color.gray;
                }
                
                if (nightVisionEffect != null)
                {
                    Instantiate(nightVisionEffect, transform);
                }
            }
        }
        
        void ApplyXRayVision()
        {
            if (isLocalPlayer)
            {
                // Enable seeing through walls
                // This would require custom shaders
            }
        }
        
        void ApplyEagleEyes()
        {
            if (weaponSystem != null)
            {
                // Increase weapon range and accuracy
                // Modify weapon stats
            }
        }
        
        void ApplyVampirism()
        {
            // Heal when dealing damage - handled in combat system
        }
        
        void ApplyColdBlooded()
        {
            // Speed affected by temperature - handled in weather system
        }
        
        void ApplyPoisonTouch()
        {
            // Poison enemies on melee contact
        }
        
        void ApplyElectricSkin()
        {
            // Damage attackers in melee range
        }
        
        void ApplyTelepathy()
        {
            if (isLocalPlayer)
            {
                // Show enemy health bars
                StartCoroutine(TelepathyEffect());
            }
        }
        
        void ApplyBerserker()
        {
            // Increased damage when low health - handled in combat
        }
        
        void ApplyPacifist()
        {
            // Cannot deal damage but move much faster
            playerController.walkSpeed = originalSpeed * 2f;
            playerController.runSpeed = playerController.walkSpeed * 1.6f;
            
            if (weaponSystem != null)
            {
                weaponSystem.enabled = false;
            }
        }
        
        void UpdateRegeneration()
        {
            regenerationTimer += Time.deltaTime;
            
            if (regenerationTimer >= 2f) // Heal every 2 seconds
            {
                if (playerController.health < playerController.maxHealth)
                {
                    playerController.health = Mathf.Min(playerController.maxHealth, 
                        playerController.health + 5f);
                }
                regenerationTimer = 0f;
            }
        }
        
        void UpdatePhotosynthesis()
        {
            photosynthesisTimer += Time.deltaTime;
            
            // Check if in sunlight (simplified - check if not under cover)
            if (photosynthesisTimer >= 3f && IsInSunlight())
            {
                if (playerController.health < playerController.maxHealth)
                {
                    playerController.health = Mathf.Min(playerController.maxHealth, 
                        playerController.health + 3f);
                }
                photosynthesisTimer = 0f;
            }
        }
        
        bool IsInSunlight()
        {
            // Raycast upward to check if under cover
            return !Physics.Raycast(transform.position, Vector3.up, 100f);
        }
        
        void UpdatePrecognition()
        {
            // Detect incoming shots and warn player
            // This would require integration with weapon system
        }
        
        void UpdateEcholocation()
        {
            if (Input.GetKeyDown(KeyCode.E))
            {
                StartCoroutine(EcholocationPulse());
            }
        }
        
        IEnumerator EcholocationPulse()
        {
            // Send out echolocation pulse
            var nearbyPlayers = Physics.OverlapSphere(transform.position, 50f);
            
            foreach (var collider in nearbyPlayers)
            {
                var player = collider.GetComponent<PlayerController>();
                if (player != null && player != playerController)
                {
                    // Highlight enemy for brief moment
                    StartCoroutine(HighlightEnemy(player.gameObject));
                }
            }
            
            yield return null;
        }
        
        IEnumerator HighlightEnemy(GameObject enemy)
        {
            // Add highlight effect
            var renderers = enemy.GetComponentsInChildren<Renderer>();
            var originalColors = new Color[renderers.Length];
            
            for (int i = 0; i < renderers.Length; i++)
            {
                originalColors[i] = renderers[i].material.color;
                renderers[i].material.color = Color.red;
            }
            
            yield return new WaitForSeconds(1f);
            
            // Restore original colors
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null)
                {
                    renderers[i].material.color = originalColors[i];
                }
            }
        }
        
        IEnumerator TelepathyEffect()
        {
            while (activeMutations.Contains(MutationType.Telepathy))
            {
                // Show enemy health bars
                var enemies = FindObjectsOfType<PlayerController>();
                
                foreach (var enemy in enemies)
                {
                    if (enemy != playerController && enemy.isAlive)
                    {
                        // Show health bar above enemy
                        // This would require UI implementation
                    }
                }
                
                yield return new WaitForSeconds(0.1f);
            }
        }
        
        // Handle mutation-specific damage modifications
        public float ModifyDamageReceived(float damage)
        {
            float modifiedDamage = damage;
            
            if (activeMutations.Contains(MutationType.IronSkin))
            {
                modifiedDamage *= 0.5f; // 50% damage reduction
            }
            
            if (activeMutations.Contains(MutationType.GlassBones))
            {
                modifiedDamage *= 1.5f; // 50% more damage
            }
            
            return modifiedDamage;
        }
        
        public float ModifyDamageDealt(float damage)
        {
            float modifiedDamage = damage;
            
            if (activeMutations.Contains(MutationType.Berserker))
            {
                float healthRatio = playerController.health / playerController.maxHealth;
                if (healthRatio < 0.3f) // Below 30% health
                {
                    modifiedDamage *= 2f; // Double damage
                }
            }
            
            if (activeMutations.Contains(MutationType.Pacifist))
            {
                modifiedDamage = 0f; // Cannot deal damage
            }
            
            return modifiedDamage;
        }
        
        public bool HasMutation(MutationType mutation)
        {
            return activeMutations.Contains(mutation);
        }
        
        public List<MutationType> GetActiveMutations()
        {
            return new List<MutationType>(activeMutations);
        }
    }
}