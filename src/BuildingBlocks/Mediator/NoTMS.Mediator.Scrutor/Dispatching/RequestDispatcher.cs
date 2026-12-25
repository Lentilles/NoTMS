using System.Collections.Concurrent;
using Microsoft.Extensions.DependencyInjection;
using NoTMS.Mediator.Abstraction.Dispatcher;
using NoTMS.Mediator.Abstraction.Handlers;
using NoTMS.Mediator.Abstraction.Requests;

namespace NoTMS.Mediator.Scrutor.Dispatching;

public sealed class RequestDispatcher(IServiceProvider services) : ICommandDispatcher, IQueryDispatcher
{
    public Task<TResult> SendAsync<TResult>(ICommand<TResult> command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);
        return CommandInvoker<TResult>.Get(command.GetType()).Invoke(services, command, cancellationToken);
    }

    public Task<TResult> QueryAsync<TResult>(IQuery<TResult> query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        return QueryInvoker<TResult>.Get(query.GetType()).Invoke(services, query, cancellationToken);
    }

    private abstract class CommandInvoker<TResult>
    {
        private static readonly ConcurrentDictionary<Type, CommandInvoker<TResult>> s_cache = new();

        public static CommandInvoker<TResult> Get(Type type) => s_cache.GetOrAdd(type, static requestType =>
            (CommandInvoker<TResult>)Activator.CreateInstance(typeof(CommandInvoker<,>).MakeGenericType(requestType, typeof(TResult)))!);

        public abstract Task<TResult> Invoke(IServiceProvider services, ICommand<TResult> command, CancellationToken cancellationToken);
    }

    private sealed class CommandInvoker<TCommand, TResult> : CommandInvoker<TResult> where TCommand : ICommand<TResult>
    {
        public override Task<TResult> Invoke(IServiceProvider services, ICommand<TResult> command, CancellationToken cancellationToken)
        {
            var request = (TCommand)command;
            var pipeline = services.GetRequiredService<RequestPipeline<TCommand, TResult>>();
            return pipeline.ExecuteAsync(request, ct => services.GetRequiredService<ICommandHandler<TCommand, TResult>>()
                .HandleAsync(request, ct), cancellationToken);
        }
    }

    private abstract class QueryInvoker<TResult>
    {
        private static readonly ConcurrentDictionary<Type, QueryInvoker<TResult>> s_cache = new();

        public static QueryInvoker<TResult> Get(Type type) => s_cache.GetOrAdd(type, static requestType =>
            (QueryInvoker<TResult>)Activator.CreateInstance(typeof(QueryInvoker<,>).MakeGenericType(requestType, typeof(TResult)))!);

        public abstract Task<TResult> Invoke(IServiceProvider services, IQuery<TResult> query, CancellationToken cancellationToken);
    }

    private sealed class QueryInvoker<TQuery, TResult> : QueryInvoker<TResult> where TQuery : IQuery<TResult>
    {
        public override Task<TResult> Invoke(IServiceProvider services, IQuery<TResult> query, CancellationToken cancellationToken)
        {
            var request = (TQuery)query;
            var pipeline = services.GetRequiredService<RequestPipeline<TQuery, TResult>>();
            return pipeline.ExecuteAsync(request, ct => services.GetRequiredService<IQueryHandler<TQuery, TResult>>()
                .HandleAsync(request, ct), cancellationToken);
        }
    }
}
