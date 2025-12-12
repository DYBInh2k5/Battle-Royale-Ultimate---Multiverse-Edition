using UnityEngine;
using Mirror;
using System.Collections;
using System.Collections.Generic;

namespace BattleRoyale.Reality
{
    public class RealityGlitch : NetworkBehaviour
    {
        [Header("Glitch Settings")]
        public float glitchChance = 0.02f; // 2% chance per minute
        public GlitchType[] possibleGlitches;
        
        [Header("Visual Effects")]
        public Material glitchMaterial;
        public ParticleSystem glitchParticles;
        public AudioSource glitchAudio;
        public AudioClip[] glitchSounds;
        
        [Header("Matrix Effects")]
        public GameObject matrixRainPrefab;
        public Material matrixMaterial;
        
        [SyncVar]
        public GlitchType currentGlitch = GlitchType.None;
        
        private Camera mainCamera;
        private List<GameObject> duplicatedObjects = new List<GameObject>();
        
        void Start()
        {
            mainCamera = Camera.main;
            
            if (isServer)
            {
                StartCoroutine(RealityGlitchLoop());
            }
        }
        
        IEnumerator RealityGlitchLoop()
        {
            while (true)
            {
                yield return new WaitForSeconds(60f); // Check every minute
                
                if (Random.Range(0f, 1f) < glitchChance && currentGlitch == GlitchType.None)
                {
                    TriggerRandomGlitch();
                }
            }
        }
        
        [Server]
        void TriggerRandomGlitch()
        {
            var glitchType = (GlitchType)Random.Range(1, System.Enum.GetValues(typeof(GlitchType)).Length);
            
            switch (glitchType)
            {
                case GlitchType.MatrixMode:
                    StartMatrixMode();
                    break;
                case GlitchType.DuplicateReality:
                    DuplicateReality();
                    break;
                case GlitchType.InvertedControls:
                    InvertControls();
                    break;
                case GlitchType.ColorSwap:
                    SwapColors();
                    break;
                case GlitchType.GravityFlicker:
                    FlickerGravity();
                    break;
                case GlitchType.TimeStutter:
                    StutterTime();
                    break;
                case GlitchType.FakeWalls:
                    CreateFakeWalls();
                    break;
                case GlitchType.MirrorWorld:
                    EnterMirrorWorld();
                    break;
            }
            
            currentGlitch = glitchType;
            RpcAnnounceGlitch(glitchType);
        }
        
        [Server]
        void StartMatrixMode()
        {
            RpcStartMatrixMode();
            StartCoroutine(MatrixModeTimer());
        }
        
        IEnumerator MatrixModeTimer()
        {
            yield return new WaitForSeconds(120f); // 2 minutes
            RpcEndMatrixMode();
            currentGlitch = GlitchType.None;
        }
        
        [ClientRpc]
        void RpcStartMatrixMode()
        {
            // Spawn matrix rain effect
            if (matrixRainPrefab != null && mainCamera != null)
            {
                GameObject matrixRain = Instantiate(matrixRainPrefab, mainCamera.transform);
                matrixRain.name = "MatrixRain";
            }
            
            // Apply green tint to everything
            if (mainCamera != null)
            {
                mainCamera.backgroundColor = Color.black;
            }
            
            // Change all materials to matrix style
            ApplyMatrixMaterials();
        }
        
        [ClientRpc]
        void RpcEndMatrixMode()
        {
            // Remove matrix effects
            var matrixRain = GameObject.Find("MatrixRain");
            if (matrixRain != null)
            {
                Destroy(matrixRain);
            }
            
            // Reset camera
            if (mainCamera != null)
            {
                mainCamera.backgroundColor = Color.blue; // Sky color
            }
            
            RestoreOriginalMaterials();
        }
        
        void ApplyMatrixMaterials()
        {
            if (matrixMaterial == null) return;
            
            var renderers = FindObjectsOfType<Renderer>();
            foreach (var renderer in renderers)
            {
                // Store original materials
                var originalMaterials = renderer.materials;
                
                // Apply matrix material
                var newMaterials = new Material[originalMaterials.Length];
                for (int i = 0; i < newMaterials.Length; i++)
                {
                    newMaterials[i] = matrixMaterial;
                }
                renderer.materials = newMaterials;
            }
        }
        
        void RestoreOriginalMaterials()
        {
            // This would require storing original materials
            // Simplified implementation
        }
        
