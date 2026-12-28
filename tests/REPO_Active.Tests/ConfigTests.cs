using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using BepInEx.Configuration;
using NUnit.Framework;
using REPO_Active.Config;

namespace REPO_Active.Tests
{
    [TestFixture]
    internal sealed class ConfigTests
    {
        private const string LanguageSection = "语言 / Language";
        private const string LanguageKey = "配置语言 / Config Language";
        private const string AdaptiveChinese = "团队规划（实验性）";
        private string _directory = null!;
        private string _path = null!;

        [SetUp]
        public void CreateProfile()
        {
            _directory = Path.Combine(Path.GetTempPath(), "REPO_Active.Tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_directory);
            _path = Path.Combine(_directory, "angelcomilk.repo_active.cfg");
        }

        [TearDown]
        public void RemoveProfile() => Directory.Delete(_directory, true);

        private ModSettings Load() => new ModSettings(new ConfigFile(_path, false), message => Assert.Fail(message));

        [Test]
        public void ReadmeExamplesLoadWithTheirDocumentedSettingsIncludingLegacyOptOuts()
        {
            Load();
            var chinese = Entries(File.ReadAllText(_path)).ToArray();
            File.WriteAllText(_path, $"[{LanguageSection}]\n{LanguageKey} = English\n");
            Load();
            var english = Entries(File.ReadAllText(_path)).ToArray();
            string[] legacy =
            {
                "[Planning] Mode = Classic", "[Auto] AutoActivate = false",
                "[Discovery] DiscoverAllPoints = false", "[Keybinds] ActivateNearestKey = F3"
            };
            string[] migratedLegacy =
            {
                "[玩法] 规划模式 = 经典规划", "[玩法] 自动开点 = false", "[玩法] 全图发现 = false",
                "[快捷键] 开启下一站 = F3", $"[{LanguageSection}] {LanguageKey} = 中文"
            };
            var readme = File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "README.md"));
            var examples = Regex.Matches(readme, @"(?ms)^```ini\r?\n(.*?)^```\r?$");
            Assert.That(examples, Has.Count.EqualTo(2));
            foreach (Match example in examples)
            {
                // 旧分组的示例也必须能直接作为配置使用。缺项或多项都应报错。
                string ini = example.Groups[1].Value;
                var documented = Entries(ini).ToArray();
                bool isEnglish = documented.Contains($"[{LanguageSection}] {LanguageKey} = English");
                var defaults = isEnglish ? english : chinese;
                Assert.That(documented, Is.EquivalentTo(defaults).Or.EquivalentTo(legacy));
                File.WriteAllText(_path, ini);
                Load();
                var expected = documented.Contains(legacy[0]) ? migratedLegacy : defaults;
                Assert.That(Entries(File.ReadAllText(_path)), Is.EquivalentTo(expected));
            }
        }

        private static IEnumerable<string> Entries(string ini)
        {
            string section = string.Empty;
            foreach (var line in ini.Split('\n').Select(s => s.Trim()))
            {
                if (line.StartsWith("[")) section = line;
                else if (line.Length > 0 && !line.StartsWith("#")) yield return section + " " + line;
            }
        }

        [Test]
        public void NewProfileUsesChineseWithLocalizedChoicesAndLiveBindings()
        {
            var file = new ConfigFile(_path, false);
            var settings = new ModSettings(file, message => Assert.Fail(message));
            Assert.That(file.Keys.Select(k => k.Section + "." + k.Key), Is.EquivalentTo(new[]
            {
                "玩法.规划模式", "玩法.自动开点", "玩法.全图发现", "快捷键.开启下一站",
                LanguageSection + "." + LanguageKey
            }));
            AssertOptions(file[LanguageSection, LanguageKey], "中文", "English");
            AssertOptions(file["玩法", "规划模式"], "经典规划", AdaptiveChinese);
            Assert.That(file[LanguageSection, LanguageKey].BoxedValue, Is.EqualTo("中文"));
            Assert.That(file["玩法", "规划模式"].BoxedValue, Is.EqualTo("经典规划"));
            Assert.That(file["快捷键", "开启下一站"].SettingType, Is.EqualTo(typeof(KeyCode)));
            Assert.That(settings.Mode, Is.EqualTo(PlanningMode.Classic));
            Assert.That(file.SaveOnConfigSet, Is.True);
            Assert.That(settings.Automatic, Is.True);
            Assert.That(settings.DiscoverAll, Is.True);
            Assert.That(settings.Key, Is.EqualTo(KeyCode.F3));

            file["玩法", "自动开点"].BoxedValue = false;
            file["玩法", "规划模式"].BoxedValue = AdaptiveChinese;
            Assert.That(settings.Mode, Is.EqualTo(PlanningMode.Adaptive));
            file["玩法", "全图发现"].BoxedValue = false;
            file["快捷键", "开启下一站"].BoxedValue = KeyCode.Mouse5;
            Assert.That(settings.Automatic || settings.DiscoverAll, Is.False);
            Assert.That(settings.Key, Is.EqualTo(KeyCode.Mouse5));
            var again = Load();
            Assert.That(again.Mode, Is.EqualTo(PlanningMode.Adaptive));
            Assert.That(again.Automatic || again.DiscoverAll, Is.False);
            Assert.That(again.Key, Is.EqualTo(KeyCode.Mouse5));
            Assert.That(Directory.GetFiles(_directory), Has.Length.EqualTo(1));
        }

