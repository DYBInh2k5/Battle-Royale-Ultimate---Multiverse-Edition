/*
╔══════════════════════════════════════════════════════════════════════════════╗
║                                                                              ║
║    ██████╗  █████╗ ████████╗████████╗██╗     ███████╗                      ║
║    ██╔══██╗██╔══██╗╚══██╔══╝╚══██╔══╝██║     ██╔════╝                      ║
║    ██████╔╝███████║   ██║      ██║   ██║     █████╗                        ║
║    ██╔══██╗██╔══██║   ██║      ██║   ██║     ██╔══╝                        ║
║    ██████╔╝██║  ██║   ██║      ██║   ███████╗███████╗                      ║
║    ╚═════╝ ╚═╝  ╚═╝   ╚═╝      ╚═╝   ╚══════╝╚══════╝                      ║
║                                                                              ║
║    ██████╗  ██████╗ ██╗   ██╗ █████╗ ██╗     ███████╗                     ║
║    ██╔══██╗██╔═══██╗╚██╗ ██╔╝██╔══██╗██║     ██╔════╝                     ║
║    ██████╔╝██║   ██║ ╚████╔╝ ███████║██║     █████╗                       ║
║    ██╔══██╗██║   ██║  ╚██╔╝  ██╔══██║██║     ██╔══╝                       ║
║    ██║  ██║╚██████╔╝   ██║   ██║  ██║███████╗███████╗                     ║
║    ╚═╝  ╚═╝ ╚═════╝    ╚═╝   ╚═╝  ╚═╝╚══════╝╚══════╝                     ║
║                                                                              ║
║                        ULTIMATE MULTIVERSE EDITION                          ║
║                                                                              ║
║                          Created by Võ Duy Bình                             ║
║                               © 2024                                        ║
║                                                                              ║
║  🌟 Revolutionary Battle Royale with Supernatural & Sci-Fi Elements 🌟     ║
║                                                                              ║
║  ✅ 100+ Player Multiplayer    ✅ Supernatural Events System               ║
║  ✅ Dimensional Rifts          ✅ Genetic Mutation Mechanics               ║
║  ✅ Reality Glitch Systems     ✅ Advanced AI & Weather                    ║
║  ✅ Voice Chat & Building      ✅ Anti-Cheat Protection                    ║
║                                                                              ║
║  Licensed under MIT License                                                  ║
║  All innovative systems are intellectual property of Võ Duy Bình            ║
║                                                                              ║
╚══════════════════════════════════════════════════════════════════════════════╝

Battle Royale Ultimate - Multiverse Edition
Created by Võ Duy Bình © 2024

This file is part of the Battle Royale Ultimate project, featuring revolutionary
gameplay mechanics that combine traditional Battle Royale with supernatural,
sci-fi, and fantasy elements never before seen in gaming.

Key Innovations:
- Supernatural Events (Zombies, Aliens, Time Rifts)
- Super Powers (Teleportation, Invisibility, Flight)
- Dimensional Rifts (Multiple Reality Layers)
- Genetic Mutations (20+ Unique Abilities)
- Reality Glitches (Matrix Mode, Duplicate Reality)

Licensed under MIT License.
*/

using UnityEngine;

namespace BattleRoyale.Core
{
    /// <summary>
    /// Game Header - Contains copyright and project information
    /// Part of Battle Royale Ultimate - Multiverse Edition
    /// Created by Võ Duy Bình © 2024
    /// </summary>
    public static class GameHeader
    {
        public const string PROJECT_NAME = "Battle Royale Ultimate - Multiverse Edition";
        public const string CREATOR = "Võ Duy Bình";
        public const string COPYRIGHT = "© 2024";
        public const string VERSION = "1.0.0 Ultimate Max Level";
        public const string LICENSE = "MIT License";
        
        public static void DisplayHeader()
        {
            Debug.Log(@"
╔══════════════════════════════════════════════════════════════════════════════╗
║                    BATTLE ROYALE ULTIMATE - MULTIVERSE                      ║
║                          Created by Võ Duy Bình                             ║
║                               © 2024                                        ║
╚══════════════════════════════════════════════════════════════════════════════╝
            ");
        }
        
        public static string GetFullCopyright()
        {
            return $"{PROJECT_NAME}\nCreated by {CREATOR} {COPYRIGHT}\nVersion: {VERSION}\nLicense: {LICENSE}";
        }
    }
}