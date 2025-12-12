using UnityEngine;
using Mirror;
using System.Collections.Generic;

namespace BattleRoyale.Spectator
{
    public class SpectatorSystem : NetworkBehaviour
    {
        [Header("Spectator Settings")]
        public float moveSpeed = 10f;
        public float fastMoveSpeed = 25f;
        public float mouseSensitivity = 2f;
        public float zoomSpeed = 5f;
        
        [Header("Camera")]
        public Camera spectatorCamera;
        public float minZoom = 1f;
        public float maxZoom = 10f;
        
        private bool isSpectating = false;
        private List<PlayerController> alivePlayers = new List<PlayerController>();
        private int currentPlayerIndex = 0;
        private SpectatorMode currentMode = SpectatorMode.FreeCamera;
        
        private Vector3 cameraRotation;
        private float currentZoom = 1f;
        
        // UI
        private bool showSpectatorUI = true;
        
        void Start()
        {
            if (spectatorCamera == null)
            {
                spectatorCamera = Camera.main;
            }
            
            // Initially disable spectator camera
            if (spectatorCamera != null)
            {
                spectatorCamera.enabled = false;
            }
        }
        
        void Update()
        {
            if (!isLocalPlayer || !isSpectating) return;
            
            HandleSpectatorInput();
            
            switch (currentMode)
            {
                case SpectatorMode.FreeCamera:
                    UpdateFreeCamera();
                    break;
                case SpectatorMode.FollowPlayer:
                    UpdateFollowPlayer();
                    break;
                case SpectatorMode.FirstPerson:
                    UpdateFirstPersonView();
                    break;
            }
        }
        
        void HandleSpectatorInput()
        {
            // Switch spectator modes
            if (Input.GetKeyDown(KeyCode.C))
            {
                CycleSpectatorMode();
            }
            
            // Switch between players (only in follow modes)
            if (currentMode != SpectatorMode.FreeCamera)
            {
                if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetAxis("Mouse ScrollWheel") > 0)
                {
                    SwitchToPreviousPlayer();
                }
                else if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetAxis("Mouse ScrollWheel") < 0)
                {
                    SwitchToNextPlayer();
                }
            }
            
            // Toggle UI
            if (Input.GetKeyDown(KeyCode.Tab))
            {
                ToggleSpectatorUI();
            }
            
