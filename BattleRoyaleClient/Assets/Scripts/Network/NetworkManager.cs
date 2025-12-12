using UnityEngine;
using Mirror;
using System.Collections.Generic;

namespace BattleRoyale.Network
{
    public class BattleRoyaleNetworkManager : NetworkManager
    {
        [Header("Battle Royale Settings")]
        public int maxConnections = 100;
        public GameObject playerPrefab;
        public Transform[] spawnPoints;
        
        private List<NetworkConnection> waitingPlayers = new List<NetworkConnection>();
        private bool matchInProgress = false;
        
        public override void Start()
        {
            base.Start();
            maxConnections = this.maxConnections;
        }
        
        public override void OnServerConnect(NetworkConnection conn)
        {
            base.OnServerConnect(conn);
            
            if (numPlayers >= maxConnections)
            {
                conn.Disconnect();
                return;
            }
            
            Debug.Log($"Player connected. Total players: {numPlayers}");
            
            if (!matchInProgress)
            {
                waitingPlayers.Add(conn);
                
                // Start match if we have enough players
                if (waitingPlayers.Count >= 10) // Minimum players to start
                {
                    StartMatch();
                }
            }
        }
        
        public override void OnServerDisconnect(NetworkConnection conn)
        {
            waitingPlayers.Remove(conn);
            base.OnServerDisconnect(conn);
            
            Debug.Log($"Player disconnected. Total players: {numPlayers}");
        }
        
        public override void OnServerAddPlayer(NetworkConnection conn)
        {
            // Spawn player at random spawn point
            Transform spawnPoint = GetRandomSpawnPoint();
            GameObject player = Instantiate(playerPrefab, spawnPoint.position, spawnPoint.rotation);
            
            NetworkServer.AddPlayerForConnection(conn, player);
            
            Debug.Log($"Player spawned at {spawnPoint.position}");
        }
        
        Transform GetRandomSpawnPoint()
        {
            if (spawnPoints.Length == 0)
            {
                return transform; // Fallback to NetworkManager position
            }
            
            int randomIndex = Random.Range(0, spawnPoints.Length);
            return spawnPoints[randomIndex];
        }
        
        void StartMatch()
        {
            matchInProgress = true;
            waitingPlayers.Clear();
            
            // Notify GameManager to start the match
            if (GameManager.Instance != null)
            {
                GameManager.Instance.StartMatch();
            }
            
            Debug.Log("Match started!");
        }
        
        public override void OnServerSceneChanged(string sceneName)
        {
            base.OnServerSceneChanged(sceneName);
            
            // Reset match state when scene changes
            matchInProgress = false;
            waitingPlayers.Clear();
        }
        
        // Custom method to handle match end
        public void EndMatch()
        {
            matchInProgress = false;
            
            // Disconnect all players or load lobby scene
            ServerChangeScene("LobbyScene");
        }
        
        // Server commands for admin controls
        [Server]
        public void ForceStartMatch()
        {
            if (!matchInProgress && numPlayers > 0)
            {
                StartMatch();
            }
        }
        
        [Server]
        public void ForceEndMatch()
        {
            if (matchInProgress)
            {
                EndMatch();
            }
        }
    }
}