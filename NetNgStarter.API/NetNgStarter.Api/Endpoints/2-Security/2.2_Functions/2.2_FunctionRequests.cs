using FluentValidation;
using System.ComponentModel.DataAnnotations;
using NetNgStarter.Application.Security.Functions.DTOs;

namespace NetNgStarter.Api.Endpoints.Security.Functions;

public class CreateFunctionRequest
{
    [Required, StringLength(100, MinimumLength = 2)]
    public string FunctionCode { get; set; } = string.Empty;

    public int? ParentFunctionId { get; set; }

    [Required, StringLength(150, MinimumLength = 1)]
    public string NameVi { get; set; } = string.Empty;

    [Required, StringLength(150, MinimumLength = 1)]
    public string NameEn { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string FunctionType { get; set; } = string.Empty;

    [StringLength(255)]
    public string? Route { get; set; }

    [StringLength(100)]
    public string? Icon { get; set; }

    [Range(0, int.MaxValue)]
    public int DisplayOrder { get; set; }

    public bool IsActive { get; set; } = true;

    public FunctionWriteDto ToCommand() =>
        new(FunctionCode.Trim(), ParentFunctionId, NameVi.Trim(), NameEn.Trim(), FunctionType, Route, Icon, DisplayOrder, IsActive);
}

public sealed class CreateFunctionRequestValidator : Validator<CreateFunctionRequest>
{
    public CreateFunctionRequestValidator()
    {
        RuleFor(request => request.FunctionCode)
            .Matches("^[A-Z][A-Z0-9_]*$")
            .WithMessage("Function code must use uppercase letters, numbers, and underscores.");
        RuleFor(request => request.FunctionType)
            .Must(type => type is "MODULE" or "FEATURE" or "ADMIN")
            .WithMessage("Function type must be MODULE, FEATURE, or ADMIN.");
        RuleFor(request => request.ParentFunctionId)
            .GreaterThan(0)
            .When(request => request.ParentFunctionId.HasValue);
        RuleFor(request => request.Route)
            .Must(route => string.IsNullOrWhiteSpace(route) || route.StartsWith('/'))
            .WithMessage("Route must be empty or start with '/'.");
    }
}

public sealed class UpdateFunctionRequest : CreateFunctionRequest
{
}

public sealed class UpdateFunctionRequestValidator : Validator<UpdateFunctionRequest>
{
    public UpdateFunctionRequestValidator()
    {
        RuleFor(request => request.FunctionCode)
            .Matches("^[A-Z][A-Z0-9_]*$")
            .WithMessage("Function code must use uppercase letters, numbers, and underscores.");
        RuleFor(request => request.FunctionType)
            .Must(type => type is "MODULE" or "FEATURE" or "ADMIN")
            .WithMessage("Function type must be MODULE, FEATURE, or ADMIN.");
        RuleFor(request => request.ParentFunctionId)
            .GreaterThan(0)
            .When(request => request.ParentFunctionId.HasValue);
        RuleFor(request => request.Route)
            .Must(route => string.IsNullOrWhiteSpace(route) || route.StartsWith('/'))
            .WithMessage("Route must be empty or start with '/'.");
    }
}