        [TestCase("中文", "玩法", "自动开点", "全图发现")]
        [TestCase("English", "Gameplay", "AutoActivate", "DiscoverAllPoints")]
        public void MissingSettingsAndResetUseClassicAutomaticFullMapDefaults(
            string language, string section, string autoKey, string discoveryKey)
        {
            File.WriteAllText(_path, $"[{LanguageSection}]\n{LanguageKey} = {language}\n" +
                $"[{section}]\n{autoKey} = false\n");
            var file = new ConfigFile(_path, false);
            var settings = new ModSettings(file, message => Assert.Fail(message));
            Assert.That(settings.Automatic, Is.False);
            Assert.That(settings.DiscoverAll, Is.True);
            file[section, discoveryKey].BoxedValue = false;
            foreach (var key in file.Keys) file[key].BoxedValue = file[key].DefaultValue;
            var reset = Load();
            Assert.That(reset.Mode, Is.EqualTo(PlanningMode.Classic));
            Assert.That(reset.Automatic && reset.DiscoverAll, Is.True);
            Assert.That(reset.Key, Is.EqualTo(KeyCode.F3));
        }

        private static void AssertOptions(ConfigEntryBase entry, params string[] expected)
        {
            Assert.That(entry.SettingType, Is.EqualTo(typeof(string)));
            Assert.That(entry.DefaultValue, Is.EqualTo(expected[0]));
            var options = (AcceptableValueList<string>)entry.Description.AcceptableValues;
            Assert.That(options.AcceptableValues, Is.EqualTo(expected));
        }

        [TestCase(KeyCode.None)]
        [TestCase(KeyCode.Mouse4)]
        public void LanguageRoundTripKeepsGameplayAndKeyAndRemovesInactiveNames(KeyCode binding)
        {
            var file = new ConfigFile(_path, false);
            var original = new ModSettings(file, message => Assert.Fail(message));
            // REPOConfig 可以先保存语言，再提交同一页上其他条目的改动。
            file[LanguageSection, LanguageKey].BoxedValue = "English";
            file["玩法", "规划模式"].BoxedValue = AdaptiveChinese;
            file["玩法", "自动开点"].BoxedValue = true;
            file["玩法", "全图发现"].BoxedValue = true;
            file["快捷键", "开启下一站"].BoxedValue = binding;
            Assert.That(original.Mode, Is.EqualTo(PlanningMode.Adaptive));

            file = new ConfigFile(_path, false);
            var english = new ModSettings(file, message => Assert.Fail(message));
            Assert.That(file.Keys.Select(k => k.Section + "." + k.Key), Is.EquivalentTo(new[]
            {
                "Gameplay.PlanningMode", "Gameplay.AutoActivate", "Gameplay.DiscoverAllPoints",
                "Keybinds.ActivateNextPoint", LanguageSection + "." + LanguageKey
            }));
            AssertOptions(file[LanguageSection, LanguageKey], "中文", "English");
            AssertOptions(file["Gameplay", "PlanningMode"], "Classic", "Adaptive");
            Assert.That(file[LanguageSection, LanguageKey].BoxedValue, Is.EqualTo("English"));
            Assert.That(file["Gameplay", "PlanningMode"].BoxedValue, Is.EqualTo("Adaptive"));
            Assert.That(file["Keybinds", "ActivateNextPoint"].SettingType, Is.EqualTo(typeof(KeyCode)));
            Assert.That(english.Mode, Is.EqualTo(PlanningMode.Adaptive));
            Assert.That(english.Automatic && english.DiscoverAll, Is.True);
            Assert.That(english.Key, Is.EqualTo(binding));
            Assert.That(File.ReadAllText(_path), Does.Not.Contain("[玩法]").And.Not.Contain("[快捷键]"));

            file["Gameplay", "PlanningMode"].BoxedValue = "Classic";
            Assert.That(english.Mode, Is.EqualTo(PlanningMode.Classic));
            file["Gameplay", "PlanningMode"].BoxedValue = "Adaptive";
            file["Gameplay", "AutoActivate"].BoxedValue = false;
            file[LanguageSection, LanguageKey].BoxedValue = "中文";
            var chinese = Load();
            Assert.That(chinese.Mode, Is.EqualTo(PlanningMode.Adaptive));
            Assert.That(chinese.Automatic, Is.False);
            Assert.That(chinese.DiscoverAll, Is.True);
            Assert.That(chinese.Key, Is.EqualTo(binding));
            string saved = File.ReadAllText(_path);
            Assert.That(saved, Does.Contain("规划模式 = " + AdaptiveChinese));
            Assert.That(saved, Does.Not.Contain("[Gameplay]").And.Not.Contain("[Keybinds]"));
            Assert.That(Entries(saved).Count(), Is.EqualTo(5));
            Assert.That(Directory.GetFiles(_directory), Has.Length.EqualTo(1));
        }

