using NetNgStarter.Application.Security.Functions.DTOs;

namespace NetNgStarter.Application.Security.Functions.Services;

public interface IFunctionManagementStore
{
    Task<IReadOnlyList<FunctionCatalogItemDto>> GetFunctionsAsync(
        bool activeOnly,
        CancellationToken cancellationToken);

    Task<FunctionMutationResult> CreateFunctionAsync(
        FunctionWriteDto request,
        long actorUserId,
        CancellationToken cancellationToken);

    Task<FunctionMutationResult> UpdateFunctionAsync(
        int functionId,
        FunctionWriteDto request,
        long actorUserId,
        CancellationToken cancellationToken);

    Task<FunctionMutationResult> DeactivateFunctionAsync(
        int functionId,
        long actorUserId,
        CancellationToken cancellationToken);
}
