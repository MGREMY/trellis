using MGremy.Platform.Modules.Extensions;
using MGremy.Platform.TestModules.Samples;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;

// Declares the samples module the way a real host does, then prints the assemblies of the fixture that the process
// loaded: the platform tests read them to check that a disabled module never loads its implementation.
var builder = Host.CreateEmptyApplicationBuilder(new HostApplicationBuilderSettings { DisableDefaults = true });
builder.Configuration.AddCommandLine(args);

builder.AddModules(m => m.Module<SamplesModuleDefinition>(s => s.Services.AddSamplesServices(s.Configuration)));

using var host = builder.Build();

foreach (var assembly in AppDomain.CurrentDomain.GetAssemblies().Select(x => x.GetName().Name).Order())
    if (assembly!.StartsWith("MGremy.Platform.TestModules.", StringComparison.Ordinal))
        Console.WriteLine(assembly);
