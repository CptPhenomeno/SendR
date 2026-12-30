namespace SendR.Core.Abstractions;

public interface ICommand : IRequest;
public interface ICommand<TResponse> : IRequest<TResponse>;
