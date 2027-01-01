namespace SendR.Core.Exceptions;

public sealed class NoHandlerRegisteredException : InvalidOperationException
{
    public NoHandlerRegisteredException(Type requestType) :
        base($@"No handler registered for request type '{requestType.FullName}'.
            Ensure an IRequestHandler for this request is registered by passing its assembly to AddSendR.")
    { }
}
