using System;
using System.Collections.Generic;
using System.IO;
using BepInEx.Configuration;

namespace REPO_Active.Config
{
    internal sealed class ModSettings
    {
        private const string KeySection = "Keybinds";
        private const string KeyName = "ActivateNearestKey";
        private const string DefaultKey = "F3";
        private static readonly string[] Keys = BuildKeys();

        private readonly ConfigEntry<bool> _auto;
        private readonly ConfigEntry<bool> _discoverAll;
        private readonly ConfigEntry<string> _key;
        private readonly ConfigEntry<PlanningMode> _mode;

        internal bool Automatic => _auto.Value;
        internal bool DiscoverAll => _discoverAll.Value;
        internal string Key => _key.Value;
        internal PlanningMode Mode => _mode.Value == PlanningMode.Adaptive ? PlanningMode.Adaptive : PlanningMode.Classic;

        internal ModSettings(ConfigFile file, Action<string> warn)
        {
            // Bind 能读取 BepInEx 已加载的旧键。集中保存，避免逐个绑定时覆盖原配置。
            bool save = file.SaveOnConfigSet;
            file.SaveOnConfigSet = false;
            try
            {
                string current = TakeKey(file, KeyName);
                string shortcut = TakeKey(file, "ActivateNearestShortcut");
                string legacy = TakeKey(file, "ActivateNearest");
                string name = NormalizeKey(current.Length != 0 ? current : shortcut.Length != 0 ? shortcut : legacy);

                _mode = file.Bind("Planning", "Mode", PlanningMode.Classic,
                    "Classic keeps the shortest route. Adaptive is experimental. Adaptive auto activation runs on the host or in single player. Clients can still use the hotkey.");
                _auto = file.Bind("Auto", "AutoActivate", false, "Auto activate when idle.");
                _discoverAll = file.Bind("Discovery", "DiscoverAllPoints", false,
                    "If true, treat all extraction points as discovered.");
                _key = file.Bind(KeySection, KeyName, DefaultKey, new ConfigDescription(
                    "Press to activate next extraction point.", new AcceptableValueList<string>(Keys)));
                _key.Value = name;

                bool migrated = shortcut.Length != 0 || legacy.Length != 0 ||
                    (current.Length != 0 && current != name);
                if (save && (!migrated || BackUp(file.ConfigFilePath, warn)))
                {
                    file.Save();
                }
            }
            finally
            {
                file.SaveOnConfigSet = save;
            }
        }

        private static string TakeKey(ConfigFile file, string key)
        {
            var definition = new ConfigDefinition(KeySection, key);
            string value = file.Bind(definition, string.Empty).Value;
            file.Remove(definition);
            return value.Trim();
        }

        private static bool BackUp(string path, Action<string> warn)
        {
            try
            {
                File.Copy(path, path + ".bak." + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff"), false);
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                warn($"Could not back up configuration. Skipped migration save. {ex.Message}");
                return false;
            }
        }

        internal static string NormalizeKey(string text)
        {
            // 早期 KeyboardShortcut 可能包含组合键；当前下拉框只保存主键。
            foreach (string part in text.Split('+', ','))
            {
                string key = part.Trim();
                foreach (string name in Keys)
                {
                    if (string.Equals(key, name, StringComparison.OrdinalIgnoreCase))
                    {
                        return name;
                    }
                }
            }
            return DefaultKey;
        }

        private static string[] BuildKeys()
        {
            var keys = new List<string> { "None" };
            for (int i = 1; i <= 12; i++)
            {
                keys.Add("F" + i);
            }
            for (char c = 'A'; c <= 'Z'; c++)
            {
                keys.Add(c.ToString());
            }
            for (int i = 0; i <= 9; i++)
            {
                keys.Add("Alpha" + i);
            }
            keys.AddRange(new[] { "Mouse3", "Mouse4", "Mouse5" });
            return keys.ToArray();
        }
    }
}
