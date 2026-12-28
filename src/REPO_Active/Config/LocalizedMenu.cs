using System;
using BepInEx.Configuration;

namespace REPO_Active.Config
{
    // REPOConfig 用配置分组与键名生成标题。和 ShrinkCart 一样，在插件加载时按语言绑定一套条目。
    internal sealed class LocalizedMenu
    {
        private const string LanguageSection = "语言 / Language";
        private const string LanguageKey = "配置语言 / Config Language";
        private const string Chinese = "中文";
        private const string English = "English";
        private readonly ConfigFile _file;
        private readonly bool _hasLanguage;

        internal bool IsEnglish { get; }
        internal bool NeedsBackup { get; private set; }

        internal LocalizedMenu(ConfigFile file)
        {
            _file = file;
            string? language = Take(LanguageSection, LanguageKey);
            _hasLanguage = language != null;
            IsEnglish = string.Equals(language, English, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(language, "EN", StringComparison.OrdinalIgnoreCase);
        }

        internal string? TakeLegacy(string section, string key)
        {
            string? value = Take(section, key);
            NeedsBackup |= value != null;
            return value;
        }

        internal ConfigEntry<T> Bind<T>(
            (string Section, string Key, string Description) chinese,
            (string Section, string Key, string Description) english,
            T defaultValue, string? legacy, AcceptableValueBase? options = null,
            Func<string, string>? translate = null)
        {
            // 同时取出两套键，优先当前语言。显式的 false、None 和默认模式也要保留。
            string? zh = Take(chinese.Section, chinese.Key);
            string? en = Take(english.Section, english.Key);
            NeedsBackup |= !_hasLanguage && en != null;
            string? stored = (IsEnglish ? en ?? zh : zh ?? en) ?? legacy;
            var active = IsEnglish ? english : chinese;
            var entry = _file.Bind(active.Section, active.Key, defaultValue,
                new ConfigDescription(active.Description, options));
            if (stored != null) entry.SetSerializedValue(translate == null ? stored : translate(stored));
            return entry;
        }

        internal void BindLanguage()
        {
            var language = _file.Bind(LanguageSection, LanguageKey, Chinese, new ConfigDescription(
                "应用后重启游戏，菜单和配置文件将使用所选语言。\n" +
                "Apply and restart the game to switch the menu and config file language.",
                new AcceptableValueList<string>(Chinese, English)));
            language.Value = IsEnglish ? English : Chinese;
        }

        // 在 SaveOnConfigSet 关闭期间通过公开 API 读取原始值，移除临时绑定和过期的另一套键。
        private string? Take(string section, string key)
        {
            var definition = new ConfigDefinition(section, key);
            string value = _file.ContainsKey(definition)
                ? _file[definition].GetSerializedValue()
                : _file.Bind(definition, string.Empty).Value;
            _file.Remove(definition);
            return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
        }
    }
}
