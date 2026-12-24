namespace SocialMedia.Application;

public enum ErrorKind { Validation, Unauthorized, Forbidden, NotFound, Conflict, Locked }

public sealed class UseCaseException(ErrorKind kind, string message) : Exception(message)
{
    public ErrorKind Kind { get; } = kind;
}
