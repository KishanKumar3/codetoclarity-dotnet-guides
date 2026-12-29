namespace CodeToClarity.ExceptionHandling.Api.Common;

public sealed class Result<T>
{
    public T? Value { get; }
    public string? ErrorMessage { get; }
    public bool IsSuccess => ErrorMessage is null;

    private Result(T? value, string? errorMessage)
    {
        Value = value;
        ErrorMessage = errorMessage;
    }

    public static Result<T> Success(T value) => new(value, null);

    public static Result<T> Failure(string errorMessage) => new(default, errorMessage);
}
