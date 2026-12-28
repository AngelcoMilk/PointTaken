using UnityEngine;

namespace REPO_Active.Runtime
{
    internal sealed class ActivationHotkey
    {
        private const double RebindDelay = 0.35;
        private KeyCode _key;
        private double _armedAt;

        internal ActivationHotkey(KeyCode key) => _key = key;

        internal bool Pressed(KeyCode key, double now)
        {
            // 保存新键时仍可能读到这次录入，等下一次独立按下再开点。
            if (key != _key)
            {
                _key = key;
                _armedAt = now + RebindDelay;
            }

            return key != KeyCode.None && now >= _armedAt && Input.GetKeyDown(key);
        }
    }
}
