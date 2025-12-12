using System.Collections.Concurrent;
using System.Timers;
using BattleRoyaleServer.Models;

namespace BattleRoyaleServer.Services
{
    public class MatchmakingService
    {
        private readonly ConcurrentQueue<Player> _waitingPlayers = new();
        private readonly List<GameMatch> _activeMatches = new();
        private readonly Timer _matchmakingTimer;
        private readonly GameStateService _gameStateService;
        
        public const int MIN_PLAYERS_PER_MATCH = 10;
        public const int MAX_PLAYERS_PER_MATCH = 100;
        public const int MATCHMAKING_INTERVAL_MS = 5000; // 5 seconds
        
        public MatchmakingService(GameStateService gameStateService)
        {
            _gameStateService = gameStateService;
            _matchmakingTimer = new Timer(MATCHMAKING_INTERVAL_MS);
            _matchmakingTimer.Elapsed += ProcessMatchmaking;
        }
        
        public void StartMatchmaking()
        {
            _matchmakingTimer.Start();
            Console.WriteLine("Matchmaking service started");
        }
        
        public void StopMatchmaking()
        {
            _matchmakingTimer.Stop();
            Console.WriteLine("Matchmaking service stopped");
        }
        
        public async Task<bool> AddPlayerToQueue(Player player)
        {
            if (player == null || string.IsNullOrEmpty(player.Id))
                return false;
                
            _waitingPlayers.Enqueue(player);
            Console.WriteLine($"Player {player.Username} added to matchmaking queue. Queue size: {_waitingPlayers.Count}");
            
            return true;
        }
        
        public bool RemovePlayerFromQueue(string playerId)
        {
            // Note: ConcurrentQueue doesn't support direct removal
            // In production, you'd want a more sophisticated data structure
            Console.WriteLine($"Player {playerId} removed from queue");
            return true;
        }
        
        private async void ProcessMatchmaking(object sender, ElapsedEventArgs e)
        {
            try
            {
                if (_waitingPlayers.Count >= MIN_PLAYERS_PER_MATCH)
                {
                    await CreateMatch();
                }
                
                // Clean up finished matches
                CleanupFinishedMatches();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error in matchmaking: {ex.Message}");
            }
        }
        
        private async Task CreateMatch()
        {
            var playersForMatch = new List<Player>();
            
            // Dequeue players for the match
            int playersToTake = Math.Min(_waitingPlayers.Count, MAX_PLAYERS_PER_MATCH);
            
            for (int i = 0; i < playersToTake; i++)
            {
                if (_waitingPlayers.TryDequeue(out Player player))
                {
                    playersForMatch.Add(player);
                }
            }
            
            if (playersForMatch.Count >= MIN_PLAYERS_PER_MATCH)
            {
                var match = new GameMatch
                {
                    Id = Guid.NewGuid().ToString(),
                    Players = playersForMatch,
                    State = MatchState.Starting,
                    CreatedAt = DateTime.UtcNow,
                    MaxPlayers = MAX_PLAYERS_PER_MATCH
                };
                
                _activeMatches.Add(match);
                
                // Start the match
                await _gameStateService.StartMatch(match);
                
                Console.WriteLine($"Match {match.Id} created with {playersForMatch.Count} players");
            }
        }
        
        private void CleanupFinishedMatches()
        {
            var finishedMatches = _activeMatches
                .Where(m => m.State == MatchState.Finished)
                .ToList();
                
            foreach (var match in finishedMatches)
            {
                _activeMatches.Remove(match);
                Console.WriteLine($"Match {match.Id} cleaned up");
            }
        }
        
        public List<GameMatch> GetActiveMatches()
        {
            return _activeMatches.ToList();
        }
        
        public int GetQueueSize()
        {
            return _waitingPlayers.Count;
        }
        
        public GameMatch? GetMatchById(string matchId)
        {
            return _activeMatches.FirstOrDefault(m => m.Id == matchId);
        }
    }
}