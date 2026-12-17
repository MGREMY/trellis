using MGremy.Platform.Abstractions.Modules;

namespace MyApp.Modules.SampleItems.Services.Extensions;

public static class Extension
{
    extension(IModuleBuilder sampleItems)
    {
        /// <summary>Register the use cases of the module, and what they need from the host.</summary>
        public IModuleBuilder AddSampleItems()
        {
            return sampleItems;
        }
    }
}
