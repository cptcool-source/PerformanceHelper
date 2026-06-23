using System;
using System.Collections.Generic;
using Oxide.Core;
using Oxide.Game.Rust.Cui;
using UnityEngine;

namespace Oxide.Plugins
{
    [Info("PerformanceHelper", "OpenAI", "0.1.0")]
    [Description("Provides Rust players with a performance-help UI, copyable client optimization suggestions, and lightweight server health info.")]
    public class PerformanceHelper : RustPlugin
    {
        private const string PermAdmin = "performancehelper.admin";
        private const string PanelName = "PerformanceHelper.UI";
        private const string Accent = "0.24 0.63 0.87 1.0";
        private const string Bg = "0.08 0.08 0.10 0.96";
        private const string Bg2 = "0.14 0.14 0.18 0.95";
        private const string TextColor = "0.95 0.95 0.95 1.0";
        private const string Muted = "0.75 0.75 0.75 1.0";

        private PluginConfig config;
        private ServerSnapshot snapshot = new ServerSnapshot();

        private class PluginConfig
        {
            public bool EnableChatCommand = true;
            public bool EnableConsoleCommand = true;
            public string ChatCommand = "perfhelp";
            public string ConsoleCommand = "perfhelp.open";
            public bool ShowServerSnapshotToPlayers = true;
            public bool ShowClientCommandSuggestions = true;
            public bool EnableAutoRefreshSnapshot = true;
            public float SnapshotRefreshSeconds = 60f;
            public List<string> ClientConsoleSuggestions = new List<string>
            {
                "graphics.max_gibs 0",
                "grass.on false",
                "foliage.distance 50",
                "decal.max_decals 500",
                "fps.limit 0"
            };
            public List<string> QuickTips = new List<string>
            {
                "Lower shadows, water quality, and post-processing first. Those usually give the biggest FPS gains.",
                "Use an SSD, close overlays and background apps, and confirm the game is using your dedicated GPU.",
                "If raids cause hitching, lowering gibs and decals usually helps more than lowering texture quality.",
                "If your issue is rubberbanding rather than low FPS, test a closer server and a wired connection."
            };
            public List<string> AdvancedTips = new List<string>
            {
                "Test one change at a time in a live server and watch the in-game FPS counter after each change.",
                "If you have plenty of RAM, the default garbage-collection settings are often safer than aggressive tweaks.",
                "Grass and foliage settings can improve both performance and visibility, but some servers may consider extreme values a competitive issue.",
                "Fullscreen mode, updated GPU drivers, and disabled overlays often reduce stutter more than raw FPS settings alone."
            };
        }

        private class ServerSnapshot
        {
            public DateTime UpdatedUtc = DateTime.UtcNow;
            public int ActivePlayers;
            public int Sleepers;
            public int Entities;
            public float Fps;
            public string FpsBand = "Unknown";
            public string EntityBand = "Unknown";
            public string Note = "Snapshot not populated yet.";
        }

        protected override void LoadDefaultConfig()
        {
            config = new PluginConfig();
            SaveConfig();
        }

        protected override void LoadConfig()
        {
            base.LoadConfig();
            try
            {
                config = Config.ReadObject<PluginConfig>();
                if (config == null)
                {
                    throw new Exception("Config file was empty.");
                }
            }
            catch
            {
                PrintWarning("Configuration file is invalid; creating a new one.");
                LoadDefaultConfig();
            }
            SaveConfig();
        }

        protected override void SaveConfig() => Config.WriteObject(config, true);

        private void Init()
        {
            permission.RegisterPermission(PermAdmin, this);

            if (config.EnableChatCommand && !string.IsNullOrWhiteSpace(config.ChatCommand))
            {
                cmd.AddChatCommand(config.ChatCommand, this, nameof(CmdPerfHelp));
            }

            if (config.EnableConsoleCommand && !string.IsNullOrWhiteSpace(config.ConsoleCommand))
            {
                cmd.AddConsoleCommand(config.ConsoleCommand, this, nameof(CmdPerfHelpConsole));
            }
        }

        private void OnServerInitialized(bool initial)
        {
            RefreshSnapshot();

            if (config.EnableAutoRefreshSnapshot && config.SnapshotRefreshSeconds >= 15f)
            {
                timer.Every(config.SnapshotRefreshSeconds, RefreshSnapshot);
            }
        }

        private void Unload()
        {
            foreach (var player in BasePlayer.activePlayerList)
            {
                CuiHelper.DestroyUi(player, PanelName);
            }
        }

        private void CmdPerfHelp(BasePlayer player, string command, string[] args)
        {
            if (player == null) return;
            OpenMainUi(player);
        }

        private void CmdPerfHelpConsole(ConsoleSystem.Arg arg)
        {
            var player = arg?.Player();
            if (player == null) return;
            OpenMainUi(player);
        }

        [ConsoleCommand("perfhelp.close")]
        private void CmdClose(ConsoleSystem.Arg arg)
        {
            var player = arg?.Player();
            if (player == null) return;
            CuiHelper.DestroyUi(player, PanelName);
        }