        [Server]
        void DuplicateReality()
        {
            RpcDuplicateReality();
            StartCoroutine(DuplicateRealityTimer());
        }
        
        IEnumerator DuplicateRealityTimer()
        {
            yield return new WaitForSeconds(90f); // 1.5 minutes
            RpcRemoveDuplicates();
            currentGlitch = GlitchType.None;
        }
        
        [ClientRpc]
        void RpcDuplicateReality()
        {
            // Duplicate all players and objects
            var players = FindObjectsOfType<PlayerController>();
            
            foreach (var player in players)
            {
                // Create duplicate at offset position
                Vector3 duplicatePos = player.transform.position + Vector3.right * 5f;
                GameObject duplicate = Instantiate(player.gameObject, duplicatePos, player.transform.rotation);
                
                // Remove all scripts from duplicate (make it visual only)
                var scripts = duplicate.GetComponents<MonoBehaviour>();
                foreach (var script in scripts)
                {
                    Destroy(script);
                }
                
                // Make it semi-transparent
                MakeSemiTransparent(duplicate);
                
                duplicatedObjects.Add(duplicate);
            }
        }
        
        [ClientRpc]
        void RpcRemoveDuplicates()
        {
            foreach (var duplicate in duplicatedObjects)
            {
                if (duplicate != null)
                {
                    Destroy(duplicate);
                }
            }
            duplicatedObjects.Clear();
        }
        
        void MakeSemiTransparent(GameObject obj)
        {
            var renderers = obj.GetComponentsInChildren<Renderer>();
            
            foreach (var renderer in renderers)
            {
                var materials = renderer.materials;
                foreach (var material in materials)
                {
                    if (material.HasProperty("_Color"))
                    {
                        Color color = material.color;
                        color.a = 0.3f;
                        material.color = color;
                    }
                }
            }
        }
        
        [Server]
        void InvertControls()
        {
            RpcInvertControls();
            StartCoroutine(InvertControlsTimer());
        }
        
        IEnumerator InvertControlsTimer()
        {
            yield return new WaitForSeconds(60f); // 1 minute
            RpcRestoreControls();
            currentGlitch = GlitchType.None;
        }
        
        [ClientRpc]
        void RpcInvertControls()
        {
            // Invert input for all players
            // This would require modifying the input system
            UIManager.Instance?.ShowGlitchNotification("Controls Inverted!");
        }
        
        [ClientRpc]
        void RpcRestoreControls()
        {
            // Restore normal controls
            UIManager.Instance?.ShowGlitchNotification("Controls Restored");
        }
        
        [Server]
        void SwapColors()
        {
            RpcSwapColors();
            StartCoroutine(ColorSwapTimer());
        }
        
        IEnumerator ColorSwapTimer()
        {
            yield return new WaitForSeconds(45f); // 45 seconds
            RpcRestoreColors();
            currentGlitch = GlitchType.None;
        }
        
        [ClientRpc]
        void RpcSwapColors()
        {
            // Swap all colors randomly
            var renderers = FindObjectsOfType<Renderer>();
            
            foreach (var renderer in renderers)
            {
                var materials = renderer.materials;
                foreach (var material in materials)
                {
                    if (material.HasProperty("_Color"))
                    {
                        // Generate random color
                        Color randomColor = new Color(
                            Random.Range(0f, 1f),
                            Random.Range(0f, 1f),
                            Random.Range(0f, 1f),
                            material.color.a
                        );
                        material.color = randomColor;
                    }
                }
            }
        }
        
        [ClientRpc]
        void RpcRestoreColors()
        {
            // This would restore original colors
            // Simplified implementation
        }
        
        [Server]
        void FlickerGravity()
        {
            StartCoroutine(GravityFlickerEffect());
        }
        
        IEnumerator GravityFlickerEffect()
        {
            for (int i = 0; i < 10; i++) // Flicker 10 times
            {
                RpcFlipGravity();
                yield return new WaitForSeconds(2f);
                RpcRestoreGravity();
                yield return new WaitForSeconds(1f);
            }
            
            currentGlitch = GlitchType.None;
        }
        
        [ClientRpc]
        void RpcFlipGravity()
        {
            Physics.gravity = new Vector3(0, 9.81f, 0); // Upward gravity
        }
        
