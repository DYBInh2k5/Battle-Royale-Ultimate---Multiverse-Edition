using UnityEngine;
using Mirror;

namespace BattleRoyale.Vehicles
{
    [RequireComponent(typeof(Rigidbody))]
    public class VehicleSystem : NetworkBehaviour
    {
        [Header("Vehicle Settings")]
        public VehicleType vehicleType;
        public int maxPassengers = 4;
        public Transform[] seatPositions;
        public Transform[] exitPositions;
        
        [Header("Movement")]
        public float maxSpeed = 80f;
        public float acceleration = 1500f;
        public float brakeForce = 3000f;
        public float maxSteerAngle = 30f;
        public float downForce = 100f;
        
        [Header("Wheels")]
        public WheelCollider[] wheelColliders;
        public Transform[] wheelMeshes;
        
        [Header("Health")]
        [SyncVar]
        public float health = 100f;
        public float maxHealth = 100f;
        public GameObject explosionEffect;
        
        [Header("Audio")]
        public AudioSource engineAudioSource;
        public AudioClip engineSound;
        public AudioClip hornSound;
        
        [SyncVar]
        public bool isDestroyed = false;
        
        private readonly SyncList<uint> passengers = new SyncList<uint>();
        private Rigidbody rb;
        private float motorInput;
        private float steerInput;
        private bool brakeInput;
        private bool hornInput;
        
        // Network sync
        [SyncVar]
        private Vector3 networkPosition;
        [SyncVar]
        private Quaternion networkRotation;
        [SyncVar]
        private Vector3 networkVelocity;
        
        void Start()
        {
            rb = GetComponent<Rigidbody>();
            rb.centerOfMass = new Vector3(0, -0.5f, 0); // Lower center of mass for stability
            
            // Initialize passenger list
            for (int i = 0; i < maxPassengers; i++)
            {
                passengers.Add(0); // 0 means empty seat
            }
        }
        
        void Update()
        {
            if (isDestroyed) return;
            
            if (isLocalPlayer && IsDriver())
            {
                HandleInput();
                HandleMovement();
            }
            else if (!isServer)
            {
                // Interpolate position for non-drivers
                transform.position = Vector3.Lerp(transform.position, networkPosition, Time.deltaTime * 15f);
                transform.rotation = Quaternion.Lerp(transform.rotation, networkRotation, Time.deltaTime * 15f);
                rb.velocity = Vector3.Lerp(rb.velocity, networkVelocity, Time.deltaTime * 10f);
            }
            
            UpdateWheelMeshes();
            UpdateAudio();
        }
        
        void HandleInput()
        {
            motorInput = Input.GetAxis("Vertical");
            steerInput = Input.GetAxis("Horizontal");
            brakeInput = Input.GetKey(KeyCode.Space);
            hornInput = Input.GetKeyDown(KeyCode.H);
            
            if (Input.GetKeyDown(KeyCode.F))
            {
                CmdExitVehicle();
            }
        }
        
        void HandleMovement()
        {
            // Apply motor torque
            float motor = motorInput * acceleration;
            
            foreach (var wheel in wheelColliders)
            {
                if (IsRearWheel(wheel))
                {
                    wheel.motorTorque = motor;
                }
            }
            
            // Apply steering
            float steer = steerInput * maxSteerAngle;
            
            foreach (var wheel in wheelColliders)
            {
                if (IsFrontWheel(wheel))
                {
                    wheel.steerAngle = steer;
                }
            }
            
            // Apply brakes
            float brake = brakeInput ? brakeForce : 0f;
            
            foreach (var wheel in wheelColliders)
            {
                wheel.brakeTorque = brake;
            }
            
            // Apply downforce for better handling at high speeds
            rb.AddForce(-transform.up * downForce * rb.velocity.magnitude);
            
            // Update network position
            if (Vector3.Distance(transform.position, networkPosition) > 0.1f)
            {
                CmdUpdateVehicleTransform(transform.position, transform.rotation, rb.velocity);
            }
            
            // Horn
            if (hornInput)
            {
                CmdPlayHorn();
            }
        }
        
        bool IsRearWheel(WheelCollider wheel)
        {
            // Assume rear wheels are the last two in the array
            int index = System.Array.IndexOf(wheelColliders, wheel);
            return index >= wheelColliders.Length - 2;
        }
        
        bool IsFrontWheel(WheelCollider wheel)
        {
            // Assume front wheels are the first two in the array
            int index = System.Array.IndexOf(wheelColliders, wheel);
            return index < 2;
        }
        
        void UpdateWheelMeshes()
        {
            for (int i = 0; i < wheelColliders.Length; i++)
            {
                if (i < wheelMeshes.Length && wheelMeshes[i] != null)
                {
                    wheelColliders[i].GetWorldPose(out Vector3 pos, out Quaternion rot);
                    wheelMeshes[i].position = pos;
                    wheelMeshes[i].rotation = rot;
                }
            }
        }
        
        void UpdateAudio()
        {
            if (engineAudioSource != null)
            {
                float speedRatio = rb.velocity.magnitude / maxSpeed;
                engineAudioSource.pitch = Mathf.Lerp(0.5f, 2f, speedRatio);
                engineAudioSource.volume = Mathf.Lerp(0.3f, 1f, speedRatio);
            }
        }
        
        [Command(requiresAuthority = false)]
        void CmdUpdateVehicleTransform(Vector3 position, Quaternion rotation, Vector3 velocity, NetworkConnectionToClient sender = null)
        {
            networkPosition = position;
            networkRotation = rotation;
            networkVelocity = velocity;
        }
        