        [ConsoleCommand("perfhelp.say.quick")]
        private void CmdSayQuick(ConsoleSystem.Arg arg)
        {
            var player = arg?.Player();
            if (player == null) return;
            SendQuickTips(player);
        }

        [ConsoleCommand("perfhelp.say.advanced")]
        private void CmdSayAdvanced(ConsoleSystem.Arg arg)
        {
            var player = arg?.Player();
            if (player == null) return;
            SendAdvancedTips(player);
        }

        [ConsoleCommand("perfhelp.say.commands")]
        private void CmdSayCommands(ConsoleSystem.Arg arg)
        {
            var player = arg?.Player();
            if (player == null) return;
            SendClientSuggestions(player);
        }

        [ConsoleCommand("perfhelp.say.server")]
        private void CmdSayServer(ConsoleSystem.Arg arg)
        {
            var player = arg?.Player();
            if (player == null) return;
            SendServerSnapshot(player);
        }

        [ConsoleCommand("perfhelp.refresh")]
        private void CmdRefresh(ConsoleSystem.Arg arg)
        {
            var player = arg?.Player();
            if (player == null || !permission.UserHasPermission(player.UserIDString, PermAdmin))
            {
                SendReply(player, "You do not have permission to refresh the snapshot.");
                return;
            }

            RefreshSnapshot();
            SendReply(player, "Performance snapshot refreshed.");
            OpenMainUi(player);
        }

        private void OpenMainUi(BasePlayer player)
        {
            CuiHelper.DestroyUi(player, PanelName);

            var container = new CuiElementContainer();

            container.Add(new CuiPanel
            {
                Image = { Color = Bg },
                RectTransform = { AnchorMin = "0.18 0.14", AnchorMax = "0.82 0.86" },
                CursorEnabled = true
            }, "Overlay", PanelName);

            container.Add(new CuiLabel
            {
                Text =
                {
                    Text = "Performance Helper",
                    FontSize = 24,
                    Align = TextAnchor.MiddleLeft,
                    Color = TextColor
                },
                RectTransform = { AnchorMin = "0.04 0.90", AnchorMax = "0.70 0.98" }
            }, PanelName);

            container.Add(new CuiButton
            {
                Button = { Color = "0.70 0.20 0.20 1.0", Command = "perfhelp.close" },
                RectTransform = { AnchorMin = "0.92 0.92", AnchorMax = "0.97 0.97" },
                Text = { Text = "X", FontSize = 16, Align = TextAnchor.MiddleCenter, Color = TextColor }
            }, PanelName);

            AddSection(container, PanelName, "Quick fixes", BuildQuickSection(), "0.04 0.56", "0.47 0.87");
            AddSection(container, PanelName, "Client console suggestions", BuildCommandsSection(), "0.53 0.56", "0.96 0.87");
            AddSection(container, PanelName, "Advanced notes", BuildAdvancedSection(), "0.04 0.15", "0.47 0.52");
            AddSection(container, PanelName, "Server snapshot", BuildServerSection(player), "0.53 0.15", "0.96 0.52");

            AddActionButton(container, PanelName, "Send quick tips to chat", "perfhelp.say.quick", "0.04 0.05", "0.26 0.11");
            AddActionButton(container, PanelName, "Send advanced tips", "perfhelp.say.advanced", "0.28 0.05", "0.50 0.11");
            AddActionButton(container, PanelName, "Send client commands", "perfhelp.say.commands", "0.52 0.05", "0.74 0.11");

            if (permission.UserHasPermission(player.UserIDString, PermAdmin))
            {
                AddActionButton(container, PanelName, "Refresh snapshot", "perfhelp.refresh", "0.76 0.05", "0.96 0.11");
            }
            else
            {
                AddActionButton(container, PanelName, "Send server snapshot", "perfhelp.say.server", "0.76 0.05", "0.96 0.11");
            }

            CuiHelper.AddUi(player, container);
        }

        private void AddSection(CuiElementContainer container, string parent, string title, string body, string anchorMin, string anchorMax)
        {
            var panel = container.Add(new CuiPanel
            {
                Image = { Color = Bg2 },
                RectTransform = { AnchorMin = anchorMin, AnchorMax = anchorMax }
            }, parent);

            container.Add(new CuiLabel
            {
                Text =
                {
                    Text = title,
                    FontSize = 18,
                    Align = TextAnchor.UpperLeft,
                    Color = Accent
                },
                RectTransform = { AnchorMin = "0.03 0.80", AnchorMax = "0.97 0.97" }
            }, panel);

            container.Add(new CuiLabel
            {
                Text =
                {
                    Text = body,
                    FontSize = 13,
                    Align = TextAnchor.UpperLeft,
                    Color = TextColor
                },
                RectTransform = { AnchorMin = "0.03 0.05", AnchorMax = "0.97 0.79" }
            }, panel);
        }

        private void AddActionButton(CuiElementContainer container, string parent, string text, string command, string anchorMin, string anchorMax)
        {
            container.Add(new CuiButton
            {
                Button = { Color = Accent, Command = command },
                RectTransform = { AnchorMin = anchorMin, AnchorMax = anchorMax },
                Text = { Text = text, FontSize = 14, Align = TextAnchor.MiddleCenter, Color = TextColor }
            }, parent);
        }

