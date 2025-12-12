using UnityEngine;
using Mirror;
using System.Collections.Generic;

namespace BattleRoyale.Audio
{
    [RequireComponent(typeof(AudioSource))]
    public class VoiceChat : NetworkBehaviour
    {
        [Header("Voice Settings")]
        public KeyCode pushToTalkKey = KeyCode.V;
        public float voiceRange = 50f;
        public float teamVoiceRange = 1000f; // Unlimited for team
        public bool voiceActivation = false;
        public float voiceThreshold = 0.01f;
        
        [Header("Audio")]
        public AudioSource voiceAudioSource;
        public AudioClip[] voiceEffects;
        
        [Header("UI")]
        public GameObject voiceIndicator;
        public Color speakingColor = Color.green;
        public Color mutedColor = Color.red;
        
        private AudioClip microphoneClip;
        private string microphoneDevice;
        private bool isMicrophoneActive = false;
        private bool isMuted = false;
        private bool isPushToTalkPressed = false;
        
        // Voice data
        private float[] voiceData;
        private int sampleRate = 44100;
        private int clipLength = 1; // 1 second clips
        
        // Network voice data
        private Queue<VoicePacket> voiceQueue = new Queue<VoicePacket>();
        private readonly SyncList<uint> speakingPlayers = new SyncList<uint>();
        
        void Start()
        {
            if (voiceAudioSource == null)
            {
                voiceAudioSource = GetComponent<AudioSource>();
            }
            
            // Initialize microphone
            InitializeMicrophone();
            
            // Subscribe to speaking players changes
            speakingPlayers.Callback += OnSpeakingPlayersChanged;
        }
        
        void Update()
        {
            if (!isLocalPlayer) return;
            
            HandleVoiceInput();
            ProcessVoiceData();
        }
        
        void InitializeMicrophone()
        {
            if (Microphone.devices.Length > 0)
            {
                microphoneDevice = Microphone.devices[0];
                Debug.Log($"Using microphone: {microphoneDevice}");
            }
            else
            {
                Debug.LogWarning("No microphone devices found!");
            }
        }
        
        void HandleVoiceInput()
        {
            // Push to talk
            bool shouldTransmit = false;
            
            if (!voiceActivation)
            {
                // Push to talk mode
                isPushToTalkPressed = Input.GetKey(pushToTalkKey);
                shouldTransmit = isPushToTalkPressed && !isMuted;
            }
            else
            {
                // Voice activation mode
                shouldTransmit = IsVoiceDetected() && !isMuted;
            }
            
            // Start/stop microphone based on transmission state
            if (shouldTransmit && !isMicrophoneActive)
            {
                StartMicrophone();
            }
            else if (!shouldTransmit && isMicrophoneActive)
            {
                StopMicrophone();
            }
            
            // Mute toggle
            if (Input.GetKeyDown(KeyCode.M))
            {
                ToggleMute();
            }
            
            // Update UI
            UpdateVoiceUI(shouldTransmit);
        }
        
        void StartMicrophone()
        {
            if (string.IsNullOrEmpty(microphoneDevice)) return;
            
            microphoneClip = Microphone.Start(microphoneDevice, true, clipLength, sampleRate);
            isMicrophoneActive = true;
            
            // Notify server that we're speaking
            CmdSetSpeaking(true);
        }
        
        void StopMicrophone()
        {
            if (isMicrophoneActive)
            {
                Microphone.End(microphoneDevice);
                isMicrophoneActive = false;
                
                // Notify server that we stopped speaking
                CmdSetSpeaking(false);
            }
        }
        
        void ProcessVoiceData()
        {
            if (!isMicrophoneActive || microphoneClip == null) return;
            
            // Get microphone position
            int micPosition = Microphone.GetPosition(microphoneDevice);
            if (micPosition <= 0) return;
            
            // Calculate how much new data we have
            int sampleCount = micPosition;
            if (voiceData == null || voiceData.Length != sampleCount)
            {
                voiceData = new float[sampleCount];
            }
            
            // Get the data from microphone
            microphoneClip.GetData(voiceData, 0);
            
            // Compress and send voice data
            byte[] compressedData = CompressVoiceData(voiceData);
            if (compressedData.Length > 0)
            {
                CmdSendVoiceData(compressedData);
            }
        }
        
        byte[] CompressVoiceData(float[] audioData)
        {
            // Simple compression - convert float to byte
            // In production, use proper audio compression (Opus, etc.)
            List<byte> compressed = new List<byte>();
            
            for (int i = 0; i < audioData.Length; i += 4) // Sample every 4th sample
            {
                if (i < audioData.Length)
                {
                    byte sample = (byte)((audioData[i] + 1f) * 127.5f);
                    compressed.Add(sample);
                }
            }
            
            return compressed.ToArray();
        }
        
        float[] DecompressVoiceData(byte[] compressedData)
        {
            float[] decompressed = new float[compressedData.Length * 4];
            
            for (int i = 0; i < compressedData.Length; i++)
            {
                float sample = (compressedData[i] / 127.5f) - 1f;
                
                // Expand back to original sample rate
                for (int j = 0; j < 4; j++)
                {
                    int index = i * 4 + j;
                    if (index < decompressed.Length)
                    {
                        decompressed[index] = sample;
                    }
                }
            }
            
            return decompressed;
        }
        
