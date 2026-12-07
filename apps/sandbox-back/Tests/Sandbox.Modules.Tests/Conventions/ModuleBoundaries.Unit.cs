using System.Reflection;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using MGremy.Platform.Abstractions.Modules;

namespace Sandbox.Modules.Tests.Conventions;

public sealed partial class ModuleBoundariesTests
{
    [Trait(TestCategory.Name, TestCategory.Unit)]
    public sealed partial class Unit
    {
        // Always active: every module can use them without declaring it
        private static readonly string[] CoreModules = ["Users", "Roles", "Notifications"];

        private static readonly DirectoryInfo Modules = FindModules();

        public static TheoryData<string> ModuleNames => [.. Modules.EnumerateDirectories().Select(x => x.Name)];

        [Theory]
        [MemberData(nameof(ModuleNames))]
        public void Projects_ReferenceOnlyTheContractsOfTheModulesTheyDeclare(string module)
        {
            var definition = GetDefinition(module);
            string[] allowed = [.. CoreModules, .. definition.Requires.Concat(definition.Optional).Select(ToName)];

            var violations =
                from project in new DirectoryInfo(Path.Combine(Modules.FullName, module)).EnumerateFiles("*.csproj", SearchOption.AllDirectories)
                from reference in GetReferences(project)
                let match = ModuleProject().Match(reference)
                where match.Success && match.Groups["module"].Value != module
                where !allowed.Contains(match.Groups["module"].Value)
                      || match.Groups["kind"].Value is not ("Contracts" or "Abstractions")
                select $"{project.Name} -> {reference}";

            violations.ShouldBeEmpty();
        }

        [Theory]
        [MemberData(nameof(ModuleNames))]
        public void Endpoints_NeverReferenceTheDomain(string module)
        {
            GetReferences(new FileInfo(Path.Combine(Modules.FullName, module, $"Sandbox.{module}.Endpoints/Sandbox.{module}.Endpoints.csproj")))
                .ShouldNotContain("Sandbox.Domain");
        }

        [Theory]
        [MemberData(nameof(ModuleNames))]
        public void ErrorCodes_StartWithTheModule(string module)
        {
            var id = GetDefinition(module).Id;

            Assembly.Load($"Sandbox.{module}.Contracts")
                .GetType($"Sandbox.{module}.Contracts.{module}Errors", throwOnError: true)!
                .GetFields()
                .Select(x => (string)x.GetRawConstantValue()!)
                .ShouldAllBe(x => x.StartsWith($"{id}."));
        }

        private static IModuleDefinition GetDefinition(string module)
        {
            var type = Assembly.Load($"Sandbox.{module}.Abstractions")
                .GetType($"Sandbox.{module}.Abstractions.{module}ModuleDefinition", throwOnError: true)!;

            return (IModuleDefinition)Activator.CreateInstance(type)!;
        }

        private static string[] GetReferences(FileInfo project)
        {
            return XDocument.Load(project.FullName)
                .Descendants("ProjectReference")
                .Select(x => Path.GetFileNameWithoutExtension(x.Attribute("Include")!.Value))
                .ToArray();
        }

        private static string ToName(string moduleId)
        {
            return char.ToUpperInvariant(moduleId[0]) + moduleId[1..];
        }

        private static DirectoryInfo FindModules()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (!File.Exists(Path.Combine(directory.FullName, "Directory.Packages.props"))) directory = directory.Parent!;

            return new DirectoryInfo(Path.Combine(directory.FullName, "Modules"));
        }

        [GeneratedRegex(@"^Sandbox\.(?<module>Users|Roles|Notifications|Blogs|Posts)\.(?<kind>\w+)$")]
        private static partial Regex ModuleProject();
    }
}
