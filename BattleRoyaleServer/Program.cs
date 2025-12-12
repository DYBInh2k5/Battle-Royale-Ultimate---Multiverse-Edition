using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using BattleRoyaleServer.Services;
using BattleRoyaleServer.Hubs;

namespace BattleRoyaleServer
{
    public class Program
    {
        public static void Main(string[] args)
        {
            // Display copyright information
            var copyrightService = new CopyrightService();
            copyrightService.DisplayServerCopyright();
            copyrightService.LogCopyrightNotice();
            
            var builder = WebApplication.CreateBuilder(args);
            
            // Add services
            builder.Services.AddControllers();
            builder.Services.AddSignalR();
            
            // Custom services
            builder.Services.AddSingleton<MatchmakingService>();
            builder.Services.AddSingleton<GameStateService>();
            builder.Services.AddSingleton<PlayerService>();
            builder.Services.AddSingleton<AntiCheatService>();
            builder.Services.AddSingleton<CopyrightService>();
            
            // CORS for Unity client
            builder.Services.AddCors(options =>
            {
                options.AddPolicy("AllowUnity", policy =>
                {
                    policy.AllowAnyOrigin()
                          .AllowAnyMethod()
                          .AllowAnyHeader();
                });
            });
            
            var app = builder.Build();
            
            // Configure pipeline
            if (app.Environment.IsDevelopment())
            {
                app.UseDeveloperExceptionPage();
            }
            
            app.UseRouting();
            app.UseCors("AllowUnity");
            
            app.MapControllers();
            app.MapHub<GameHub>("/gamehub");
            
            // Start background services
            var matchmakingService = app.Services.GetRequiredService<MatchmakingService>();
            matchmakingService.StartMatchmaking();
            
            Console.WriteLine("🚀 Battle Royale Ultimate Server starting...");
            Console.WriteLine("🌐 Game Hub available at: /gamehub");
            Console.WriteLine("👨‍💻 Created by Võ Duy Bình © 2024");
            Console.WriteLine("📧 Contact: binh.vd01500@sinhvien.hoasen.edu.vn");
            Console.WriteLine("🌐 GitHub: https://github.com/DYBInh2k5/Battle-Royale-Ultimate---Multiverse-Edition");
            
            app.Run();
        }
    }
}