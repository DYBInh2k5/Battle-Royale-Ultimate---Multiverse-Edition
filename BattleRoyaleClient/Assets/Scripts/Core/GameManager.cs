using UnityEngine;
using Mirror;
using System.Collections.Generic;

namespace BattleRoyale.Core
{
    public class GameManager : NetworkBehaviour
    {
        [Header("Game Settings")]
        public int maxPlayers = 100;
        public float matchDuration = 1800f; // 30 minutes
        public Transform[] spawnPoints;
        
        [Header("Safe Zone")]
        public Transform safeZoneCenter;
        public float initialSafeZoneRadius = 2000f;
        public float finalSafeZoneRadius = 50f;
        public float shrinkInterval = 120f; // 2 minutes
        
        [SyncVar]
        public float currentSafeZoneRadius;
        
        [SyncVar]
        public float matchTimeRemaining;
        
        [SyncVar]
        public int playersAlive;
        
        [SyncVar]
        public GameState currentGameState = GameState.Waiting;
        
        private List<PlayerController> alivePlayers = new List<PlayerController>();
        private float nextShrinkTime;
        
        public static GameManager Instance { get; private set; }
        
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
        
        public override void OnStartServer()
        {
            currentSafeZoneRadius = initialSafeZoneRadius;
            matchTimeRemaining = matchDuration;
            nextShrinkTime = shrinkInterval;
            currentGameState = GameState.Waiting;
        }
        
        void Update()
        {
            if (!isServer) return;
            
            switch (currentGameState)
            {
                case GameState.Playing:
                    UpdateMatch();
                    break;
            }
        }
        
        void UpdateMatch()
        {
            matchTimeRemaining -= Time.deltaTime;
            
            // Shrink safe zone
            if (Time.time >= nextShrinkTime)
            {
                ShrinkSafeZone();
                nextShrinkTime = Time.time + shrinkInterval;
            }
            
            // Check win condition
            if (playersAlive <= 1 || matchTimeRemaining <= 0)
            {
                EndMatch();
            }
        }
        
        [Server]
        void ShrinkSafeZone()
        {
            float shrinkAmount = (initialSafeZoneRadius - finalSafeZoneRadius) / (matchDuration / shrinkInterval);
            currentSafeZoneRadius = Mathf.Max(finalSafeZoneRadius, currentSafeZoneRadius - shrinkAmount);
            
            RpcNotifySafeZoneShrink(currentSafeZoneRadius);
        }
        
        [ClientRpc]
        void RpcNotifySafeZoneShrink(float newRadius)
        {
            // Update UI and visual effects
            UIManager.Instance?.UpdateSafeZoneInfo(newRadius);
        }
        
        [Server]
        public void StartMatch()
        {
            if (NetworkServer.connections.Count >= 10) // Minimum players
            {
                currentGameState = GameState.Playing;
                RpcStartMatch();
            }
        }
        
        [ClientRpc]
        void RpcStartMatch()
        {
            UIManager.Instance?.ShowMatchStarted();
        }
        
        [Server]
        void EndMatch()
        {
            currentGameState = GameState.Ended;
            RpcEndMatch();
        }
        
        [ClientRpc]
        void RpcEndMatch()
        {
            UIManager.Instance?.ShowMatchEnded();
        }
        
        [Server]
        public void RegisterPlayer(PlayerController player)
        {
            alivePlayers.Add(player);
            playersAlive = alivePlayers.Count;
        }
        
        [Server]
        public void UnregisterPlayer(PlayerController player)
        {
            alivePlayers.Remove(player);
            playersAlive = alivePlayers.Count;
        }
    }
    
    public enum GameState
    {
        Waiting,
        Starting,
        Playing,
        Ended
    }
}