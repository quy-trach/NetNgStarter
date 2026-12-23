using NetNgStarter.Application.Security.Functions.DTOs;
using NetNgStarter.Application.Security.Functions.Services;

namespace NetNgStarter.Application.Security.Functions.Commands;

public sealed record CreateFunctionCommand(FunctionWriteDto Function, long ActorUserId)
    : IRequest<FunctionMutationResult>;

public sealed class CreateFunctionHandler(IFunctionManagementStore store)
    : IRequestHandler<CreateFunctionCommand, FunctionMutationResult>
{
    public Task<FunctionMutationResult> Handle(
        CreateFunctionCommand request,
        CancellationToken cancellationToken) =>
        store.CreateFunctionAsync(request.Function, request.ActorUserId, cancellationToken);
}

public sealed record UpdateFunctionCommand(int FunctionId, FunctionWriteDto Function, long ActorUserId)
    : IRequest<FunctionMutationResult>;

public sealed class UpdateFunctionHandler(IFunctionManagementStore store)
    : IRequestHandler<UpdateFunctionCommand, FunctionMutationResult>
{
    public Task<FunctionMutationResult> Handle(
        UpdateFunctionCommand request,
        CancellationToken cancellationToken) =>
        store.UpdateFunctionAsync(
            request.FunctionId,
            request.Function,
            request.ActorUserId,
            cancellationToken);
}

public sealed record DeactivateFunctionCommand(int FunctionId, long ActorUserId)
    : IRequest<FunctionMutationResult>;

public sealed class DeactivateFunctionHandler(IFunctionManagementStore store)
    : IRequestHandler<DeactivateFunctionCommand, FunctionMutationResult>
{
    public Task<FunctionMutationResult> Handle(
        DeactivateFunctionCommand request,
        CancellationToken cancellationToken) =>
        store.DeactivateFunctionAsync(
            request.FunctionId,
            request.ActorUserId,
            cancellationToken);
}
