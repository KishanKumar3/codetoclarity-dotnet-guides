namespace CodeToClarity.ExceptionHandling.Api.Exceptions;

public sealed class DuplicateEmailException : CodeToClarityException
{
    public DuplicateEmailException()
        : base("The email address provided is already in use.", StatusCodes.Status400BadRequest)
    {
    }
}
