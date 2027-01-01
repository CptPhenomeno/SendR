namespace SendR.Core.Exceptions;

public sealed class NoHandlerRegisteredException(Type requestType)
    : InvalidOperationException($@"No handler registered for request type '{requestType.FullName}'.
            Ensure an IRequestHandler for this request is registered by passing its assembly to AddSendR.")
{
}