        [ClientRpc]
        void RpcRestoreGravity()
        {
            Physics.gravity = new Vector3(0, -9.81f, 0); // Normal gravity
        }
        
        [Server]
        void StutterTime()
        {
            StartCoroutine(TimeStutterEffect());
        }
        
        IEnumerator TimeStutterEffect()
        {
            for (int i = 0; i < 20; i++) // Stutter 20 times
            {
                RpcSlowTime();
                yield return new WaitForSecondsRealtime(0.5f);
                RpcNormalTime();
                yield return new WaitForSecondsRealtime(0.3f);
            }
            
            currentGlitch = GlitchType.None;
        }
        
        [ClientRpc]
        void RpcSlowTime()
        {
            Time.timeScale = 0.1f; // Very slow
        }
        
        [ClientRpc]
        void RpcNormalTime()
        {
            Time.timeScale = 1f; // Normal speed
        }
        
        [Server]
        void CreateFakeWalls()
        {
            RpcCreateFakeWalls();
            StartCoroutine(FakeWallsTimer());
        }
        
        IEnumerator FakeWallsTimer()
        {
            yield return new WaitForSeconds(180f); // 3 minutes
            RpcRemoveFakeWalls();
            currentGlitch = GlitchType.None;
        }
        
        [ClientRpc]
        void RpcCreateFakeWalls()
        {
            // Create invisible walls that look solid but can be walked through
            // And solid walls that look like they can be walked through
            
            UIManager.Instance?.ShowGlitchNotification("Reality is not what it seems...");
        }
        
        [ClientRpc]
        void RpcRemoveFakeWalls()
        {
            // Remove fake walls
        }
        
        [Server]
        void EnterMirrorWorld()
        {
            RpcEnterMirrorWorld();
            StartCoroutine(MirrorWorldTimer());
        }
        
        IEnumerator MirrorWorldTimer()
        {
            yield return new WaitForSeconds(150f); // 2.5 minutes
            RpcExitMirrorWorld();
            currentGlitch = GlitchType.None;
        }
        
        [ClientRpc]
        void RpcEnterMirrorWorld()
        {
            // Mirror the entire world horizontally
            if (mainCamera != null)
            {
                mainCamera.transform.localScale = new Vector3(-1, 1, 1);
            }
            
            UIManager.Instance?.ShowGlitchNotification("Welcome to the Mirror World");
        }
        
        [ClientRpc]
        void RpcExitMirrorWorld()
        {
            // Restore normal world
            if (mainCamera != null)
            {
                mainCamera.transform.localScale = Vector3.one;
            }
        }
        
        [ClientRpc]
        void RpcAnnounceGlitch(GlitchType glitchType)
        {
            string message = glitchType switch
            {
                GlitchType.MatrixMode => "🔴 REALITY.EXE HAS STOPPED WORKING",
                GlitchType.DuplicateReality => "👥 REALITY DUPLICATED - TRUST NO ONE",
                GlitchType.InvertedControls => "🔄 NEURAL PATHWAYS SCRAMBLED",
                GlitchType.ColorSwap => "🌈 COLOR SPECTRUM CORRUPTED",
                GlitchType.GravityFlicker => "⚡ GRAVITY GENERATOR MALFUNCTIONING",
                GlitchType.TimeStutter => "⏰ TIME STREAM UNSTABLE",
                GlitchType.FakeWalls => "🧱 REALITY INTEGRITY COMPROMISED",
                GlitchType.MirrorWorld => "🪞 DIMENSIONAL MIRROR ACTIVATED",
                _ => "❓ UNKNOWN REALITY ANOMALY DETECTED"
            };
            
            UIManager.Instance?.ShowGlitchNotification(message);
            
            // Play glitch sound
            if (glitchAudio != null && glitchSounds.Length > 0)
            {
                var sound = glitchSounds[Random.Range(0, glitchSounds.Length)];
                glitchAudio.PlayOneShot(sound);
            }
        }
    }
    
    public enum GlitchType
    {
        None,
        MatrixMode,         // Everything becomes Matrix-style
        DuplicateReality,   // Everything appears twice
        InvertedControls,   // All controls are reversed
        ColorSwap,          // All colors are randomized
        GravityFlicker,     // Gravity randomly flips
        TimeStutter,        // Time randomly slows/speeds up
        FakeWalls,          // Walls that look solid but aren't (and vice versa)
        MirrorWorld         // Everything is horizontally mirrored
    }
}