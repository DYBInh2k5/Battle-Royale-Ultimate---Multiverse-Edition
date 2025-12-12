using UnityEngine;
using Mirror;
using System.Collections;

namespace BattleRoyale.Dimensional
{
    public class DimensionController : NetworkBehaviour
    {
        [Header("Current Dimension")]
        [SyncVar]
        public DimensionType currentDimension = DimensionType.Normal;
        
        [Header("Dimension Effects")]
        public ParticleSystem dimensionAura;
        public AudioSource dimensionAudio;
        
        private PlayerController playerController;
        private DimensionalRift currentRift;
        private Vector3 originalGravity;
        private float originalTimeScale;
        
        // Dimension-specific abilities
        private bool canPhaseThrough = false;
        private bool hasEnhancedSpeed = false;
        private bool canSeeHiddenItems = false;
        
        void Start()
        {
            playerController = GetComponent<PlayerController>();
            originalGravity = Physics.gravity;
            originalTimeScale = Time.timeScale;
        }
        
        void Update()
        {
            if (!isLocalPlayer) return;
            
            HandleDimensionAbilities();
        }
        
        void HandleDimensionAbilities()
        {
            switch (currentDimension)
            {
                case DimensionType.ShadowRealm:
                    HandleShadowRealmAbilities();
                    break;
                case DimensionType.MirrorWorld:
                    HandleMirrorWorldAbilities();
                    break;
                case DimensionType.TimeVortex:
                    HandleTimeVortexAbilities();
                    break;
                case DimensionType.AntiGravity:
                    HandleAntiGravityAbilities();
                    break;
                case DimensionType.PsychedelicRealm:
                    HandlePsychedelicAbilities();
                    break;
            }
        }
        
        void HandleShadowRealmAbilities()
        {
            // In Shadow Realm, player can phase through walls
            if (Input.GetKey(KeyCode.LeftAlt))
            {
                EnablePhasing(true);
            }
            else
            {
                EnablePhasing(false);
            }
            
            // Enhanced stealth - harder to detect
            if (playerController != null)
            {
                // Reduce footstep sounds, muzzle flash visibility, etc.
            }
        }
        
        void HandleMirrorWorldAbilities()
        {
            // In Mirror World, controls are reversed
            // This would be handled in the input system
            
            // Can see through illusions and fake walls
            canSeeHiddenItems = true;
        }
        
        void HandleTimeVortexAbilities()
        {
            // Can slow down time for short bursts
            if (Input.GetKeyDown(KeyCode.Z))
            {
                CmdSlowTime();
            }
            
            // Can see brief glimpses of the future (enemy positions)
            if (Input.GetKeyDown(KeyCode.C))
            {
                CmdPredictFuture();
            }
        }
        
        void HandleAntiGravityAbilities()
        {
            // Enhanced jumping and floating
            if (Input.GetKey(KeyCode.Space))
            {
                ApplyAntiGravityMovement();
            }
            
            // Can walk on walls and ceilings
            if (Input.GetKey(KeyCode.LeftControl))
            {
                EnableWallWalking(true);
            }
            else
            {
                EnableWallWalking(false);
            }
        }
        
        void HandlePsychedelicAbilities()
        {
            // Reality is distorted - can create illusions
            if (Input.GetKeyDown(KeyCode.Q))
            {
                CmdCreateIllusion();
            }
            
            // Can see through walls (everything is transparent)
            canSeeHiddenItems = true;
        }
        
        public void EnterDimension(DimensionType dimension, DimensionalRift rift)
        {
            currentDimension = dimension;
            currentRift = rift;
            
            ApplyDimensionEffects(dimension);
            
            if (dimensionAura != null)
            {
                dimensionAura.Play();
            }
            
            UIManager.Instance?.ShowDimensionEntered(dimension);
        }
        
        public void ExitDimension()
        {
            RemoveDimensionEffects(currentDimension);
            
            currentDimension = DimensionType.Normal;
            currentRift = null;
            
            if (dimensionAura != null)
            {
                dimensionAura.Stop();
            }
            
            UIManager.Instance?.ShowDimensionExited();
        }
        
        void ApplyDimensionEffects(DimensionType dimension)
        {
            switch (dimension)
            {
                case DimensionType.ShadowRealm:
                    // Reduce visibility, increase stealth
                    break;
                case DimensionType.MirrorWorld:
                    // Reverse controls, mirror visuals
                    break;
                case DimensionType.TimeVortex:
                    // Time distortion effects
                    break;
                case DimensionType.AntiGravity:
                    // Modify gravity and movement
                    break;
                case DimensionType.PsychedelicRealm:
                    // Visual distortions, enhanced perception
                    break;
            }
        }
        
