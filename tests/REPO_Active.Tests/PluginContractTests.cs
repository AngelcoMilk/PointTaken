using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Mono.Cecil;
using Mono.Cecil.Cil;
using NUnit.Framework;

namespace REPO_Active.Tests
{
    [TestFixture]
    internal sealed class PluginContractTests
    {
        private static string Managed => typeof(PluginContractTests).Assembly
            .GetCustomAttributes<AssemblyMetadataAttribute>().Single(a => a.Key == "UnityManagedPath").Value!;

        private static AssemblyDefinition ReadPlugin()
        {
            return AssemblyDefinition.ReadAssembly(Path.Combine(
                TestContext.CurrentContext.TestDirectory, "REPO_Active.dll"));
        }

        [Test]
        public void PluginIdentityAndRuntimeReferencesStayCompatible()
        {
            using var plugin = ReadPlugin();
            var root = plugin.MainModule.GetType("REPO_Active.Plugin");
            Assert.That(root.BaseType.FullName, Is.EqualTo("BepInEx.BaseUnityPlugin"));
            var info = root.CustomAttributes.Single(a => a.AttributeType.FullName == "BepInEx.BepInPlugin");
            Assert.That(info.ConstructorArguments.Select(arg => arg.Value), Is.EqualTo(new object[]
            {
                "angelcomilk.repo_active", "REPO_Active", plugin.Name.Version.ToString(3)
            }));
            Assert.That(plugin.CustomAttributes.Any(a =>
                a.AttributeType.Name == "IgnoresAccessChecksToAttribute" &&
                (string)a.ConstructorArguments[0].Value == "Assembly-CSharp"), Is.True);
            string[] allowed = { "netstandard", "BepInEx", "Assembly-CSharp", "UnityEngine.CoreModule",
                "UnityEngine.InputLegacyModule", "UnityEngine.AIModule" };
            Assert.That(plugin.MainModule.AssemblyReferences.Select(a => a.Name), Is.SubsetOf(allowed));
        }

        [Test]
        public void AllGameReferencesResolveAndNonPublicAccessIsReadOnlyAndIsolated()
        {
            using var resolver = new DefaultAssemblyResolver();
            resolver.AddSearchDirectory(Managed);
            using var plugin = AssemblyDefinition.ReadAssembly(
                Path.Combine(TestContext.CurrentContext.TestDirectory, "REPO_Active.dll"),
                new ReaderParameters { AssemblyResolver = resolver });
            int clicks = 0;
            var instructions = from type in plugin.MainModule.GetTypes()
                               from method in type.Methods
                               where method.HasBody
                               from instruction in method.Body.Instructions
                               select (type, method, instruction);
            foreach (var (type, method, instruction) in instructions)
            {
                if (!(instruction.Operand is MemberReference member) || member.DeclaringType == null)
                {
                    continue;
                }

                string scope = member.DeclaringType.Scope.Name;
                if (scope != "Assembly-CSharp" && !scope.StartsWith("UnityEngine.", StringComparison.Ordinal))
                {
                    continue;
                }

                Assert.That(type.Namespace, Does.Not.StartWith("REPO_Active.Domain"), method.FullName);
                var original = member.Resolve();
                Assert.That(original, Is.Not.Null, member.FullName);
                if (scope != "Assembly-CSharp")
                {
                    continue;
                }

                if (original is FieldDefinition field)
                {
                    Assert.That(instruction.OpCode.Code, Is.AnyOf(Code.Ldfld, Code.Ldsfld), field.FullName);
                    if (!field.IsPublic)
                    {
                        Assert.That(type.FullName, Is.EqualTo("REPO_Active.Game.GameAccess"), field.FullName);
                        Assert.That(method.NoInlining, Is.True, method.FullName);
                    }
                }

                if (original is MethodDefinition call)
                {
                    Assert.That(call.IsPublic, Is.True, call.FullName);
                    if (call.DeclaringType.Name == "ExtractionPoint")
                    {
                        Assert.That(call.FullName, Is.EqualTo("System.Void ExtractionPoint::OnClick()"));
                        clicks++;
                    }
                }
            }
            Assert.That(clicks, Is.EqualTo(1));
        }

        [TestCase(typeof(ExtractionPoint.State), "ExtractionPoint/State")]
        [TestCase(typeof(GameDirector.gameState), "GameDirector/gameState")]
        public void SimulatedStatesMatchTheInstalledGame(Type simulated, string name)
        {
            using var game = AssemblyDefinition.ReadAssembly(Path.Combine(Managed, "Assembly-CSharp.dll"));
            var actual = game.MainModule.GetType(name).Fields.Where(f => f.IsLiteral)
                .Select(f => (f.Name, Convert.ToInt32(f.Constant)));
            var modeled = Enum.GetNames(simulated)
                .Select(n => (n, Convert.ToInt32(Enum.Parse(simulated, n))));
            Assert.That(modeled, Is.EquivalentTo(actual));
        }
    }
}
