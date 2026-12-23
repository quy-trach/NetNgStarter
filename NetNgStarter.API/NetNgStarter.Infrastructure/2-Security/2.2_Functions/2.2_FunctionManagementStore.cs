using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using NetNgStarter.Application.Security.Functions.DTOs;
using NetNgStarter.Application.Security.Functions.Services;
using NetNgStarter.Domain.Accounts;
using NetNgStarter.Infrastructure.Common.Caching;
using NetNgStarter.Infrastructure.Data;

namespace NetNgStarter.Infrastructure.Security.Functions;

public sealed class FunctionManagementStore(
    NetNgStarterDbContext dbContext,
    SecurityCacheService securityCache)
    : IFunctionManagementStore
{
    public async Task<IReadOnlyList<FunctionCatalogItemDto>> GetFunctionsAsync(
        bool activeOnly,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Functions.AsNoTracking();
        if (activeOnly)
        {
            query = query.Where(function => function.IsActive);
        }

        var functions = await query
            .OrderBy(function => function.ParentFunctionId == null
                ? function.DisplayOrder
                : function.ParentFunction!.DisplayOrder)
            .ThenBy(function => function.ParentFunctionId == null ? 0 : 1)
            .ThenBy(function => function.ParentFunctionId ?? function.FunctionId)
            .ThenBy(function => function.DisplayOrder)
            .ThenBy(function => function.FunctionId)
            .Select(function => new FunctionCatalogItemDto(
                function.FunctionId,
                function.ParentFunctionId,
                function.FunctionCode,
                function.NameVi,
                function.NameEn,
                function.FunctionType,
                function.Route,
                function.Icon,
                function.DisplayOrder,
                function.IsSystemFunction,
                function.IsActive))
            .ToListAsync(cancellationToken);

        return functions;
    }

    public async Task<FunctionMutationResult> CreateFunctionAsync(
        FunctionWriteDto request,
        long actorUserId,
        CancellationToken cancellationToken)
    {
        if (await dbContext.Functions.AnyAsync(
                function => function.FunctionCode == request.FunctionCode,
                cancellationToken))
        {
            return new(FunctionMutationStatus.Conflict, Error: "security.functions.messages.saveConflict");
        }

        if (!await IsParentValidAsync(request.ParentFunctionId, request.FunctionType, null, cancellationToken))
        {
            return new(FunctionMutationStatus.Invalid, Error: "security.functions.messages.invalidFunction");
        }

        var function = new Function
        {
            ParentFunctionId = request.ParentFunctionId,
            FunctionCode = request.FunctionCode,
            NameVi = request.NameVi,
            NameEn = request.NameEn,
            FunctionType = request.FunctionType,
            Route = request.Route,
            Icon = request.Icon,
            DisplayOrder = request.DisplayOrder,
            IsSystemFunction = false,
            IsActive = request.IsActive,
            CreatedAt = DateTime.UtcNow,
            CreatedByUserId = actorUserId
        };

        dbContext.Functions.Add(function);
        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);

            var creatorHasExplicit = await dbContext.UserFunctionPermissions
                .AnyAsync(p => p.AppUserId == actorUserId, cancellationToken);

            if (creatorHasExplicit)
            {
                dbContext.UserFunctionPermissions.Add(new UserFunctionPermission
                {
                    AppUserId = actorUserId,
                    FunctionId = function.FunctionId,
                    CanView = true,
                    CanCreate = true,
                    CanUpdate = true,
                    CanDelete = true,
                    CanExport = true,
                    CanExportPdf = true,
                    AssignedAt = DateTime.UtcNow,
                    AssignedByUserId = actorUserId
                });
                await dbContext.SaveChangesAsync(cancellationToken);
            }
        }
        catch (DbUpdateException exception) when (IsUniqueConstraintViolation(exception))
        {
            return new(FunctionMutationStatus.Conflict, Error: "security.functions.messages.saveConflict");
        }

        securityCache.InvalidateAllPermissions();
        return new(FunctionMutationStatus.Success, ToDto(function));
    }

    public async Task<FunctionMutationResult> UpdateFunctionAsync(
        int functionId,
        FunctionWriteDto request,
        long actorUserId,
        CancellationToken cancellationToken)
    {
        var function = await dbContext.Functions
            .SingleOrDefaultAsync(item => item.FunctionId == functionId, cancellationToken);
        if (function is null)
        {
            return new(FunctionMutationStatus.NotFound);
        }

        if (!string.Equals(function.FunctionCode, request.FunctionCode, StringComparison.Ordinal))
        {
            return new(FunctionMutationStatus.Conflict, Error: "security.functions.messages.codeImmutable");
        }

        if (function.IsSystemFunction && !request.IsActive)
        {
            return new(FunctionMutationStatus.Conflict, Error: "security.functions.messages.cannotDeactivateSystem");
        }

        if (!await IsParentValidAsync(
                request.ParentFunctionId,
                request.FunctionType,
                functionId,
                cancellationToken))
        {
            return new(FunctionMutationStatus.Invalid, Error: "security.functions.messages.invalidFunction");
        }

        if (!request.IsActive && await dbContext.Functions.AnyAsync(
                child => child.ParentFunctionId == functionId && child.IsActive,
                cancellationToken))
        {
            return new(FunctionMutationStatus.Conflict, Error: "security.functions.messages.deactivateConflict");
        }

        function.ParentFunctionId = request.ParentFunctionId;
        function.NameVi = request.NameVi;
        function.NameEn = request.NameEn;
        function.FunctionType = request.FunctionType;
        function.Route = request.Route;
        function.Icon = request.Icon;
        function.DisplayOrder = request.DisplayOrder;
        function.IsActive = request.IsActive;
        function.UpdatedAt = DateTime.UtcNow;
        function.UpdatedByUserId = actorUserId;

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return new(FunctionMutationStatus.Conflict, Error: "security.functions.messages.concurrencyConflict");
        }

        securityCache.InvalidateAllPermissions();
        return new(FunctionMutationStatus.Success, ToDto(function));
    }

    public async Task<FunctionMutationResult> DeactivateFunctionAsync(
        int functionId,
        long actorUserId,
        CancellationToken cancellationToken)
    {
        var function = await dbContext.Functions
            .SingleOrDefaultAsync(item => item.FunctionId == functionId, cancellationToken);
        if (function is null)
        {
            return new(FunctionMutationStatus.NotFound);
        }

        if (function.IsSystemFunction)
        {
            return new(FunctionMutationStatus.Conflict, Error: "security.functions.messages.cannotDeactivateSystem");
        }

        if (await dbContext.Functions.AnyAsync(
                child => child.ParentFunctionId == functionId && child.IsActive,
                cancellationToken))
        {
            return new(FunctionMutationStatus.Conflict, Error: "security.functions.messages.deactivateConflict");
        }

        function.IsActive = false;
        function.UpdatedAt = DateTime.UtcNow;
        function.UpdatedByUserId = actorUserId;

        try
        {
            await dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            return new(FunctionMutationStatus.Conflict, Error: "security.functions.messages.concurrencyConflict");
        }

        securityCache.InvalidateAllPermissions();
        return new(FunctionMutationStatus.Success, ToDto(function));
    }

    private async Task<bool> IsParentValidAsync(
        int? parentFunctionId,
        string functionType,
        int? currentFunctionId,
        CancellationToken cancellationToken)
    {
        if (parentFunctionId is null)
        {
            return functionType == "MODULE";
        }

        if (parentFunctionId == currentFunctionId)
        {
            return false;
        }

        var parent = await dbContext.Functions
            .AsNoTracking()
            .SingleOrDefaultAsync(
                function => function.FunctionId == parentFunctionId && function.IsActive,
                cancellationToken);

        return parent is { FunctionType: "MODULE", ParentFunctionId: null } &&
            (functionType is "ADMIN" or "FEATURE");
    }

    private static FunctionCatalogItemDto ToDto(Function function) =>
        new(
            function.FunctionId,
            function.ParentFunctionId,
            function.FunctionCode,
            function.NameVi,
            function.NameEn,
            function.FunctionType,
            function.Route,
            function.Icon,
            function.DisplayOrder,
            function.IsSystemFunction,
            function.IsActive);

    private static bool IsUniqueConstraintViolation(DbUpdateException exception) =>
        exception.InnerException is SqlException { Number: 2601 or 2627 };
}