        void RemoveDimensionEffects(DimensionType dimension)
        {
            // Reset all dimension-specific effects
            EnablePhasing(false);
            EnableWallWalking(false);
            canSeeHiddenItems = false;
            hasEnhancedSpeed = false;
            
            // Reset physics
            Physics.gravity = originalGravity;
            Time.timeScale = originalTimeScale;
        }
        
        void EnablePhasing(bool enabled)
        {
            canPhaseThrough = enabled;
            
            // Toggle collision with walls
            var collider = GetComponent<Collider>();
            if (collider != null)
            {
                // This would require custom collision layers
                // collider.isTrigger = enabled;
            }
        }
        
        void EnableWallWalking(bool enabled)
        {
            // Modify gravity direction based on surface normal
            if (enabled)
            {
                // Raycast to find surface normal and adjust gravity
                RaycastHit hit;
                if (Physics.Raycast(transform.position, -transform.up, out hit, 2f))
                {
                    Vector3 surfaceNormal = hit.normal;
                    Physics.gravity = -surfaceNormal * 9.81f;
                }
            }
            else
            {
                Physics.gravity = originalGravity;
            }
        }
        
        void ApplyAntiGravityMovement()
        {
            var rigidbody = GetComponent<Rigidbody>();
            if (rigidbody != null)
            {
                // Apply upward force to counteract gravity
                rigidbody.AddForce(Vector3.up * 20f, ForceMode.Force);
            }
        }
        
        [Command]
        void CmdSlowTime()
        {
            StartCoroutine(SlowTimeEffect());
        }
        
        IEnumerator SlowTimeEffect()
        {
            Time.timeScale = 0.3f; // Slow time to 30%
            yield return new WaitForSecondsRealtime(3f); // 3 seconds real time
            Time.timeScale = 1f; // Back to normal
        }
        
        [Command]
        void CmdPredictFuture()
        {
            // Show enemy positions for a brief moment
            RpcShowFuturePrediction();
        }
        
        [ClientRpc]
        void RpcShowFuturePrediction()
        {
            if (isLocalPlayer)
            {
                // Highlight all enemies through walls for 2 seconds
                StartCoroutine(FuturePredictionEffect());
            }
        }
        
        IEnumerator FuturePredictionEffect()
        {
            // Enable enemy highlighting
            var enemies = FindObjectsOfType<PlayerController>();
            
            foreach (var enemy in enemies)
            {
                if (enemy != playerController)
                {
                    // Add highlight effect
                    var outline = enemy.gameObject.AddComponent<Outline>();
                    outline.OutlineColor = Color.red;
                    outline.OutlineWidth = 5f;
                }
            }
            
            yield return new WaitForSeconds(2f);
            
            // Remove highlighting
            foreach (var enemy in enemies)
            {
                if (enemy != playerController)
                {
                    var outline = enemy.GetComponent<Outline>();
                    if (outline != null)
                    {
                        Destroy(outline);
                    }
                }
            }
        }
        
        [Command]
        void CmdCreateIllusion()
        {
            // Create a fake player illusion
            Vector3 illusionPos = transform.position + transform.forward * 5f;
            RpcCreatePlayerIllusion(illusionPos);
        }
        
        [ClientRpc]
        void RpcCreatePlayerIllusion(Vector3 position)
        {
            // Create a fake player that moves randomly
            GameObject illusion = Instantiate(playerController.gameObject, position, Quaternion.identity);
            
            // Remove all scripts except visual components
            var scripts = illusion.GetComponents<MonoBehaviour>();
            foreach (var script in scripts)
            {
                if (!(script is Renderer || script is Animator))
                {
                    Destroy(script);
                }
            }
            
            // Make it semi-transparent
            var renderers = illusion.GetComponentsInChildren<Renderer>();
            foreach (var renderer in renderers)
            {
                var materials = renderer.materials;
                foreach (var material in materials)
                {
                    if (material.HasProperty("_Color"))
                    {
                        Color color = material.color;
                        color.a = 0.5f;
                        material.color = color;
                    }
                }
            }
            
            // Destroy after 10 seconds
            Destroy(illusion, 10f);
        }
        
        public bool CanSeeHiddenItems()
        {
            return canSeeHiddenItems;
        }
        
        public bool CanPhaseThrough()
        {
            return canPhaseThrough;
        }
        
        public DimensionType GetCurrentDimension()
        {
            return currentDimension;
        }
    }
    
    // Helper component for outlining objects
    public class Outline : MonoBehaviour
    {
        public Color OutlineColor = Color.white;
        public float OutlineWidth = 2f;
        
        // This would require a custom outline shader
        // Implementation depends on your rendering pipeline
    }
}