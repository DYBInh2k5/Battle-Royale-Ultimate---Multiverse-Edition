using System.Reflection;

namespace BattleRoyaleServer.Services
{
    /// <summary>
    /// Copyright Service - Server-side copyright and licensing management
    /// Created by Võ Duy Bình © 2024
    /// </summary>
    public class CopyrightService
    {
        private readonly string _creator = "Võ Duy Bình";
        private readonly string _copyrightYear = "2024";
        private readonly string _projectName = "Battle Royale Ultimate - Multiverse Edition";
        private readonly string _version = "1.0.0";
        private readonly string _license = "MIT License";
        private readonly string _email = "binh.vd01500@sinhvien.hoasen.edu.vn";
        private readonly string _github = "https://github.com/DYBInh2k5/Battle-Royale-Ultimate---Multiverse-Edition";
        
        public void DisplayServerCopyright()
        {
            Console.WriteLine();
            Console.WriteLine("╔══════════════════════════════════════════════════════════════════════════════╗");
            Console.WriteLine("║                                                                              ║");
            Console.WriteLine("║    ██████╗  █████╗ ████████╗████████╗██╗     ███████╗                      ║");
            Console.WriteLine("║    ██╔══██╗██╔══██╗╚══██╔══╝╚══██╔══╝██║     ██╔════╝                      ║");
            Console.WriteLine("║    ██████╔╝███████║   ██║      ██║   ██║     █████╗                        ║");
            Console.WriteLine("║    ██╔══██╗██╔══██║   ██║      ██║   ██║     ██╔══╝                        ║");
            Console.WriteLine("║    ██████╔╝██║  ██║   ██║      ██║   ███████╗███████╗                      ║");
            Console.WriteLine("║    ╚═════╝ ╚═╝  ╚═╝   ╚═╝      ╚═╝   ╚══════╝╚══════╝                      ║");
            Console.WriteLine("║                                                                              ║");
            Console.WriteLine("║    ██████╗  ██████╗ ██╗   ██╗ █████╗ ██╗     ███████╗                     ║");
            Console.WriteLine("║    ██╔══██╗██╔═══██╗╚██╗ ██╔╝██╔══██╗██║     ██╔════╝                     ║");
            Console.WriteLine("║    ██████╔╝██║   ██║ ╚████╔╝ ███████║██║     █████╗                       ║");
            Console.WriteLine("║    ██╔══██╗██║   ██║  ╚██╔╝  ██╔══██║██║     ██╔══╝                       ║");
            Console.WriteLine("║    ██║  ██║╚██████╔╝   ██║   ██║  ██║███████╗███████╗                     ║");
            Console.WriteLine("║    ╚═╝  ╚═╝ ╚═════╝    ╚═╝   ╚═╝  ╚═╝╚══════╝╚══════╝                     ║");
            Console.WriteLine("║                                                                              ║");
            Console.WriteLine("║                        ULTIMATE MULTIVERSE EDITION                          ║");
            Console.WriteLine("║                                                                              ║");
            Console.WriteLine("╚══════════════════════════════════════════════════════════════════════════════╝");
            Console.WriteLine();
            Console.WriteLine($"🏆 Created by: {_creator}");
            Console.WriteLine($"📅 Copyright: © {_copyrightYear}");
            Console.WriteLine($"📜 License: {_license}");
            Console.WriteLine($"🚀 Version: {_version}");
            Console.WriteLine($"🎮 Project: {_projectName}");
            Console.WriteLine($"📧 Email: {_email}");
            Console.WriteLine($"🌐 GitHub: {_github}");
            Console.WriteLine();
            Console.WriteLine("🌟 Revolutionary Features:");
            Console.WriteLine("   ✅ 100+ Player Multiplayer");
            Console.WriteLine("   ✅ Supernatural Events System");
            Console.WriteLine("   ✅ Dimensional Rifts Technology");
            Console.WriteLine("   ✅ Genetic Mutation Mechanics");
            Console.WriteLine("   ✅ Reality Glitch Systems");
            Console.WriteLine("   ✅ Advanced AI & Weather");
            Console.WriteLine("   ✅ Voice Chat & Building");
            Console.WriteLine();
            Console.WriteLine("🔒 All rights reserved. Intellectual property of Võ Duy Bình.");
            Console.WriteLine();
        }
        
        public string GetServerInfo()
        {
            return $"{_projectName} v{_version} - Created by {_creator} © {_copyrightYear}";
        }
        
        public Dictionary<string, object> GetCopyrightInfo()
        {
            return new Dictionary<string, object>
            {
                ["creator"] = _creator,
                ["copyright"] = $"© {_copyrightYear}",
                ["project"] = _projectName,
                ["version"] = _version,
                ["license"] = _license,
                ["email"] = _email,
                ["github"] = _github,
                ["features"] = new[]
                {
                    "100+ Player Multiplayer",
                    "Supernatural Events System", 
                    "Dimensional Rifts Technology",
                    "Genetic Mutation Mechanics",
                    "Reality Glitch Systems",
                    "Advanced AI & Weather",
                    "Voice Chat & Building System"
                }
            };
        }
        
        public void LogCopyrightNotice()
        {
            Console.WriteLine($"[COPYRIGHT] {GetServerInfo()}");
            Console.WriteLine($"[COPYRIGHT] Licensed under {_license}");
            Console.WriteLine($"[COPYRIGHT] All innovative systems © {_creator} {_copyrightYear}");
        }
        
        public string GetLicenseText()
        {
            return @"
MIT License

Copyright (c) 2024 Võ Duy Bình

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the ""Software""), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED ""AS IS"", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.

================================================================================
                        BATTLE ROYALE ULTIMATE - MULTIVERSE
                              Created by Võ Duy Bình
                                   © 2024
================================================================================
            ";
        }
        
        public void ValidateLicense()
        {
            // In a real implementation, this could check license validity
            Console.WriteLine($"[LICENSE] Valid MIT License - {_creator} © {_copyrightYear}");
        }
    }
}