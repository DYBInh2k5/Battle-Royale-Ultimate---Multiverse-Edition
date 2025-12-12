using UnityEngine;
using Mirror;
using System.Collections;

namespace BattleRoyale.Dimensional
{
    public class DimensionalRift : NetworkBehaviour
    {
        [Header("Rift Settings")]
        public float riftRadius = 10f;
        public DimensionType destinationDimension;
        public Transform riftCenter;
        
        [Header("Visual Effects")]
        public ParticleSystem riftParticles;
        public Material riftMaterial;
        public AudioSource riftAudio;
        public Light riftLight;
        
        [Header("Dimension Properties")]
        public float gravityMultiplier = 1f;
        public Color dimensionTint = Color.white;
        public float timeScale = 1f;
        public bool hasHostileEntities = false;
        
        private List<PlayerController> playersInRift = new List<PlayerController>();
        private Collider riftCollider;
        
        void Start()
        {
            riftCollider = GetComponent<Collider>();
            
            if (riftParticles != null)
            {
                riftParticles.Play();
            }
            
            if (riftAudio != null)
            {
                riftAudio.Play();
            }
            
            // Animate rift opening
            StartCoroutine(OpenRift());
        }
        
        IEnumerator OpenRift()
        {
            float openTime = 3f;
            float elapsed = 0f;
            
            Vector3 startScale = Vector3.zero;
            Vector3 targetScale = Vector3.one;
            
            while (elapsed < openTime)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / openTime;
                
                transform.localScale = Vector3.Lerp(startScale, targetScale, t);
                
                if (riftLight != null)
                {
                    riftLight.intensity = Mathf.Lerp(0f, 5f, t);
                }
                
                yield return null;
            }
            
            // Rift is now fully open
            RpcRiftOpened();
        }
        
        void OnTriggerEnter(Collider other)
        {
            if (!isServer) return;
            
            var player = other.GetComponent<PlayerController>();
            if (player != null && !playersInRift.Contains(player))
            {
                TransportPlayerToDimension(player);
            }
        }
        
        void OnTriggerExit(Collider other)
        {
            if (!isServer) return;
            
            var player = other.GetComponent<PlayerController>();
            if (player != null && playersInRift.Contains(player))
            {
                ReturnPlayerFromDimension(player);
            }
        }
        
        [Server]
        void TransportPlayerToDimension(PlayerController player)
        {
            playersInRift.Add(player);
            
            // Apply dimension effects
            var dimensionController = player.GetComponent<DimensionController>();
            if (dimensionController == null)
            {
                dimensionController = player.gameObject.AddComponent<DimensionController>();
            }
            
            dimensionController.EnterDimension(destinationDimension, this);
            
            RpcPlayerEnteredDimension(player.netId, destinationDimension);
        }
        
        [Server]
        void ReturnPlayerFromDimension(PlayerController player)
        {
            playersInRift.Remove(player);
            
            var dimensionController = player.GetComponent<DimensionController>();
            if (dimensionController != null)
            {
                dimensionController.ExitDimension();
            }
            
            RpcPlayerExitedDimension(player.netId);
        }
        
        [ClientRpc]
        void RpcRiftOpened()
        {
            UIManager.Instance?.ShowDimensionalRiftNotification(destinationDimension);
        }
        
        [ClientRpc]
        void RpcPlayerEnteredDimension(uint playerId, DimensionType dimension)
        {
            var player = NetworkClient.spawned[playerId];
            if (player != null)
            {
                ApplyDimensionVisualEffects(player.gameObject, dimension);
            }
        }
        
        [ClientRpc]
        void RpcPlayerExitedDimension(uint playerId)
        {
            var player = NetworkClient.spawned[playerId];
            if (player != null)
            {
                RemoveDimensionVisualEffects(player.gameObject);
            }
        }
        
        void ApplyDimensionVisualEffects(GameObject player, DimensionType dimension)
        {
            switch (dimension)
            {
                case DimensionType.ShadowRealm:
                    ApplyShadowRealmEffects(player);
                    break;
                case DimensionType.MirrorWorld:
                    ApplyMirrorWorldEffects(player);
                    break;
                case DimensionType.TimeVortex:
                    ApplyTimeVortexEffects(player);
                    break;
                case DimensionType.AntiGravity:
                    ApplyAntiGravityEffects(player);
                    break;
            }
        }
        
        void ApplyShadowRealmEffects(GameObject player)
        {
            // Dark, spooky atmosphere
            Camera playerCamera = player.GetComponentInChildren<Camera>();
            if (playerCamera != null)
            {
                // Add dark filter
                playerCamera.backgroundColor = Color.black;
            }
            
            // Reduce visibility
            RenderSettings.fogDensity = 0.1f;
            RenderSettings.fogColor = Color.black;
        }
        
        void ApplyMirrorWorldEffects(GameObject player)
        {
            // Everything is mirrored/reversed
            Camera playerCamera = player.GetComponentInChildren<Camera>();
            if (playerCamera != null)
            {
                // Flip camera horizontally
                playerCamera.transform.localScale = new Vector3(-1, 1, 1);
            }
        }
        
        void ApplyTimeVortexEffects(GameObject player)
        {
            // Time moves differently
            Time.timeScale = timeScale;
            
            // Visual distortion effects
            Camera playerCamera = player.GetComponentInChildren<Camera>();
            if (playerCamera != null)
            {
                // Add time distortion post-processing
            }
        }
        
        void ApplyAntiGravityEffects(GameObject player)
        {
            // Reverse or reduce gravity
            Physics.gravity = new Vector3(0, 9.81f * gravityMultiplier, 0);
        }
        
        void RemoveDimensionVisualEffects(GameObject player)
        {
            // Reset all effects to normal
            Camera playerCamera = player.GetComponentInChildren<Camera>();
            if (playerCamera != null)
            {
                playerCamera.backgroundColor = Color.blue; // Sky color
                playerCamera.transform.localScale = Vector3.one;
            }
            
            // Reset fog
            RenderSettings.fogDensity = 0.01f;
            RenderSettings.fogColor = Color.gray;
            
            // Reset time
            Time.timeScale = 1f;
            
            // Reset gravity
            Physics.gravity = new Vector3(0, -9.81f, 0);
        }
        
        public void CloseRift()
        {
            StartCoroutine(CloseRiftAnimation());
        }
        
        IEnumerator CloseRiftAnimation()
        {
            // Return all players first
            foreach (var player in playersInRift.ToArray())
            {
                ReturnPlayerFromDimension(player);
            }
            
            float closeTime = 2f;
            float elapsed = 0f;
            
            Vector3 startScale = transform.localScale;
            Vector3 targetScale = Vector3.zero;
            
            while (elapsed < closeTime)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / closeTime;
                
                transform.localScale = Vector3.Lerp(startScale, targetScale, t);
                
                if (riftLight != null)
                {
                    riftLight.intensity = Mathf.Lerp(5f, 0f, t);
                }
                
                yield return null;
            }
            
            // Destroy rift
            if (isServer)
            {
                NetworkServer.Destroy(gameObject);
            }
        }
        
        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.magenta;
            Gizmos.DrawWireSphere(transform.position, riftRadius);
        }
    }
    
    public enum DimensionType
    {
        Normal,
        ShadowRealm,    // Dark, spooky dimension
        MirrorWorld,    // Everything is reversed
        TimeVortex,     // Time moves differently
        AntiGravity,    // Gravity is reversed
        PsychedelicRealm // Colors and reality are distorted
    }
}