using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace BattleRoyale.UI
{
    public class UIManager : MonoBehaviour
    {
        [Header("HUD Elements")]
        public Slider healthBar;
        public TextMeshProUGUI healthText;
        public TextMeshProUGUI playersAliveText;
        public TextMeshProUGUI matchTimerText;
        public TextMeshProUGUI safeZoneText;
        
        [Header("Game State UI")]
        public GameObject waitingPanel;
        public GameObject gameHUD;
        public GameObject matchEndPanel;
        public TextMeshProUGUI matchResultText;
        
        [Header("Minimap")]
        public RawImage minimapImage;
        public Transform minimapPlayer;
        public Transform minimapSafeZone;
        
        public static UIManager Instance { get; private set; }
        
        void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
                DontDestroyOnLoad(gameObject);
            }
            else
            {
                Destroy(gameObject);
            }
        }
        
        void Start()
        {
            ShowWaitingScreen();
        }
        
        void Update()
        {
            UpdateGameHUD();
        }
        
        void UpdateGameHUD()
        {
            if (GameManager.Instance == null) return;
            
            // Update players alive
            if (playersAliveText != null)
            {
                playersAliveText.text = $"Players: {GameManager.Instance.playersAlive}";
            }
            
            // Update match timer
            if (matchTimerText != null)
            {
                float timeRemaining = GameManager.Instance.matchTimeRemaining;
                int minutes = Mathf.FloorToInt(timeRemaining / 60);
                int seconds = Mathf.FloorToInt(timeRemaining % 60);
                matchTimerText.text = $"{minutes:00}:{seconds:00}";
            }
            
            // Update safe zone info
            if (safeZoneText != null)
            {
                safeZoneText.text = $"Safe Zone: {GameManager.Instance.currentSafeZoneRadius:F0}m";
            }
        }
        
        public void UpdateHealthBar(float healthPercentage)
        {
            if (healthBar != null)
            {
                healthBar.value = healthPercentage;
            }
            
            if (healthText != null)
            {
                healthText.text = $"{Mathf.RoundToInt(healthPercentage * 100)}";
            }
        }
        
        public void ShowWaitingScreen()
        {
            SetActivePanel(waitingPanel);
        }
        
        public void ShowMatchStarted()
        {
            SetActivePanel(gameHUD);
        }
        
        public void ShowMatchEnded()
        {
            SetActivePanel(matchEndPanel);
            
            if (matchResultText != null)
            {
                // Determine if player won or lost
                bool playerWon = GameManager.Instance.playersAlive <= 1;
                matchResultText.text = playerWon ? "VICTORY!" : "DEFEAT";
                matchResultText.color = playerWon ? Color.green : Color.red;
            }
        }
        
        public void UpdateSafeZoneInfo(float newRadius)
        {
            // Update minimap safe zone visualization
            if (minimapSafeZone != null)
            {
                float scale = newRadius / 2000f; // Normalize to initial radius
                minimapSafeZone.localScale = Vector3.one * scale;
            }
            
            // Show safe zone warning if player is outside
            // This would need player position checking
        }
        
        // New UI methods for advanced features
        public void ShowHitMarker(bool isHeadshot)
        {
            // Show hit marker animation
            Debug.Log(isHeadshot ? "HEADSHOT!" : "HIT!");
        }
        
        public void ShowPickupPrompt(string itemName, Color rarityColor)
        {
            // Show pickup prompt UI
            Debug.Log($"Press F to pickup {itemName}");
        }
        
        public void HidePickupPrompt()
        {
            // Hide pickup prompt UI
        }
        
        public void ShowAirdropNotification(Vector3 position)
        {
            // Show airdrop notification
            Debug.Log($"Airdrop incoming at {position}");
        }
        
        public void UpdateVehiclePassengers(int passengerCount)
        {
            // Update vehicle passenger UI
            Debug.Log($"Vehicle passengers: {passengerCount}");
        }
        
        public void ShowVehicleEnterPrompt(string vehicleType)
        {
            // Show vehicle enter prompt
            Debug.Log($"Press F to enter {vehicleType}");
        }
        
        public void HideVehicleEnterPrompt()
        {
            // Hide vehicle enter prompt
        }
        
        public void ShowVehicleUI(bool show)
        {
            // Show/hide vehicle-specific UI elements
            Debug.Log($"Vehicle UI: {show}");
        }
        
        // Building System UI
        public void UpdateMaterials(int wood, int stone, int metal)
        {
            Debug.Log($"Materials - Wood: {wood}, Stone: {stone}, Metal: {metal}");
        }
        
        public void ShowRepairPrompt(float repairCost)
        {
            Debug.Log($"Press F to repair (Cost: {repairCost} materials)");
        }
        
        public void HideRepairPrompt()
        {
            Debug.Log("Hide repair prompt");
        }
        
        // Weather System UI  
        public void ShowWeatherNotification(BattleRoyale.Weather.WeatherType weather)
        {
            Debug.Log($"Weather changed to: {weather}");
        }
        
        // Spectator System UI
        public void ShowSpectatorMode(bool show)
        {
            Debug.Log($"Spectator mode: {show}");
        }
        
        public void UpdateSpectatorMode(BattleRoyale.Spectator.SpectatorMode mode)
        {
            Debug.Log($"Spectator mode changed to: {mode}");
        }
        
        public void UpdateSpectatorTarget(string playerName, int current, int total)
        {
            Debug.Log($"Spectating: {playerName} ({current}/{total})");
        }
        
        public void ShowSpectatorUI(bool show)
        {
            Debug.Log($"Spectator UI visible: {show}");
        }
        
        public void UpdateSpectatorAliveCount(int aliveCount)
        {
            Debug.Log($"Players alive: {aliveCount}");
        }
        
        // Voice Chat UI
        public void UpdateVoiceChatStatus(bool muted)
        {
            Debug.Log($"Voice chat muted: {muted}");
        }
        
        public void UpdateSpeakingPlayers(List<uint> speakingPlayers)
        {
            Debug.Log($"Speaking players: {speakingPlayers.Count}");
        }
        
        // Supernatural System UI
        public void ShowSupernaturalEvent(string message)
        {
            Debug.Log($"🌟 SUPERNATURAL EVENT: {message}");
        }
        
        public void ShowPowerGranted(BattleRoyale.Supernatural.SuperPower power)
        {
            Debug.Log($"⚡ Power Granted: {power.name}");
        }
        
        public void ShowPowerReady(BattleRoyale.Supernatural.SuperPowerType powerType)
        {
            Debug.Log($"✨ Power Ready: {powerType}");
        }
        
        public void ShowPowerCooldown(BattleRoyale.Supernatural.SuperPowerType powerType, float cooldown)
        {
            Debug.Log($"⏰ Power Cooldown: {powerType} - {cooldown:F1}s");
        }
        
        // Dimensional System UI
        public void ShowDimensionalRiftNotification(BattleRoyale.Dimensional.DimensionType dimension)
        {
            Debug.Log($"🌀 Dimensional Rift Opened: {dimension}");
        }
        
        public void ShowDimensionEntered(BattleRoyale.Dimensional.DimensionType dimension)
        {
            Debug.Log($"🚪 Entered Dimension: {dimension}");
        }
        
        public void ShowDimensionExited()
        {
            Debug.Log($"🚪 Returned to Normal Dimension");
        }
        
        // Mutation System UI
        public void ShowMutationNotification(BattleRoyale.Mutation.MutationType mutation)
        {
            Debug.Log($"🧬 MUTATION ACQUIRED: {mutation}");
        }
        
        // Reality Glitch UI
        public void ShowGlitchNotification(string message)
        {
            Debug.Log($"⚠️ REALITY GLITCH: {message}");
        }
        
        void SetActivePanel(GameObject panel)
        {
            // Hide all panels
            if (waitingPanel != null) waitingPanel.SetActive(false);
            if (gameHUD != null) gameHUD.SetActive(false);
            if (matchEndPanel != null) matchEndPanel.SetActive(false);
            
            // Show target panel
            if (panel != null) panel.SetActive(true);
        }
        
        // Button callbacks
        public void OnReturnToLobby()
        {
            // Disconnect from server and return to main menu
            if (Mirror.NetworkManager.singleton != null)
            {
                if (Mirror.NetworkServer.active)
                {
                    Mirror.NetworkManager.singleton.StopHost();
                }
                else
                {
                    Mirror.NetworkManager.singleton.StopClient();
                }
            }
        }
        
        public void OnQuitGame()
        {
            Application.Quit();
        }
    }
}