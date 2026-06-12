namespace TaskFlow.Application;

/// <summary>
/// Signals invalid use-case input. Carries field-level errors keyed by the camelCase
/// API field name (e.g. "title"). The Web layer maps this to a 400 response.
/// </summary>
public sealed class ValidationException : Exception
{
    public IReadOnlyDictionary<string, string[]> Errors { get; }

    public ValidationException(IReadOnlyDictionary<string, string[]> errors)
        : base("One or more validation errors occurred.")
    {
        Errors = errors;
    }
}
