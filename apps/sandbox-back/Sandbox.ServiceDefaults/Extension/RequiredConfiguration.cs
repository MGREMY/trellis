using Microsoft.Extensions.Configuration;

namespace Sandbox.ServiceDefaults.Extension;

public static class RequiredConfiguration
{
    extension(IConfiguration configuration)
    {
        /// <summary>Binds a section whose given keys are required. The exception lists every missing one.</summary>
        public TOption GetRequired<TOption>(string section, params IEnumerable<string> requiredKeys)
        {
            var missing = requiredKeys
                .Select(x => $"{section}:{x}")
                .Where(x => string.IsNullOrWhiteSpace(configuration[x]))
                .ToArray();

            return missing is []
                ? configuration.GetRequiredSection(section).Get<TOption>()!
                : throw new InvalidOperationException($"Missing configuration: {string.Join(", ", missing)}");
        }
    }
}