        [Test]
        public void OldEnglishOnlyProfileMigratesToChineseOnceWithoutChangingTheNativeKey()
        {
            const string original = "[Gameplay]\nPlanningMode = Adaptive\nAutoActivate = true\n" +
                "DiscoverAllPoints = true\n[Keybinds]\nActivateNextPoint = KeypadEnter\n[Custom]\nKeep = me\n";
            File.WriteAllText(_path, original);
            var settings = Load();
            Assert.That(settings.Mode, Is.EqualTo(PlanningMode.Adaptive));
            Assert.That(settings.Automatic && settings.DiscoverAll, Is.True);
            Assert.That(settings.Key, Is.EqualTo(KeyCode.KeypadEnter));
            Assert.That(Load().Key, Is.EqualTo(KeyCode.KeypadEnter));
            string saved = File.ReadAllText(_path);
            Assert.That(saved, Does.Contain("开启下一站 = KeypadEnter").And.Contain("Keep = me"));
            Assert.That(saved, Does.Contain(LanguageKey + " = 中文").And.Not.Contain("[Gameplay]"));
            Assert.That(File.ReadAllText(Directory.GetFiles(_directory, "*.bak.*").Single()), Is.EqualTo(original));
        }

        [TestCase("EN", true)]
        [TestCase("english", true)]
        [TestCase("中文", false)]
        [TestCase("Other", false)]
        public void SelectedLanguageWinsPerSettingAndTheOtherLanguageFillsMissingValues(string language, bool english)
        {
            File.WriteAllText(_path, $"[{LanguageSection}]\n{LanguageKey} = {language}\n" +
                $"[玩法]\n规划模式 = {AdaptiveChinese}\n自动开点 = false\n[快捷键]\n开启下一站 = None\n" +
                "[Gameplay]\nPlanningMode = Classic\nAutoActivate = true\nDiscoverAllPoints = true\n" +
                "[Keybinds]\nActivateNextPoint = F6\n");
            var settings = Load();
            Assert.That(settings.Mode, Is.EqualTo(english ? PlanningMode.Classic : PlanningMode.Adaptive));
            Assert.That(settings.Automatic, Is.EqualTo(english));
            Assert.That(settings.DiscoverAll, Is.True);
            Assert.That(settings.Key, Is.EqualTo(english ? KeyCode.F6 : KeyCode.None));
            string saved = File.ReadAllText(_path);
            Assert.That(saved, Does.Contain(LanguageKey + " = " + (english ? "English" : "中文")));
            Assert.That(Entries(saved).Count(), Is.EqualTo(5));
        }

        [TestCase("999999")]
        [TestCase("-1")]
        [TestCase("A, B")]
        public void InvalidNativeBindingCannotReachUnityOrSelectAnUnrelatedKey(string raw)
        {
            File.WriteAllText(_path, "[Keybinds]\nActivateNextPoint = " + raw);
            Assert.That(Load().Key, Is.EqualTo(KeyCode.F3));
            Assert.That(Load().Key, Is.EqualTo(KeyCode.F3));
        }

        [TestCase(KeyCode.None)]
        [TestCase(KeyCode.KeypadEnter)]
        [TestCase(KeyCode.Mouse2)]
        public void NativeBindingsSurviveRestartAndResetToF3(KeyCode key)
        {
            var file = new ConfigFile(_path, false);
            var settings = new ModSettings(file, message => Assert.Fail(message));
            var entry = file["快捷键", "开启下一站"];
            entry.BoxedValue = key;
            Assert.That(settings.Key, Is.EqualTo(key));
            Assert.That(Load().Key, Is.EqualTo(key));
            entry.BoxedValue = entry.DefaultValue;
            Assert.That(Load().Key, Is.EqualTo(KeyCode.F3));
            Assert.That(Directory.GetFiles(_directory), Has.Length.EqualTo(1));
        }

