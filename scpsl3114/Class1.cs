using System;
using System.ComponentModel;
using Exiled.API.Features;
using Exiled.Events.EventArgs.Server;
using Exiled.API.Interfaces;
using System.Linq;
using MEC;
using PlayerRoles;

namespace scpsl3114
{
    /// <summary>
    /// SCP-3114刷新插件配置类
    /// </summary>
    public class Config : IConfig
    {
        [Description("是否启用插件")]
        public bool IsEnabled { get; set; } = true;

        [Description("是否启用调试模式")]
        public bool Debug { get; set; } = false;

        [Description("SCP-3114刷新几率 (0-100)")]
        public float SpawnChance { get; set; } = 25.0f;

        [Description("刷新SCP-3114所需的最低玩家数量")]
        public int MinimumPlayers { get; set; } = 8;

        [Description("是否只在非万圣节期间刷新SCP-3114")]
        public bool OnlyNonHalloween { get; set; } = true;

        [Description("是否启用SCP-3114刷新时的全服广播通知")]
        public bool EnableBroadcast { get; set; } = true;
    }

    /// <summary>
    /// SCP-3114刷新插件主类
    /// </summary>
    public class Scp3114Plugin : Plugin<Config>
    {
        public override string Name => "SCP-3114 Spawner";
        public override string Author => "Exiled Plugin";
        public override Version Version => new Version(1, 0, 0);
        public override string Prefix => "scp3114";

        private EventHandlers eventHandlers;

        public override void OnEnabled()
        {
            eventHandlers = new EventHandlers(this);
            Exiled.Events.Handlers.Server.RoundStarted += eventHandlers.OnRoundStarted;
            Log.Info($"SCP-3114刷新插件已启用。刷新几率: {Config.SpawnChance}%, 最低玩家数: {Config.MinimumPlayers}");
            base.OnEnabled();
        }

        public override void OnDisabled()
        {
            if (eventHandlers != null)
            {
                Exiled.Events.Handlers.Server.RoundStarted -= eventHandlers.OnRoundStarted;
                eventHandlers = null;
            }
            Log.Info("SCP-3114刷新插件已禁用。");
            base.OnDisabled();
        }
    }

    /// <summary>
    /// 事件处理器类
    /// </summary>
    public class EventHandlers
    {
        private readonly Scp3114Plugin plugin;
        private readonly Random random = new Random();

        public EventHandlers(Scp3114Plugin plugin)
        {
            this.plugin = plugin;
        }

        /// <summary>
        /// 回合开始时的事件处理
        /// </summary>
        public void OnRoundStarted()
        {
            try
            {
                // 检查是否满足刷新条件
                if (!ShouldSpawnScp3114())
                {
                    return;
                }

                // 延迟执行以确保所有玩家已正确生成
                Timing.CallDelayed(2f, () => SpawnScp3114());
            }
            catch (Exception ex)
            {
                Log.Error($"SCP-3114刷新过程中发生错误: {ex.Message}");
                if (plugin.Config.Debug)
                {
                    Log.Error($"详细错误信息: {ex}");
                }
            }
        }

        /// <summary>
        /// 检查是否应该刷新SCP-3114
        /// </summary>
        private bool ShouldSpawnScp3114()
        {
            // 检查玩家数量
            int playerCount = Player.List.Count();
            if (playerCount < plugin.Config.MinimumPlayers)
            {
                if (plugin.Config.Debug)
                {
                    Log.Info($"玩家数量不足: {playerCount}/{plugin.Config.MinimumPlayers}");
                }
                return false;
            }

            // 检查是否为万圣节期间（如果配置要求）
            if (plugin.Config.OnlyNonHalloween && IsHalloweenEvent())
            {
                if (plugin.Config.Debug)
                {
                    Log.Info("当前为万圣节活动期间，跳过SCP-3114刷新");
                }
                return false;
            }

            // 检查刷新几率
            double randomValue = random.NextDouble() * 100;
            bool shouldSpawn = randomValue <= plugin.Config.SpawnChance;
            
            if (plugin.Config.Debug)
            {
                Log.Info($"刷新几率检查: {randomValue:F2}% <= {plugin.Config.SpawnChance}% = {shouldSpawn}");
            }

            return shouldSpawn;
        }

        /// <summary>
        /// 检查是否为万圣节活动期间
        /// </summary>
        private bool IsHalloweenEvent()
        {
            // 检查当前日期是否在万圣节期间（通常是10月20日到11月5日）
            DateTime now = DateTime.Now;
            return (now.Month == 10 && now.Day >= 20) || (now.Month == 11 && now.Day <= 5);
        }

        /// <summary>
        /// 刷新SCP-3114
        /// </summary>
        private void SpawnScp3114()
        {
            try
            {
                // 获取所有SCP玩家
                var scpPlayers = Player.List.Where(p => p.IsScp && p.IsAlive).ToList();
                
                if (!scpPlayers.Any())
                {
                    if (plugin.Config.Debug)
                    {
                        Log.Warn("没有找到活着的SCP玩家来转换为SCP-3114");
                    }
                    return;
                }

                // 随机选择一个SCP玩家转换为SCP-3114
                var selectedPlayer = scpPlayers[random.Next(scpPlayers.Count)];
                
                // 设置玩家为SCP-3114
                selectedPlayer.Role.Set(RoleTypeId.Scp3114);
                
                Log.Info($"成功将玩家 {selectedPlayer.Nickname} 转换为SCP-3114");
                
                // 向所有玩家广播消息（如果启用）
                if (plugin.Config.EnableBroadcast)
                {
                    Map.Broadcast(10, "<color=red><b>SCP-3114已进入设施</b></color>");
                }
                
                if (plugin.Config.Debug)
                {
                    Log.Info($"SCP-3114已成功刷新，玩家: {selectedPlayer.Nickname} ({selectedPlayer.UserId})");
                }
            }
            catch (Exception ex)
            {
                Log.Error($"刷新SCP-3114时发生错误: {ex.Message}");
                if (plugin.Config.Debug)
                {
                    Log.Error($"详细错误信息: {ex}");
                }
            }
        }
    }
}
