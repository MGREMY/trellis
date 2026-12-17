namespace MyApp.Services.Abstractions.Requests;

/// <summary>Search of a module for the global search of the front.</summary>
/// <param name="Query">Searched text</param>
/// <param name="Take">Maximum number of results</param>
public sealed record SearchServiceRequest(string Query, int Take);
