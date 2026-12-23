using NetNgStarter.Application.Security.Functions.DTOs;
using NetNgStarter.Application.Security.Functions.Services;

namespace NetNgStarter.Application.Security.Functions.Queries;

public sealed record GetFunctionCatalogQuery(bool ActiveOnly = false)
    : IRequest<IReadOnlyList<FunctionCatalogItemDto>>;

public sealed class GetFunctionCatalogHandler(IFunctionManagementStore store)
    : IRequestHandler<GetFunctionCatalogQuery, IReadOnlyList<FunctionCatalogItemDto>>
{
    public Task<IReadOnlyList<FunctionCatalogItemDto>> Handle(
        GetFunctionCatalogQuery request,
        CancellationToken cancellationToken) =>
        store.GetFunctionsAsync(request.ActiveOnly, cancellationToken);
}