        private string BuildQuickSection()
        {
            var lines = new List<string>();
            for (var i = 0; i < config.QuickTips.Count; i++)
            {
                lines.Add($"{i + 1}. {config.QuickTips[i]}");
            }
            return string.Join("\n", lines);
        }

        private string BuildAdvancedSection()
        {
            var lines = new List<string>();
            for (var i = 0; i < config.AdvancedTips.Count; i++)
            {
                lines.Add($"{i + 1}. {config.AdvancedTips[i]}");
            }
            return string.Join("\n", lines);
        }

        private string BuildCommandsSection()
        {
            if (!config.ShowClientCommandSuggestions)
            {
                return "Client console suggestions are disabled in the config.";
            }

            var lines = new List<string>
            {
                "These must be pasted by the player into the F1 client console.",
                "The server cannot force-run client settings."
            };

            foreach (var cmdLine in config.ClientConsoleSuggestions)
            {
                lines.Add($"> {cmdLine}");
            }

            return string.Join("\n", lines);
        }

        private string BuildServerSection(BasePlayer player)
        {
            if (!config.ShowServerSnapshotToPlayers && !permission.UserHasPermission(player.UserIDString, PermAdmin))
            {
                return "Server snapshot is currently visible to admins only.";
            }

            return string.Join("\n", new[]
            {
                $"Updated: {snapshot.UpdatedUtc:HH:mm:ss} UTC",
                $"Players: {snapshot.ActivePlayers}",
                $"Sleepers: {snapshot.Sleepers}",
                $"Entities: {snapshot.Entities} ({snapshot.EntityBand})",
                $"Server FPS: {snapshot.Fps:0.0} ({snapshot.FpsBand})",
                $"Note: {snapshot.Note}"
            });
        }

        private void RefreshSnapshot()
        {
            snapshot.UpdatedUtc = DateTime.UtcNow;
            snapshot.ActivePlayers = BasePlayer.activePlayerList?.Count ?? 0;
            snapshot.Sleepers = BasePlayer.sleepingPlayerList?.Count ?? 0;
            snapshot.Entities = BaseNetworkable.serverEntities?.Count ?? 0;
            snapshot.Fps = Performance.current.frameRate;
            snapshot.FpsBand = GetFpsBand(snapshot.Fps);
            snapshot.EntityBand = GetEntityBand(snapshot.Entities);
            snapshot.Note = BuildSnapshotNote(snapshot);
        }

        private string BuildSnapshotNote(ServerSnapshot data)
        {
            if (data.Fps >= 200f && data.Entities < 150000)
                return "Server looks healthy from this quick snapshot.";

            if (data.Fps < 120f && data.Entities > 250000)
                return "Lower server FPS plus high entity counts may point to build-up, plugin load, or both.";

            if (data.Fps < 120f)
                return "Server FPS is lower than ideal. Check plugin cost, AI load, and save timing.";

            if (data.Entities > 300000)
                return "Entity count is getting high. Cleanup, wipes, and plugin review may help.";

            return "Snapshot is informational only; profile during peak hours for a real diagnosis.";
        }

        private string GetFpsBand(float fps)
        {
            if (fps >= 220f) return "Excellent";
            if (fps >= 160f) return "Good";
            if (fps >= 120f) return "Fair";
            return "Low";
        }

        private string GetEntityBand(int entities)
        {
            if (entities < 100000) return "Low";
            if (entities < 200000) return "Moderate";
            if (entities < 300000) return "High";
            return "Very high";
        }

        private void SendQuickTips(BasePlayer player)
        {
            SendReply(player, "Quick performance tips:");
            foreach (var tip in config.QuickTips)
            {
                SendReply(player, $"- {tip}");
            }
        }

        private void SendAdvancedTips(BasePlayer player)
        {
            SendReply(player, "Advanced performance notes:");
            foreach (var tip in config.AdvancedTips)
            {
                SendReply(player, $"- {tip}");
            }
        }

        private void SendClientSuggestions(BasePlayer player)
        {
            if (!config.ShowClientCommandSuggestions)
            {
                SendReply(player, "Client command suggestions are disabled by this server.");
                return;
            }

            SendReply(player, "Paste these into your F1 client console one by one and test after each change:");
            foreach (var cmdLine in config.ClientConsoleSuggestions)
            {
                SendReply(player, cmdLine);
            }
            SendReply(player, "Note: this server plugin can suggest client settings, but it cannot force-run them on your PC.");
        }

        private void SendServerSnapshot(BasePlayer player)
        {
            if (!config.ShowServerSnapshotToPlayers && !permission.UserHasPermission(player.UserIDString, PermAdmin))
            {
                SendReply(player, "Server snapshot is available to admins only.");
                return;
            }

            SendReply(player, $"Server FPS: {snapshot.Fps:0.0} ({snapshot.FpsBand}) | Players: {snapshot.ActivePlayers} | Sleepers: {snapshot.Sleepers} | Entities: {snapshot.Entities} ({snapshot.EntityBand})");
            SendReply(player, snapshot.Note);
        }
    }
}
