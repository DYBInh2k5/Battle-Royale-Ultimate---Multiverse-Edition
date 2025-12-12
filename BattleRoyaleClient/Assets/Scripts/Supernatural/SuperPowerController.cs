using UnityEngine;
using Mirror;
using System.Collections;
using System.Collections.Generic;

namespace BattleRoyale.Supernatural
{
    public class SuperPowerController : NetworkBehaviour
    {
        [Header("Active Powers")]
        public List<SuperPower> activePowers = new List<SuperPower>();
        
        [Header("Power Effects")]
        public ParticleSystem teleportEffect;
        public ParticleSystem invisibilityEffect;
        public ParticleSystem speedEffect;
        public ParticleSystem flightEffect;
        
        private PlayerController playerController;
        private Renderer[] playerRenderers;
        private Dictionary<SuperPowerType, float> powerCooldowns = new Dictionary<SuperPowerType, float>();
        
        // Power states
        private bool isInvisible = false;
        private bool hasSuperspeed = false;
        private bool canFly = false;
        private bool hasXRayVision = false;
        
        void Start()
        {
            playerController = GetComponent<PlayerController>();
            playerRenderers = GetComponentsInChildren<Renderer>();
        }
        
        void Update()
        {
            if (!isLocalPlayer) return;
            
            HandlePowerInput();
            UpdatePowerCooldowns();
        }
        
        void HandlePowerInput()
        {
            // Teleportation - T key
            if (Input.GetKeyDown(KeyCode.T))
            {
                UsePower(SuperPowerType.Teleportation);
            }
            
            // Invisibility - I key
            if (Input.GetKeyDown(KeyCode.I))
            {
                UsePower(SuperPowerType.Invisibility);
            }
            
            // Super Speed - Hold Shift + Ctrl
            if (Input.GetKey(KeyCode.LeftShift) && Input.GetKey(KeyCode.LeftControl))
            {
                UsePower(SuperPowerType.SuperSpeed);
            }
            
            // Flight - Space + Ctrl
            if (Input.GetKey(KeyCode.Space) && Input.GetKey(KeyCode.LeftControl))
            {
                UsePower(SuperPowerType.Flight);
            }
            
            // X-Ray Vision - X key
            if (Input.GetKeyDown(KeyCode.X))
            {
                UsePower(SuperPowerType.XRayVision);
            }
            
            // Telekinesis - Mouse Middle Button
            if (Input.GetMouseButtonDown(2))
            {
                UsePower(SuperPowerType.Telekinesis);
            }
        }
        
        void UsePower(SuperPowerType powerType)
        {
            var power = activePowers.Find(p => p.type == powerType);
            if (power == null) return;
            
            if (powerCooldowns.ContainsKey(powerType) && powerCooldowns[powerType] > 0)
            {
                UIManager.Instance?.ShowPowerCooldown(powerType, powerCooldowns[powerType]);
                return;
            }
            
            switch (powerType)
            {
                case SuperPowerType.Teleportation:
                    CmdTeleport();
                    break;
                case SuperPowerType.Invisibility:
                    CmdToggleInvisibility();
                    break;
                case SuperPowerType.SuperSpeed:
                    CmdActivateSuperspeed();
                    break;
                case SuperPowerType.Flight:
                    CmdToggleFlight();
                    break;
                case SuperPowerType.XRayVision:
                    CmdToggleXRayVision();
                    break;
                case SuperPowerType.Telekinesis:
                    CmdUseTelekinesis();
                    break;
            }
            
            powerCooldowns[powerType] = power.cooldown;
        }
        
        [Command]
        void CmdTeleport()
        {
            // Teleport to where player is looking
            Camera playerCamera = Camera.main;
            if (playerCamera == null) return;
            
            Ray ray = playerCamera.ScreenPointToRay(new Vector3(Screen.width / 2, Screen.height / 2, 0));
            
            if (Physics.Raycast(ray, out RaycastHit hit, 50f))
            {
                Vector3 teleportPos = hit.point + Vector3.up * 2f;
                
                // Check if position is safe
                if (!Physics.CheckSphere(teleportPos, 1f))
                {
                    RpcTeleportEffect(transform.position);
                    transform.position = teleportPos;
                    RpcTeleportEffect(teleportPos);
                }
            }
        }
        
        [Command]
        void CmdToggleInvisibility()
        {
            isInvisible = !isInvisible;
            RpcSetInvisibility(isInvisible);
            
            if (isInvisible)
            {
                StartCoroutine(InvisibilityTimer());
            }
        }
        
        IEnumerator InvisibilityTimer()
        {
            yield return new WaitForSeconds(10f); // 10 seconds invisibility
            
            if (isInvisible)
            {
                isInvisible = false;
                RpcSetInvisibility(false);
            }
        }
        
        [Command]
        void CmdActivateSuperspeed()
        {
            if (!hasSuperspeed)
            {
                hasSuperspeed = true;
                RpcActivateSuperspeed();
                StartCoroutine(SuperspeedTimer());
            }
        }
        
        IEnumerator SuperspeedTimer()
        {
            yield return new WaitForSeconds(8f); // 8 seconds super speed
            
            hasSuperspeed = false;
            RpcDeactivateSuperspeed();
        }
        
