namespace CodeToClarity.ExceptionHandling.Api.Exceptions;

public sealed class ResourceNotFoundException : CodeToClarityException
{
    public ResourceNotFoundException(string resourceName, object identifier)
        : base($"The {resourceName} with ID {identifier} was not found.", StatusCodes.Status404NotFound)
    {
    }
}
