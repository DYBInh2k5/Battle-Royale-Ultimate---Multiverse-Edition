using UnityEngine;
using Mirror;

namespace BattleRoyale.Player
{
    [RequireComponent(typeof(CharacterController))]
    public class PlayerController : NetworkBehaviour
    {
        [Header("Movement")]
        public float walkSpeed = 5f;
        public float runSpeed = 8f;
        public float jumpHeight = 2f;
        public float gravity = -9.81f;
        
        [Header("Health")]
        [SyncVar(hook = nameof(OnHealthChanged))]
        public float health = 100f;
        public float maxHealth = 100f;
        
        [Header("Combat")]
        public Transform weaponHolder;
        public LayerMask enemyLayers;
        
        [SyncVar]
        public bool isAlive = true;
        
        private CharacterController controller;
        private Vector3 velocity;
        private bool isGrounded;
        private bool isRunning;
        
        // Input
        private Vector2 moveInput;
        private bool jumpInput;
        private bool runInput;
        
        // Vehicle system
        private VehicleSystem currentVehicle;
        private int vehicleSeatIndex = -1;
        
        // Additional stats
        [SyncVar]
        public float armor = 0f;
        public float maxArmor = 100f;
        
        // Networking
        [SyncVar]
        private Vector3 networkPosition;
        [SyncVar]
        private Quaternion networkRotation;
        
        void Start()
        {
            controller = GetComponent<CharacterController>();
            
            if (isServer)
            {
                GameManager.Instance?.RegisterPlayer(this);
            }
        }
        
        void Update()
        {
            if (isLocalPlayer)
            {
                HandleInput();
                HandleMovement();
                HandleCombat();
            }
            else
            {
                // Interpolate network position for other players
                transform.position = Vector3.Lerp(transform.position, networkPosition, Time.deltaTime * 15f);
                transform.rotation = Quaternion.Lerp(transform.rotation, networkRotation, Time.deltaTime * 15f);
            }
        }
        
        void HandleInput()
        {
            // Don't handle movement input if in vehicle
            if (currentVehicle != null) return;
            
            moveInput.x = Input.GetAxis("Horizontal");
            moveInput.y = Input.GetAxis("Vertical");
            jumpInput = Input.GetButtonDown("Jump");
            runInput = Input.GetKey(KeyCode.LeftShift);
            
            // Interaction input
            if (Input.GetKeyDown(KeyCode.F))
            {
                CmdInteract();
            }
        }
        
        void HandleMovement()
        {
            // Don't handle movement if in vehicle
            if (currentVehicle != null) return;
            
            isGrounded = controller.isGrounded;
            
            if (isGrounded && velocity.y < 0)
            {
                velocity.y = -2f;
            }
            
            // Movement
            Vector3 move = transform.right * moveInput.x + transform.forward * moveInput.y;
            float currentSpeed = runInput ? runSpeed : walkSpeed;
            controller.Move(move * currentSpeed * Time.deltaTime);
            
            // Jumping
            if (jumpInput && isGrounded)
            {
                velocity.y = Mathf.Sqrt(jumpHeight * -2f * gravity);
            }
            
            // Gravity
            velocity.y += gravity * Time.deltaTime;
            controller.Move(velocity * Time.deltaTime);
            
            // Update network position
            if (Vector3.Distance(transform.position, networkPosition) > 0.1f)
            {
                CmdUpdatePosition(transform.position, transform.rotation);
            }
        }
        
        void HandleCombat()
        {
            if (Input.GetMouseButtonDown(0)) // Left click to shoot
            {
                CmdShoot();
            }
        }
        
        [Command]
        void CmdUpdatePosition(Vector3 position, Quaternion rotation)
        {
            networkPosition = position;
            networkRotation = rotation;
        }
        
        [Command]
        void CmdShoot()
        {
            // Raycast from camera
            Camera playerCamera = Camera.main;
            if (playerCamera == null) return;
            
            Ray ray = playerCamera.ScreenPointToRay(new Vector3(Screen.width / 2, Screen.height / 2, 0));
            
            if (Physics.Raycast(ray, out RaycastHit hit, 100f, enemyLayers))
            {
                PlayerController target = hit.collider.GetComponent<PlayerController>();
                if (target != null && target != this)
                {
                    target.TakeDamage(25f);
                }
            }
            
            RpcShowMuzzleFlash();
        }
        