        [Command]
        void CmdToggleFlight()
        {
            canFly = !canFly;
            RpcSetFlight(canFly);
            
            if (canFly)
            {
                StartCoroutine(FlightTimer());
            }
        }
        
        IEnumerator FlightTimer()
        {
            yield return new WaitForSeconds(15f); // 15 seconds flight
            
            if (canFly)
            {
                canFly = false;
                RpcSetFlight(false);
            }
        }
        
        [Command]
        void CmdToggleXRayVision()
        {
            hasXRayVision = !hasXRayVision;
            RpcSetXRayVision(hasXRayVision);
            
            if (hasXRayVision)
            {
                StartCoroutine(XRayVisionTimer());
            }
        }
        
        IEnumerator XRayVisionTimer()
        {
            yield return new WaitForSeconds(12f); // 12 seconds X-ray vision
            
            if (hasXRayVision)
            {
                hasXRayVision = false;
                RpcSetXRayVision(false);
            }
        }
        
        [Command]
        void CmdUseTelekinesis()
        {
            // Find objects in front of player
            Camera playerCamera = Camera.main;
            if (playerCamera == null) return;
            
            Ray ray = playerCamera.ScreenPointToRay(new Vector3(Screen.width / 2, Screen.height / 2, 0));
            
            if (Physics.Raycast(ray, out RaycastHit hit, 20f))
            {
                var rigidbody = hit.collider.GetComponent<Rigidbody>();
                if (rigidbody != null)
                {
                    // Launch object away
                    Vector3 force = ray.direction * 1000f;
                    rigidbody.AddForce(force);
                    
                    RpcTelekinesisEffect(hit.point);
                }
            }
        }
        
        [ClientRpc]
        void RpcTeleportEffect(Vector3 position)
        {
            if (teleportEffect != null)
            {
                teleportEffect.transform.position = position;
                teleportEffect.Play();
            }
        }
        
        [ClientRpc]
        void RpcSetInvisibility(bool invisible)
        {
            float alpha = invisible ? 0.1f : 1f;
            
            foreach (var renderer in playerRenderers)
            {
                if (renderer != null)
                {
                    var materials = renderer.materials;
                    foreach (var material in materials)
                    {
                        if (material.HasProperty("_Color"))
                        {
                            Color color = material.color;
                            color.a = alpha;
                            material.color = color;
                        }
                    }
                }
            }
            
            if (invisible && invisibilityEffect != null)
            {
                invisibilityEffect.Play();
            }
        }
        
        [ClientRpc]
        void RpcActivateSuperspeed()
        {
            if (playerController != null)
            {
                playerController.walkSpeed *= 3f;
                playerController.runSpeed *= 3f;
            }
            
            if (speedEffect != null)
            {
                speedEffect.Play();
            }
        }
        
        [ClientRpc]
        void RpcDeactivateSuperspeed()
        {
            if (playerController != null)
            {
                playerController.walkSpeed /= 3f;
                playerController.runSpeed /= 3f;
            }
            
            if (speedEffect != null)
            {
                speedEffect.Stop();
            }
        }
        
        [ClientRpc]
        void RpcSetFlight(bool flying)
        {
            var characterController = GetComponent<CharacterController>();
            if (characterController != null)
            {
                // Disable gravity for flight
                // Implementation depends on your movement system
            }
            
            if (flying && flightEffect != null)
            {
                flightEffect.Play();
            }
            else if (flightEffect != null)
            {
                flightEffect.Stop();
            }
        }
        
        [ClientRpc]
        void RpcSetXRayVision(bool enabled)
        {
            if (isLocalPlayer)
            {
                // Enable X-ray vision shader
                Camera playerCamera = Camera.main;
                if (playerCamera != null)
                {
                    // Add X-ray vision post-processing effect
                    // This would require custom shaders
                }
            }
        }
        
        [ClientRpc]
        void RpcTelekinesisEffect(Vector3 position)
        {
            // Show telekinesis visual effect
            Debug.Log($"Telekinesis used at {position}");
        }
        
        void UpdatePowerCooldowns()
        {
            var keys = new List<SuperPowerType>(powerCooldowns.Keys);
            
            foreach (var key in keys)
            {
                if (powerCooldowns[key] > 0)
                {
                    powerCooldowns[key] -= Time.deltaTime;
                    
                    if (powerCooldowns[key] <= 0)
                    {
                        powerCooldowns[key] = 0;
                        UIManager.Instance?.ShowPowerReady(key);
                    }
                }
            }
        }
        
        public void GrantPower(SuperPower power)
        {
            if (!activePowers.Exists(p => p.type == power.type))
            {
                activePowers.Add(power);
                UIManager.Instance?.ShowPowerGranted(power);
            }
        }
        
        public void RemoveAllPowers()
        {
            activePowers.Clear();
            powerCooldowns.Clear();
            
            // Reset all power states
            if (isInvisible)
            {
                isInvisible = false;
                RpcSetInvisibility(false);
            }
            
            if (hasSuperspeed)
            {
                hasSuperspeed = false;
                RpcDeactivateSuperspeed();
            }
            
            if (canFly)
            {
                canFly = false;
                RpcSetFlight(false);
            }
            
            if (hasXRayVision)
            {
                hasXRayVision = false;
                RpcSetXRayVision(false);
            }
        }
        
        public bool HasPower(SuperPowerType powerType)
        {
            return activePowers.Exists(p => p.type == powerType);
        }
    }
}