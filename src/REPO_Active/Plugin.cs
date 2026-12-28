using System;
using BepInEx;
using BepInEx.Configuration;
using REPO_Active.Config;
using REPO_Active.Domain;
using REPO_Active.Runtime;
using UnityEngine;

namespace REPO_Active
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public sealed class Plugin : BaseUnityPlugin
    {
        // Keep existing BepInEx profiles and dependencies on the same plugin ID.
        public const string PluginGuid = "angelcomilk.repo_active";
        public const string PluginName = "PointTaken";
        public const string PluginVersion = BuildInfo.Version;

        private ExtractionRuntime _runtime = null!;
        private ModSettings _settings = null!;
        private ActivationHotkey _hotkey = null!;
        private double _retryAt;
        private ActivationDecision _lastDecision;

        private string SettingsSummary() =>
            $"Mode={_settings.Mode}, Auto={_settings.Automatic}, DiscoverAll={_settings.DiscoverAll}, Key={_settings.Key}";

        private void Awake()
        {
            try
            {
                _settings = new ModSettings(Config, message => Logger.LogWarning(message));
                _hotkey = new ActivationHotkey(_settings.Key);
                _runtime = new ExtractionRuntime(message => Logger.LogWarning(message));
                Logger.LogInfo($"{PluginName} {PluginVersion} loaded. {SettingsSummary()}");
                Config.SettingChanged += OnSettingChanged;
            }
            catch (Exception ex)
            {
                enabled = false;
                Logger.LogError($"Failed to initialize {PluginName}. {ex}");
            }
        }

        private void OnDestroy() => Config.SettingChanged -= OnSettingChanged;

        private void OnSettingChanged(object sender, SettingChangedEventArgs args)
        {
            _lastDecision = ActivationDecision.None;
            Logger.LogInfo($"Settings changed. {SettingsSummary()}");
        }

        private void Update()
        {
            double now = Time.realtimeSinceStartupAsDouble;
            if (now < _retryAt)
            {
                return;
            }

            try
            {
                bool manual = _hotkey.Pressed(_settings.Key, now);
                var decision = _runtime.Tick(now, manual, _settings.Automatic, _settings.DiscoverAll, _settings.Mode);
                // 周期采样只记状态变化。每次真实请求和手动按键都保留结果。
                if (decision == ActivationDecision.None || (!manual && !_settings.Automatic)) return;
                if (!manual && decision == _lastDecision && decision != ActivationDecision.Request) return;
                _lastDecision = decision;
                if (decision == ActivationDecision.Unconfirmed)
                {
                    Logger.LogWarning("Activation unconfirmed. Automatic requests paused until the round state changes. Manual activation remains available.");
                }
                else
                {
                    Logger.LogInfo($"{_settings.Mode} {(manual ? "hotkey" : "auto")} activation: {decision}");
                }
            }
            catch (MissingMemberException ex)
            {
                enabled = false;
                Logger.LogError($"Game API mismatch. Disabled {PluginName} for this session. {ex}");
            }
            catch (Exception ex)
            {
                _retryAt = now + 5;
                Logger.LogWarning($"Extraction update failed. Retrying in 5 seconds. {ex}");
            }
        }
    }
}
