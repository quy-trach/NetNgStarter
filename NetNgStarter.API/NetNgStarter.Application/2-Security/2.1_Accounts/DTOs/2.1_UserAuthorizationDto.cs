namespace NetNgStarter.Application.Security.Accounts.DTOs;

public sealed record UserAuthorizationResponseDto(
    long AppUserId,
    string Username,
    string DisplayName,
    IReadOnlyList<string> Actions,
    IReadOnlyList<UserModulePermissionDto> Modules,
    bool IsSystemAdmin = false);

public sealed record UserModulePermissionDto(
    int FunctionId,
    string FunctionCode,
    string NameVi,
    string NameEn,
    string? Icon,
    int DisplayOrder,
    bool CanView,
    IReadOnlyList<UserFunctionPermissionItemDto> Features);

public sealed record UserFunctionPermissionItemDto(
    int FunctionId,
    int ParentFunctionId,
    string FunctionCode,
    string NameVi,
    string NameEn,
    string? Route,
    string? Icon,
    int DisplayOrder,
    bool CanView);

public sealed record AuthorizeUserRequestDto(
    IReadOnlyList<int> FunctionIds,
    IReadOnlyList<string>? Actions = null);

public sealed record AuthorizeUserResult(
    bool Success,
    string? Error = null);
