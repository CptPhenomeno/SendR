namespace SendR.Core.Exceptions;

public sealed class InvalidRequestTypeException(Type expectedRequestType, object? request)
    : ArgumentException(
        $"Request must be of type '{expectedRequestType.FullName}', but was '{request?.GetType().FullName ?? "null"}'.",
        nameof(request))
{
}
