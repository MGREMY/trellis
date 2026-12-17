using Microsoft.Extensions.Options;

namespace MyApp.Host.Worker;

/// <summary>
///     Checks the required settings of <see cref="WorkerOption" />. Every missing key is reported in one failure, so
///     they can all be fixed in one go.
/// </summary>
internal sealed class WorkerOptionValidator : IValidateOptions<WorkerOption>
{
    public ValidateOptionsResult Validate(string? name, WorkerOption options)
    {
        List<string> missingSettings = [];

        Require(options.Database.ConnectionString, "Database:ConnectionString");
        Require(options.Cache.ConnectionString, "Cache:ConnectionString");
        Require(options.MessageBroker.ConnectionString, "MessageBroker:ConnectionString");

        return missingSettings is []
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail($"Missing configuration: {string.Join(", ", missingSettings)}");

        void Require(string value, string path)
        {
            if (string.IsNullOrWhiteSpace(value))
                missingSettings.Add($"{WorkerOption.SectionKey}:{path}");
        }
    }
}
