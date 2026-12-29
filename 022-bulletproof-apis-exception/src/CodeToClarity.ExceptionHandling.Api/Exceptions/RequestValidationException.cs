namespace CodeToClarity.ExceptionHandling.Api.Exceptions;

public sealed class RequestValidationException : CodeToClarityException
{
    public IReadOnlyDictionary<string, string[]> Errors { get; }

    public RequestValidationException(IReadOnlyDictionary<string, string[]> errors)
        : base("One or more validation errors occurred.", StatusCodes.Status400BadRequest)
    {
        Errors = errors;
    }
}
