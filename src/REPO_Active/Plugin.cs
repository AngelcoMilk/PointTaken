using System;
using BepInEx;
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
        private string? _keyName;
        private KeyCode _key;
        private double _retryAt;

        private void Awake()
        {
            try
            {
                _settings = new ModSettings(Config, message => Logger.LogWarning(message));
                _runtime = new ExtractionRuntime(message => Logger.LogWarning(message));
                Logger.LogInfo($"{PluginName} {PluginVersion} loaded. Mode={_settings.Mode}, Auto={_settings.Automatic}, " +
                    $"DiscoverAll={_settings.DiscoverAll}, Key={_settings.Key}");
            }
            catch (Exception ex)
            {
                enabled = false;
                Logger.LogError($"Failed to initialize {PluginName}. {ex}");
            }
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
                if (_keyName != _settings.Key)
                {
                    _keyName = _settings.Key;
                    _key = Enum.TryParse(_keyName, out KeyCode parsed) ? parsed : KeyCode.F3;
                }

                bool manual = _key != KeyCode.None && Input.GetKeyDown(_key);
                var decision = _runtime.Tick(now, manual, _settings.Automatic, _settings.DiscoverAll, _settings.Mode);
                if (decision == ActivationDecision.Unconfirmed)
                {
                    Logger.LogWarning("Activation unconfirmed. Automatic requests paused until the round state changes. Manual activation remains available.");
                }
                else if (manual && decision != ActivationDecision.None)
                {
                    Logger.LogDebug($"Manual activation decision: {decision}");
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