        [ClientRpc]
        void RpcShowMuzzleFlash()
        {
            // Show muzzle flash effect
            Debug.Log($"Player {netId} fired weapon");
        }
        
        [Server]
        public void TakeDamage(float damage)
        {
            if (!isAlive) return;
            
            // Armor absorbs damage first
            if (armor > 0)
            {
                float armorDamage = Mathf.Min(damage * 0.5f, armor);
                armor -= armorDamage;
                damage -= armorDamage;
            }
            
            health -= damage;
            health = Mathf.Max(0, health);
            
            if (health <= 0)
            {
                Die();
            }
        }
        
        [Server]
        public void Heal(float amount)
        {
            if (!isAlive) return;
            
            health += amount;
            health = Mathf.Min(maxHealth, health);
        }
        
        [Server]
        public void AddArmor(float amount)
        {
            armor += amount;
            armor = Mathf.Min(maxArmor, armor);
        }
        
        [Server]
        void Die()
        {
            isAlive = false;
            GameManager.Instance?.UnregisterPlayer(this);
            
            // Start spectating
            var spectatorSystem = GetComponent<SpectatorSystem>();
            if (spectatorSystem != null)
            {
                spectatorSystem.StartSpectating();
            }
            
            RpcOnDeath();
        }
        
        [ClientRpc]
        void RpcOnDeath()
        {
            // Death effects, disable controls, etc.
            if (isLocalPlayer)
            {
                // Switch to spectator mode
                Camera.main.transform.SetParent(null);
            }
            
            // Disable player model or show death animation
            gameObject.SetActive(false);
        }
        
        void OnHealthChanged(float oldHealth, float newHealth)
        {
            // Update health UI
            if (isLocalPlayer)
            {
                UIManager.Instance?.UpdateHealthBar(newHealth / maxHealth);
            }
        }
        
        void OnDestroy()
        {
            if (isServer && GameManager.Instance != null)
            {
                GameManager.Instance.UnregisterPlayer(this);
            }
        }
    }
} 
       
        // Vehicle interaction methods
        [Command]
        void CmdInteract()
        {
            // Check for nearby interactables
            Collider[] nearbyObjects = Physics.OverlapSphere(transform.position, 3f);
            
            foreach (var obj in nearbyObjects)
            {
                // Check for loot items
                var lootItem = obj.GetComponent<LootItem>();
                if (lootItem != null)
                {
                    lootItem.TryPickup(this);
                    return;
                }
                
                // Check for vehicles
                var vehicle = obj.GetComponent<VehicleSystem>();
                if (vehicle != null && vehicle.HasEmptySeats())
                {
                    // Find first empty seat
                    for (int i = 0; i < vehicle.maxPassengers; i++)
                    {
                        if (vehicle.GetPlayerSeatIndex(netId) == -1) // Player not in vehicle
                        {
                            vehicle.CmdEnterVehicle(i);
                            return;
                        }
                    }
                }
            }
        }
        
        [Server]
        public void EnterVehicle(VehicleSystem vehicle, int seatIndex)
        {
            currentVehicle = vehicle;
            vehicleSeatIndex = seatIndex;
            
            // Disable character controller
            controller.enabled = false;
            
            // Position player at seat
            transform.position = vehicle.seatPositions[seatIndex].position;
            transform.SetParent(vehicle.transform);
            
            RpcEnterVehicle(vehicle.netId, seatIndex);
        }
        
        [Server]
        public void ExitVehicle(Vector3 exitPosition)
        {
            currentVehicle = null;
            vehicleSeatIndex = -1;
            
            // Re-enable character controller
            controller.enabled = true;
            
            // Position player at exit point
            transform.position = exitPosition;
            transform.SetParent(null);
            
            RpcExitVehicle();
        }
        
        [ClientRpc]
        void RpcEnterVehicle(uint vehicleNetId, int seatIndex)
        {
            if (isLocalPlayer)
            {
                // Update UI for vehicle mode
                UIManager.Instance?.ShowVehicleUI(true);
            }
        }
        
        [ClientRpc]
        void RpcExitVehicle()
        {
            if (isLocalPlayer)
            {
                // Update UI for normal mode
                UIManager.Instance?.ShowVehicleUI(false);
            }
        }
    }
}