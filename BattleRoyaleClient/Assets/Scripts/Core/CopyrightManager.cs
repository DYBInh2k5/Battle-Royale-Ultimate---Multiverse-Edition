using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace BattleRoyale.Core
{
    /// <summary>
    /// Copyright Manager - Displays copyright information and creator credits
    /// Created by Võ Duy Bình © 2024
    /// </summary>
    public class CopyrightManager : MonoBehaviour
    {
        [Header("Copyright Display")]
        public TextMeshProUGUI copyrightText;
        public TextMeshProUGUI creatorText;
        public TextMeshProUGUI versionText;
        
        [Header("Copyright Settings")]
        public bool showOnStartup = true;
        public float displayDuration = 5f;
        public GameObject copyrightPanel;
        
        [Header("Watermark")]
        public TextMeshProUGUI watermarkText;
        public bool showWatermark = true;
        
        void Start()
        {
            InitializeCopyright();
            
            if (showOnStartup)
            {
                ShowCopyrightSplash();
            }
            
            if (showWatermark)
            {
                SetupWatermark();
            }
        }
        
        void InitializeCopyright()
        {
            string copyrightInfo = "© 2024 Võ Duy Bình. All Rights Reserved.";
            string creatorInfo = "Battle Royale Ultimate - Multiverse Edition\nCreated by Võ Duy Bình";
            string versionInfo = "Version 1.0.0 - Ultimate Max Level";
            
            if (copyrightText != null)
                copyrightText.text = copyrightInfo;
                
            if (creatorText != null)
                creatorText.text = creatorInfo;
                
            if (versionText != null)
                versionText.text = versionInfo;
        }
        
        void ShowCopyrightSplash()
        {
            if (copyrightPanel != null)
            {
                copyrightPanel.SetActive(true);
                Invoke(nameof(HideCopyrightSplash), displayDuration);
            }
        }
        
        void HideCopyrightSplash()
        {
            if (copyrightPanel != null)
            {
                copyrightPanel.SetActive(false);
            }
        }
        
        void SetupWatermark()
        {
            if (watermarkText != null)
            {
                watermarkText.text = "© 2024 Võ Duy Bình";
                watermarkText.color = new Color(1f, 1f, 1f, 0.3f); // Semi-transparent
                
                // Position at bottom right
                RectTransform rectTransform = watermarkText.GetComponent<RectTransform>();
                if (rectTransform != null)
                {
                    rectTransform.anchorMin = new Vector2(1f, 0f);
                    rectTransform.anchorMax = new Vector2(1f, 0f);
                    rectTransform.anchoredPosition = new Vector2(-10f, 10f);
                }
            }
        }
        
        [ContextMenu("Show Copyright Info")]
        public void ShowCopyrightInfo()
        {
            Debug.Log("=== BATTLE ROYALE ULTIMATE - COPYRIGHT INFO ===");
            Debug.Log("Created by: Võ Duy Bình");
            Debug.Log("Copyright: © 2024");
            Debug.Log("License: MIT License");
            Debug.Log("Project: Battle Royale Ultimate - Multiverse Edition");
            Debug.Log("Version: 1.0.0 Ultimate Max Level");
            Debug.Log("===============================================");
        }
        
        public static string GetCopyrightNotice()
        {
            return @"
╔══════════════════════════════════════════════════════════════════════════════╗
║                    BATTLE ROYALE ULTIMATE - MULTIVERSE                      ║
║                          Created by Võ Duy Bình                             ║
║                               © 2024                                        ║
║                                                                              ║
║  This software is licensed under the MIT License.                           ║
║  All innovative game mechanics and systems are the intellectual property     ║
║  of Võ Duy Bình.                                                            ║
║                                                                              ║
║  Features: Supernatural Events, Dimensional Rifts, Genetic Mutations,       ║
║  Reality Glitches, Advanced AI, Dynamic Weather, Voice Chat, Building       ║
╚══════════════════════════════════════════════════════════════════════════════╝
            ";
        }
        
        void Update()
        {
            // Show copyright info with F12 key
            if (Input.GetKeyDown(KeyCode.F12))
            {
                ShowCopyrightInfo();
            }
        }
    }
}