            // Return to lobby
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                ReturnToLobby();
            }
        }
        
        void UpdateFreeCamera()
        {
            // Mouse look
            float mouseX = Input.GetAxis("Mouse X") * mouseSensitivity;
            float mouseY = Input.GetAxis("Mouse Y") * mouseSensitivity;
            
            cameraRotation.y += mouseX;
            cameraRotation.x -= mouseY;
            cameraRotation.x = Mathf.Clamp(cameraRotation.x, -90f, 90f);
            
            spectatorCamera.transform.rotation = Quaternion.Euler(cameraRotation.x, cameraRotation.y, 0f);
            
            // Movement
            Vector3 moveDirection = Vector3.zero;
            
            if (Input.GetKey(KeyCode.W)) moveDirection += spectatorCamera.transform.forward;
            if (Input.GetKey(KeyCode.S)) moveDirection -= spectatorCamera.transform.forward;
            if (Input.GetKey(KeyCode.A)) moveDirection -= spectatorCamera.transform.right;
            if (Input.GetKey(KeyCode.D)) moveDirection += spectatorCamera.transform.right;
            if (Input.GetKey(KeyCode.Q)) moveDirection -= spectatorCamera.transform.up;
            if (Input.GetKey(KeyCode.E)) moveDirection += spectatorCamera.transform.up;
            
            // Speed modifier
            float currentSpeed = Input.GetKey(KeyCode.LeftShift) ? fastMoveSpeed : moveSpeed;
            
            spectatorCamera.transform.position += moveDirection.normalized * currentSpeed * Time.deltaTime;
            
            // Zoom
            float scroll = Input.GetAxis("Mouse ScrollWheel");
            if (Mathf.Abs(scroll) > 0.1f)
            {
                currentZoom = Mathf.Clamp(currentZoom - scroll * zoomSpeed, minZoom, maxZoom);
                spectatorCamera.fieldOfView = 60f / currentZoom;
            }
        }
        
        void UpdateFollowPlayer()
        {
            if (alivePlayers.Count == 0) return;
            
            PlayerController targetPlayer = GetCurrentTargetPlayer();
            if (targetPlayer == null) return;
            
            // Position camera behind and above player
            Vector3 offset = -targetPlayer.transform.forward * 5f + Vector3.up * 3f;
            Vector3 targetPosition = targetPlayer.transform.position + offset;
            
            spectatorCamera.transform.position = Vector3.Lerp(
                spectatorCamera.transform.position, 
                targetPosition, 
                Time.deltaTime * 5f
            );
            
            // Look at player
            Vector3 lookDirection = targetPlayer.transform.position - spectatorCamera.transform.position;
            spectatorCamera.transform.rotation = Quaternion.LookRotation(lookDirection);
        }
        
        void UpdateFirstPersonView()
        {
            PlayerController targetPlayer = GetCurrentTargetPlayer();
            if (targetPlayer == null) return;
            
            // Match player's camera position and rotation
            Camera playerCamera = targetPlayer.GetComponentInChildren<Camera>();
            if (playerCamera != null)
            {
                spectatorCamera.transform.position = playerCamera.transform.position;
                spectatorCamera.transform.rotation = playerCamera.transform.rotation;
            }
        }
        
        void CycleSpectatorMode()
        {
            currentMode = (SpectatorMode)(((int)currentMode + 1) % System.Enum.GetValues(typeof(SpectatorMode)).Length);
            
            // Update UI
            UIManager.Instance?.UpdateSpectatorMode(currentMode);
            
            // Reset zoom when switching modes
            currentZoom = 1f;
            spectatorCamera.fieldOfView = 60f;
        }
        
        void SwitchToNextPlayer()
        {
            if (alivePlayers.Count == 0) return;
            
            currentPlayerIndex = (currentPlayerIndex + 1) % alivePlayers.Count;
            UpdatePlayerInfo();
        }
        
        void SwitchToPreviousPlayer()
        {
            if (alivePlayers.Count == 0) return;
            
            currentPlayerIndex = (currentPlayerIndex - 1 + alivePlayers.Count) % alivePlayers.Count;
            UpdatePlayerInfo();
        }
        
        PlayerController GetCurrentTargetPlayer()
        {
            if (alivePlayers.Count == 0 || currentPlayerIndex >= alivePlayers.Count)
                return null;
                
            return alivePlayers[currentPlayerIndex];
        }
        
        void UpdatePlayerInfo()
        {
            PlayerController targetPlayer = GetCurrentTargetPlayer();
            if (targetPlayer != null)
            {
                UIManager.Instance?.UpdateSpectatorTarget(
                    targetPlayer.name, 
                    currentPlayerIndex + 1, 
                    alivePlayers.Count
                );
            }
        }
        
        void ToggleSpectatorUI()
        {
            showSpectatorUI = !showSpectatorUI;
            UIManager.Instance?.ShowSpectatorUI(showSpectatorUI);
        }
        
        void ReturnToLobby()
        {
            // Disconnect and return to main menu
            if (NetworkManager.singleton != null)
            {
                if (NetworkServer.active)
                {
                    NetworkManager.singleton.StopHost();
                }
                else
                {
                    NetworkManager.singleton.StopClient();
                }
            }
        }
        
        [Server]
        public void StartSpectating()
        {
            isSpectating = true;
            
            // Find all alive players
            RefreshAlivePlayersList();
            
            RpcStartSpectating();
        }
        
        [Server]
        void RefreshAlivePlayersList()
        {
            alivePlayers.Clear();
            
            PlayerController[] allPlayers = FindObjectsOfType<PlayerController>();
            foreach (var player in allPlayers)
            {
                if (player.isAlive && player != this.GetComponent<PlayerController>())
                {
                    alivePlayers.Add(player);
                }
            }
            
            // Reset player index if needed
            if (currentPlayerIndex >= alivePlayers.Count)
            {
                currentPlayerIndex = 0;
            }
        }
        
        [ClientRpc]
        void RpcStartSpectating()
        {
            if (!isLocalPlayer) return;
            
            isSpectating = true;
            
            // Enable spectator camera
            if (spectatorCamera != null)
            {
                spectatorCamera.enabled = true;
            }
            
            // Disable player camera
            Camera playerCamera = GetComponentInChildren<Camera>();
            if (playerCamera != null && playerCamera != spectatorCamera)
            {
                playerCamera.enabled = false;
            }
            
            // Show spectator UI
            UIManager.Instance?.ShowSpectatorMode(true);
            
            // Lock cursor for free camera mode
            Cursor.lockState = CursorLockMode.Locked;
            
            // Initialize camera position
            if (currentMode == SpectatorMode.FreeCamera)
            {
                spectatorCamera.transform.position = transform.position + Vector3.up * 10f;
                cameraRotation = spectatorCamera.transform.eulerAngles;
            }
        }
        
        [Server]
        public void OnPlayerDied(PlayerController deadPlayer)
        {
            alivePlayers.Remove(deadPlayer);
            
            // Adjust current index if needed
            if (currentPlayerIndex >= alivePlayers.Count && alivePlayers.Count > 0)
            {
                currentPlayerIndex = alivePlayers.Count - 1;
            }
            
            RpcUpdateAliveCount(alivePlayers.Count);
        }
        
        [ClientRpc]
        void RpcUpdateAliveCount(int aliveCount)
        {
            UIManager.Instance?.UpdateSpectatorAliveCount(aliveCount);
            
            // Switch to free camera if no players left
            if (aliveCount == 0)
            {
                currentMode = SpectatorMode.FreeCamera;
            }
        }
        
        // Public methods for external control
        public void SetSpectatorMode(SpectatorMode mode)
        {
            currentMode = mode;
        }
        
        public void FocusOnPlayer(PlayerController player)
        {
            int index = alivePlayers.IndexOf(player);
            if (index >= 0)
            {
                currentPlayerIndex = index;
                UpdatePlayerInfo();
            }
        }
        
        public bool IsSpectating()
        {
            return isSpectating;
        }
        
        public SpectatorMode GetCurrentMode()
        {
            return currentMode;
        }
    }
    
    public enum SpectatorMode
    {
        FreeCamera,
        FollowPlayer,
        FirstPerson
    }
}