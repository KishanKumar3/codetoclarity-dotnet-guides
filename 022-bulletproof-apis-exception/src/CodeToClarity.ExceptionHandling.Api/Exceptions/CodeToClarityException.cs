namespace CodeToClarity.ExceptionHandling.Api.Exceptions;

public abstract class CodeToClarityException : Exception
{
    public int StatusCode { get; }

    protected CodeToClarityException(string message, int statusCode)
        : base(message)
    {
        StatusCode = statusCode;
    }
}
