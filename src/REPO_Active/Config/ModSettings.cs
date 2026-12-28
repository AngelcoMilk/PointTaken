using System;
using System.IO;
using BepInEx.Configuration;
using UnityEngine;

namespace REPO_Active.Config
{
    internal sealed class ModSettings
    {
        private const string ClassicChinese = "经典规划";
        private const string AdaptiveChinese = "团队规划（实验性）";
        private const KeyCode DefaultKey = KeyCode.F3;

        private readonly ConfigEntry<bool> _auto;
        private readonly ConfigEntry<bool> _discoverAll;
        private readonly ConfigEntry<KeyCode> _key;
        private readonly ConfigEntry<string> _mode;
        private readonly string _adaptiveLabel;

        internal bool Automatic => _auto.Value;
        internal bool DiscoverAll => _discoverAll.Value;
        internal KeyCode Key => _key.Value;
        internal PlanningMode Mode => _mode.Value == _adaptiveLabel ? PlanningMode.Adaptive : PlanningMode.Classic;

        internal ModSettings(ConfigFile file, Action<string> warn)
        {
            // Bind 能读取 BepInEx 已加载的旧键。集中保存，避免逐个绑定时覆盖原配置。
            bool save = file.SaveOnConfigSet;
            file.SaveOnConfigSet = false;
            try
            {
                var menu = new LocalizedMenu(file);
                string? mode = menu.TakeLegacy("Planning", "Mode");
                string? auto = menu.TakeLegacy("Auto", "AutoActivate");
                string? discovery = menu.TakeLegacy("Discovery", "DiscoverAllPoints");
                string? key = menu.TakeLegacy("Keybinds", "ActivateNearestKey");
                string? shortcut = menu.TakeLegacy("Keybinds", "ActivateNearestShortcut");
                string? legacy = menu.TakeLegacy("Keybinds", "ActivateNearest");
                string? binding = key ?? shortcut ?? legacy;

                string classic = menu.IsEnglish ? nameof(PlanningMode.Classic) : ClassicChinese;
                _adaptiveLabel = menu.IsEnglish ? nameof(PlanningMode.Adaptive) : AdaptiveChinese;
                _mode = menu.Bind(
                    ("玩法", "规划模式", "经典规划优先减少绕路。团队规划还会考虑队友和货物的动向。"),
                    ("Gameplay", "PlanningMode", "Classic plans a short route home. Adaptive also considers team deliveries (experimental)."),
                    classic, mode, new AcceptableValueList<string>(classic, _adaptiveLabel),
                    value => IsAdaptive(value) ? _adaptiveLabel : classic);
                _auto = menu.Bind(
                    ("玩法", "自动开点", "首站由游戏开启。每站结算并解锁后，自动开启下一站。团队规划仅限单人或房主自动开点。"),
                    ("Gameplay", "AutoActivate", "The game opens the first station. After each payout, automatically open the next station once it unlocks. Adaptive auto requires the host or single player."),
                    true, auto);
                _discoverAll = menu.Bind(
                    ("玩法", "全图发现", "允许开启未探索的提取点。关闭时需靠近至 20 米内才能发现，发现后可远程开点。"),
                    ("Gameplay", "DiscoverAllPoints", "Allow undiscovered points to open. When off, approach within 20 m to discover a point."),
                    true, discovery);
                _key = menu.Bind(
                    ("快捷键", "开启下一站", "首站完成后可手动开启下一站，自动模式下也可用。改键时按 Delete 解绑（None）。"),
                    ("Keybinds", "ActivateNextPoint", "After the first extraction, request the next station even in auto mode. Press Delete while rebinding to clear (None)."),
                    DefaultKey, binding == null ? null : LegacyKey(binding).ToString(),
                    translate: ParseBinding);
                menu.BindLanguage();

                if (save && (!menu.NeedsBackup || BackUp(file.ConfigFilePath, warn)))
                {
                    file.Save();
                }
            }
            finally
            {
                file.SaveOnConfigSet = save;
            }
        }

        private static bool IsAdaptive(string value) =>
            value == AdaptiveChinese || Enum.TryParse(value, true, out PlanningMode mode) && mode == PlanningMode.Adaptive;

        private static bool BackUp(string path, Action<string> warn)
        {
            try
            {
                string backup = path + ".bak." + DateTime.UtcNow.ToString("yyyyMMddHHmmssfff");
                if (File.Exists(backup)) backup += "." + Guid.NewGuid().ToString("N").Substring(0, 8);
                File.Copy(path, backup, false);
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                warn($"Could not back up configuration. Skipped migration save. {ex.Message}");
                return false;
            }
        }

        private static string ParseBinding(string text)
        {
            // Enum.TryParse 会把逗号分隔的多键按位合并，也会接受不存在的数值。
            return text.IndexOf(',') < 0 && Enum.TryParse(text, true, out KeyCode code) &&
                Enum.IsDefined(typeof(KeyCode), code) ? code.ToString() : DefaultKey.ToString();
        }

        private static KeyCode LegacyKey(string text)
        {
            // 旧组合键沿用旧版支持的主键范围，避免把 LeftAlt + F9 迁移成 LeftAlt。
            foreach (string part in text.Split('+', ','))
            {
                string key = part.Trim();
                if (!Enum.TryParse(key, true, out KeyCode code) ||
                    !string.Equals(key, code.ToString(), StringComparison.OrdinalIgnoreCase)) continue;
                if (code is KeyCode.None or >= KeyCode.F1 and <= KeyCode.F12
                    or >= KeyCode.A and <= KeyCode.Z or >= KeyCode.Alpha0 and <= KeyCode.Alpha9
                    or >= KeyCode.Mouse3 and <= KeyCode.Mouse5) return code;
            }
            return DefaultKey;
        }
    }
}
