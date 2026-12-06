namespace MGremy.Platform.Messaging;

/// <summary>
///     A command sent on a schedule by an active module. Every one is registered as a singleton, for the scheduling
///     library of the host to read.
/// </summary>
/// <param name="ModuleId">The identifier of the module scheduling the command.</param>
/// <param name="CommandType">The type of the command, which has a parameterless constructor.</param>
/// <param name="JobName">The name of the job, such as <c>blogs.purge-drafts</c>.</param>
/// <param name="Cron">The cron expression, the one of the configuration when it has one.</param>
public sealed record ScheduleRegistration(string ModuleId, Type CommandType, string JobName, string Cron);