        [Command(requiresAuthority = false)]
        public void CmdEnterVehicle(int seatIndex, NetworkConnectionToClient sender = null)
        {
            if (sender?.identity == null) return;
            
            uint playerId = sender.identity.netId;
            
            if (seatIndex >= 0 && seatIndex < passengers.Count && passengers[seatIndex] == 0)
            {
                passengers[seatIndex] = playerId;
                
                var player = sender.identity.GetComponent<PlayerController>();
                if (player != null)
                {
                    player.EnterVehicle(this, seatIndex);
                }
                
                RpcPlayerEnteredVehicle(playerId, seatIndex);
            }
        }
        
        [Command(requiresAuthority = false)]
        public void CmdExitVehicle(NetworkConnectionToClient sender = null)
        {
            if (sender?.identity == null) return;
            
            uint playerId = sender.identity.netId;
            int seatIndex = GetPlayerSeatIndex(playerId);
            
            if (seatIndex != -1)
            {
                passengers[seatIndex] = 0;
                
                var player = sender.identity.GetComponent<PlayerController>();
                if (player != null)
                {
                    Vector3 exitPos = exitPositions[seatIndex].position;
                    player.ExitVehicle(exitPos);
                }
                
                RpcPlayerExitedVehicle(playerId, seatIndex);
            }
        }
        
        [ClientRpc]
        void RpcPlayerEnteredVehicle(uint playerId, int seatIndex)
        {
            // Update UI, show passenger info
            UIManager.Instance?.UpdateVehiclePassengers(GetPassengerCount());
        }
        
        [ClientRpc]
        void RpcPlayerExitedVehicle(uint playerId, int seatIndex)
        {
            UIManager.Instance?.UpdateVehiclePassengers(GetPassengerCount());
        }
        
        [Command(requiresAuthority = false)]
        void CmdPlayHorn(NetworkConnectionToClient sender = null)
        {
            RpcPlayHorn();
        }
        
        [ClientRpc]
        void RpcPlayHorn()
        {
            if (engineAudioSource != null && hornSound != null)
            {
                engineAudioSource.PlayOneShot(hornSound);
            }
        }
        
        [Server]
        public void TakeDamage(float damage)
        {
            if (isDestroyed) return;
            
            health -= damage;
            health = Mathf.Max(0, health);
            
            if (health <= 0)
            {
                DestroyVehicle();
            }
        }
        
        [Server]
        void DestroyVehicle()
        {
            isDestroyed = true;
            
            // Eject all passengers
            for (int i = 0; i < passengers.Count; i++)
            {
                if (passengers[i] != 0)
                {
                    var player = NetworkServer.spawned[passengers[i]].GetComponent<PlayerController>();
                    if (player != null)
                    {
                        Vector3 exitPos = exitPositions[i].position;
                        player.ExitVehicle(exitPos);
                        player.TakeDamage(25f); // Explosion damage
                    }
                }
            }
            
            RpcExplodeVehicle();
        }
        
        [ClientRpc]
        void RpcExplodeVehicle()
        {
            // Show explosion effect
            if (explosionEffect != null)
            {
                GameObject explosion = Instantiate(explosionEffect, transform.position, Quaternion.identity);
                Destroy(explosion, 5f);
            }
            
            // Disable vehicle components
            foreach (var wheel in wheelColliders)
            {
                wheel.enabled = false;
            }
            
            rb.isKinematic = true;
        }
        
        public bool IsDriver()
        {
            var localPlayer = NetworkClient.localPlayer;
            return localPlayer != null && passengers.Count > 0 && passengers[0] == localPlayer.netId;
        }
        
        public int GetPlayerSeatIndex(uint playerId)
        {
            for (int i = 0; i < passengers.Count; i++)
            {
                if (passengers[i] == playerId)
                {
                    return i;
                }
            }
            return -1;
        }
        
        public int GetPassengerCount()
        {
            int count = 0;
            foreach (uint passenger in passengers)
            {
                if (passenger != 0) count++;
            }
            return count;
        }
        
        public bool HasEmptySeats()
        {
            return GetPassengerCount() < maxPassengers;
        }
        
        void OnTriggerEnter(Collider other)
        {
            if (!isServer) return;
            
            var player = other.GetComponent<PlayerController>();
            if (player != null && HasEmptySeats())
            {
                // Show enter vehicle prompt
                RpcShowEnterPrompt(player.netId);
            }
        }
        
        void OnTriggerExit(Collider other)
        {
            if (!isServer) return;
            
            var player = other.GetComponent<PlayerController>();
            if (player != null)
            {
                RpcHideEnterPrompt(player.netId);
            }
        }
        
        [ClientRpc]
        void RpcShowEnterPrompt(uint playerId)
        {
            var localPlayer = NetworkClient.localPlayer;
            if (localPlayer != null && localPlayer.netId == playerId)
            {
                UIManager.Instance?.ShowVehicleEnterPrompt(vehicleType.ToString());
            }
        }
        
        [ClientRpc]
        void RpcHideEnterPrompt(uint playerId)
        {
            var localPlayer = NetworkClient.localPlayer;
            if (localPlayer != null && localPlayer.netId == playerId)
            {
                UIManager.Instance?.HideVehicleEnterPrompt();
            }
        }
    }
    
    public enum VehicleType
    {
        Car,
        Truck,
        Motorcycle,
        ATV,
        Boat,
        Helicopter
    }
}