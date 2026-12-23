namespace NetNgStarter.Application.Security.Functions.DTOs;

public sealed record FunctionCatalogItemDto(
    int FunctionId,
    int? ParentFunctionId,
    string FunctionCode,
    string NameVi,
    string NameEn,
    string FunctionType,
    string? Route,
    string? Icon,
    int DisplayOrder,
    bool IsSystemFunction,
    bool IsActive);

public sealed record FunctionWriteDto(
    string FunctionCode,
    int? ParentFunctionId,
    string NameVi,
    string NameEn,
    string FunctionType,
    string? Route,
    string? Icon,
    int DisplayOrder,
    bool IsActive);

public enum FunctionMutationStatus
{
    Success,
    NotFound,
    Conflict,
    Invalid
}

public sealed record FunctionMutationResult(
    FunctionMutationStatus Status,
    FunctionCatalogItemDto? Function = null,
    string? Error = null);