        [TestCase("ActivateNearest = X", KeyCode.X)]
        [TestCase("ActivateNearestShortcut = F9 + LeftShift", KeyCode.F9)]
        [TestCase("ActivateNearestShortcut = LeftAlt, mouse4", KeyCode.Mouse4)]
        [TestCase("ActivateNearest = Q\nActivateNearestShortcut = F8\nActivateNearestKey = None", KeyCode.None)]
        [TestCase("ActivateNearestKey = BadKey", KeyCode.F3)]
        [TestCase("ActivateNearestKey = alpha2", KeyCode.Alpha2)]
        public void MigrationPreservesBooleansAndUnknownKeysAndBacksUpOnce(string keys, KeyCode expected)
        {
            string original = "[Auto]\nAutoActivate = true\n[Discovery]\nDiscoverAllPoints = true\n" +
                "[Keybinds]\n" + keys + "\n[Custom]\nUnrelated = keep\n";
            File.WriteAllText(_path, original);
            var settings = Load();
            Assert.That(settings.Mode, Is.EqualTo(PlanningMode.Classic));
            Assert.That(settings.Automatic && settings.DiscoverAll, Is.True);
            Assert.That(settings.Key, Is.EqualTo(expected));
            Assert.That(Load().Key, Is.EqualTo(expected));
            string saved = File.ReadAllText(_path);
            Assert.That(saved, Does.Contain("Unrelated = keep"));
            Assert.That(saved, Does.Not.Contain("ActivateNearestKey ="));
            Assert.That(saved, Does.Not.Contain("ActivateNearestShortcut ="));
            Assert.That(saved, Does.Not.Contain("ActivateNearest ="));
            Assert.That(File.ReadAllText(Directory.GetFiles(_directory, "*.bak.*").Single()), Is.EqualTo(original));
        }

        [Test]
        public void RestoringDifferentLegacyProfilesKeepsEachBackupIntact()
        {
            string[] profiles = { "[Keybinds]\nActivateNearest = K", "[Keybinds]\nActivateNearest = Q" };
            foreach (string profile in profiles)
            {
                File.WriteAllText(_path, profile);
                Load();
            }
            var backups = Directory.GetFiles(_directory, "*.bak.*").Select(File.ReadAllText);
            Assert.That(backups, Is.EquivalentTo(profiles));
            Assert.That(Load().Key, Is.EqualTo(KeyCode.Q));
        }

        [Test]
        public void OldGameplaySettingsSurviveEvenWithoutAnOldKeybind()
        {
            const string original = "[Planning]\nMode = Adaptive\n[Auto]\nAutoActivate = true\n" +
                "[Discovery]\nDiscoverAllPoints = true\n";
            File.WriteAllText(_path, original);
            var settings = Load();
            Assert.That(settings.Mode, Is.EqualTo(PlanningMode.Adaptive));
            Assert.That(settings.Automatic && settings.DiscoverAll, Is.True);
            Assert.That(settings.Key, Is.EqualTo(KeyCode.F3));
            Assert.That(Load().Mode, Is.EqualTo(PlanningMode.Adaptive));
            Assert.That(File.ReadAllText(Directory.GetFiles(_directory, "*.bak.*").Single()), Is.EqualTo(original));
        }

        [Test]
        public void ExplicitNewSettingsWinOverStaleKeysEvenWhenDisabled()
        {
            File.WriteAllText(_path, "[Gameplay]\nPlanningMode = Classic\nAutoActivate = false\n" +
                "DiscoverAllPoints = false\n[Planning]\nMode = Adaptive\n[Auto]\nAutoActivate = true\n" +
                "[Discovery]\nDiscoverAllPoints = true\n[Keybinds]\nActivateNextPoint = None\n" +
                "ActivateNearestKey = F4\nActivateNearestShortcut = F8\nActivateNearest = Q\n");
            var settings = Load();
            Assert.That(settings.Mode, Is.EqualTo(PlanningMode.Classic));
            Assert.That(settings.Automatic || settings.DiscoverAll, Is.False);
            Assert.That(settings.Key, Is.EqualTo(KeyCode.None));
            Assert.That(Load().Key, Is.EqualTo(KeyCode.None));
            Assert.That(Entries(File.ReadAllText(_path)).Count(), Is.EqualTo(5));
            Assert.That(Directory.GetFiles(_directory, "*.bak.*"), Has.Length.EqualTo(1));
        }

        [Test]
        public void CallerCanSuppressSaving()
        {
            const string original = "[Keybinds]\nActivateNearest = Mouse3";
            File.WriteAllText(_path, original);
            var file = new ConfigFile(_path, false) { SaveOnConfigSet = false };
            var settings = new ModSettings(file, message => Assert.Fail(message));
            Assert.That(file.SaveOnConfigSet, Is.False);
            Assert.That(settings.Key, Is.EqualTo(KeyCode.Mouse3));
            Assert.That(File.ReadAllText(_path), Is.EqualTo(original));
        }
    }
}
