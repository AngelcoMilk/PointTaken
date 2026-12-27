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
        public void BothReadmeExamplesMatchTheGeneratedDefaultConfig()
        {
            Load();
            var generated = File.ReadAllText(_path);
            var readme = File.ReadAllText(Path.Combine(TestContext.CurrentContext.TestDirectory, "README.md"));
            var examples = Regex.Matches(readme, @"(?ms)^```ini\r?\n(.*?)^```\r?$");
            Assert.That(examples, Has.Count.EqualTo(2));
            foreach (Match example in examples)
                Assert.That(Entries(example.Groups[1].Value), Is.EquivalentTo(Entries(generated)));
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
        public void DefaultsAndBindingsAreStableAndLive()
        {
            var file = new ConfigFile(_path, false);
            var settings = new ModSettings(file, message => Assert.Fail(message));
            Assert.That(file.Count, Is.EqualTo(4));
            Assert.That(settings.Mode, Is.EqualTo(PlanningMode.Classic));
            Assert.That(file.SaveOnConfigSet, Is.True);
            Assert.That(settings.Automatic, Is.False);
            Assert.That(settings.DiscoverAll, Is.False);
            Assert.That(settings.Key, Is.EqualTo("F3"));

            file["Auto", "AutoActivate"].BoxedValue = true;
            file["Planning", "Mode"].BoxedValue = PlanningMode.Adaptive;
            Assert.That(settings.Mode, Is.EqualTo(PlanningMode.Adaptive));
            file["Discovery", "DiscoverAllPoints"].BoxedValue = true;
            file["Keybinds", "ActivateNearestKey"].BoxedValue = "Mouse5";
            Assert.That(settings.Automatic && settings.DiscoverAll, Is.True);
            Assert.That(settings.Key, Is.EqualTo("Mouse5"));
            var again = Load();
            Assert.That(again.Mode, Is.EqualTo(PlanningMode.Adaptive));
            Assert.That(again.Automatic && again.DiscoverAll, Is.True);
            Assert.That(again.Key, Is.EqualTo("Mouse5"));
            Assert.That(Directory.GetFiles(_directory), Has.Length.EqualTo(1));
        }

        [TestCase("ActivateNearest = X", "X")]
        [TestCase("ActivateNearestShortcut = F9 + LeftShift", "F9")]
        [TestCase("ActivateNearestShortcut = LeftAlt, mouse4", "Mouse4")]
        [TestCase("ActivateNearest = Q\nActivateNearestShortcut = F8\nActivateNearestKey = None", "None")]
        [TestCase("ActivateNearestKey = BadKey", "F3")]
        [TestCase("ActivateNearestKey = alpha2", "Alpha2")]
        public void MigrationPreservesBooleansAndUnknownKeysAndBacksUpOnce(string keys, string expected)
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
            Assert.That(saved, Does.Not.Contain("ActivateNearestShortcut ="));
            Assert.That(saved, Does.Not.Contain("ActivateNearest ="));
            Assert.That(File.ReadAllText(Directory.GetFiles(_directory, "*.bak.*").Single()), Is.EqualTo(original));
        }

        [Test]
        public void CallerCanSuppressSaving()
        {
            const string original = "[Keybinds]\nActivateNearest = Mouse3";
            File.WriteAllText(_path, original);
            var file = new ConfigFile(_path, false) { SaveOnConfigSet = false };
            var settings = new ModSettings(file, message => Assert.Fail(message));
            Assert.That(file.SaveOnConfigSet, Is.False);
            Assert.That(settings.Key, Is.EqualTo("Mouse3"));
            Assert.That(File.ReadAllText(_path), Is.EqualTo(original));
        }
    }
}