        bool IsVoiceDetected()
        {
            if (voiceData == null) return false;
            
            // Calculate RMS (Root Mean Square) for voice detection
            float sum = 0f;
            for (int i = 0; i < voiceData.Length; i++)
            {
                sum += voiceData[i] * voiceData[i];
            }
            
            float rms = Mathf.Sqrt(sum / voiceData.Length);
            return rms > voiceThreshold;
        }
        
        void UpdateVoiceUI(bool isSpeaking)
        {
            if (voiceIndicator != null)
            {
                voiceIndicator.SetActive(isSpeaking || isMuted);
                
                var renderer = voiceIndicator.GetComponent<Renderer>();
                if (renderer != null)
                {
                    renderer.material.color = isMuted ? mutedColor : 
                                            (isSpeaking ? speakingColor : Color.white);
                }
            }
        }
        
        void ToggleMute()
        {
            isMuted = !isMuted;
            
            if (isMuted && isMicrophoneActive)
            {
                StopMicrophone();
            }
            
            UIManager.Instance?.UpdateVoiceChatStatus(isMuted);
        }
        
        [Command]
        void CmdSendVoiceData(byte[] voiceData)
        {
            // Determine who should receive this voice data
            List<NetworkConnection> recipients = GetVoiceRecipients();
            
            // Send to recipients
            foreach (var recipient in recipients)
            {
                TargetReceiveVoiceData(recipient, voiceData, netId);
            }
        }
        
        List<NetworkConnection> GetVoiceRecipients()
        {
            List<NetworkConnection> recipients = new List<NetworkConnection>();
            
            // Get all players within voice range
            Collider[] nearbyPlayers = Physics.OverlapSphere(transform.position, voiceRange);
            
            foreach (var collider in nearbyPlayers)
            {
                var player = collider.GetComponent<PlayerController>();
                if (player != null && player != this.GetComponent<PlayerController>())
                {
                    var connection = player.connectionToClient;
                    if (connection != null && !recipients.Contains(connection))
                    {
                        recipients.Add(connection);
                    }
                }
            }
            
            // Add team members (if team system exists)
            // TODO: Implement team voice chat
            
            return recipients;
        }
        
        [TargetRpc]
        void TargetReceiveVoiceData(NetworkConnection target, byte[] voiceData, uint senderId)
        {
            // Don't play our own voice back
            if (senderId == netId) return;
            
            // Decompress and play voice data
            float[] audioData = DecompressVoiceData(voiceData);
            PlayVoiceData(audioData, senderId);
        }
        
        void PlayVoiceData(float[] audioData, uint senderId)
        {
            // Find the sender's audio source
            var senderPlayer = NetworkClient.spawned[senderId];
            if (senderPlayer != null)
            {
                var senderVoiceChat = senderPlayer.GetComponent<VoiceChat>();
                if (senderVoiceChat != null && senderVoiceChat.voiceAudioSource != null)
                {
                    // Create temporary audio clip
                    AudioClip voiceClip = AudioClip.Create("VoiceData", audioData.Length, 1, sampleRate, false);
                    voiceClip.SetData(audioData, 0);
                    
                    // Play the voice data
                    senderVoiceChat.voiceAudioSource.clip = voiceClip;
                    senderVoiceChat.voiceAudioSource.Play();
                    
                    // Apply 3D audio effects based on distance
                    Apply3DAudio(senderVoiceChat.voiceAudioSource, senderPlayer.transform.position);
                }
            }
        }
        
        void Apply3DAudio(AudioSource audioSource, Vector3 sourcePosition)
        {
            float distance = Vector3.Distance(transform.position, sourcePosition);
            
            // Volume falloff with distance
            float volume = Mathf.Clamp01(1f - (distance / voiceRange));
            audioSource.volume = volume;
            
            // 3D positioning
            audioSource.spatialBlend = 1f; // Full 3D
            audioSource.rolloffMode = AudioRolloffMode.Linear;
            audioSource.maxDistance = voiceRange;
        }
        
        [Command]
        void CmdSetSpeaking(bool speaking)
        {
            if (speaking && !speakingPlayers.Contains(netId))
            {
                speakingPlayers.Add(netId);
            }
            else if (!speaking && speakingPlayers.Contains(netId))
            {
                speakingPlayers.Remove(netId);
            }
        }
        
        void OnSpeakingPlayersChanged(SyncList<uint>.Operation op, int index, uint oldPlayer, uint newPlayer)
        {
            // Update UI to show who's speaking
            UIManager.Instance?.UpdateSpeakingPlayers(new List<uint>(speakingPlayers));
        }
        
        void OnDestroy()
        {
            if (isMicrophoneActive)
            {
                StopMicrophone();
            }
        }
        
        void OnApplicationPause(bool pauseStatus)
        {
            if (pauseStatus && isMicrophoneActive)
            {
                StopMicrophone();
            }
        }
        
        // Public methods
        public void SetVoiceActivation(bool enabled)
        {
            voiceActivation = enabled;
        }
        
        public void SetVoiceThreshold(float threshold)
        {
            voiceThreshold = Mathf.Clamp01(threshold);
        }
        
        public void SetPushToTalkKey(KeyCode key)
        {
            pushToTalkKey = key;
        }
        
        public bool IsMuted()
        {
            return isMuted;
        }
        
        public bool IsSpeaking()
        {
            return isMicrophoneActive && !isMuted;
        }
    }
    
    [System.Serializable]
    public struct VoicePacket
    {
        public byte[] audioData;
        public uint senderId;
        public float timestamp;
    }
}