using FluentValidation;
using System.ComponentModel.DataAnnotations;
using NetNgStarter.Application.Security.Accounts.DTOs;

namespace NetNgStarter.Api.Endpoints.Security.Accounts;

public sealed class CreateAccountRequest
{
    [Required, StringLength(100, MinimumLength = 1)]
    public string Username { get; set; } = string.Empty;

    [Required, StringLength(150, MinimumLength = 1)]
    public string DisplayName { get; set; } = string.Empty;

    [Required, StringLength(256, MinimumLength = 12)]
    public string Password { get; set; } = string.Empty;

    [Required, MinLength(1)]
    public List<int> RoleIds { get; set; } = [];

    public CreateAccountDto ToCommand() =>
        new(Username.Trim(), DisplayName.Trim(), Password, RoleIds);
}

public sealed class CreateAccountRequestValidator : Validator<CreateAccountRequest>
{
    public CreateAccountRequestValidator()
    {
        RuleFor(request => request.Username)
            .Must(username => !string.IsNullOrWhiteSpace(username))
            .WithMessage("Username is required.");
        RuleFor(request => request.DisplayName)
            .Must(displayName => !string.IsNullOrWhiteSpace(displayName))
            .WithMessage("Display name is required.");
        RuleFor(request => request.RoleIds)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .Must(roleIds => roleIds.Distinct().Count() == roleIds.Count)
            .WithMessage("A role can only be selected once.");
        RuleForEach(request => request.RoleIds)
            .GreaterThan(0);
    }
}

public sealed class UpdateAccountRequest
{
    [Required, StringLength(150, MinimumLength = 1)]
    public string DisplayName { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    [Required, MinLength(1)]
    public List<int> RoleIds { get; set; } = [];

    public string? NewPassword { get; set; }

    public UpdateAccountDto ToCommand() =>
        new(
            DisplayName.Trim(),
            IsActive,
            RoleIds,
            string.IsNullOrWhiteSpace(NewPassword) ? null : NewPassword.Trim());
}

public sealed class UpdateAccountRequestValidator : Validator<UpdateAccountRequest>
{
    public UpdateAccountRequestValidator()
    {
        RuleFor(request => request.DisplayName)
            .Must(displayName => !string.IsNullOrWhiteSpace(displayName))
            .WithMessage("Display name is required.");

        RuleFor(request => request.RoleIds)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .Must(roleIds => roleIds.Distinct().Count() == roleIds.Count)
            .WithMessage("A role can only be selected once.");

        RuleForEach(request => request.RoleIds)
            .GreaterThan(0);

        When(request => !string.IsNullOrWhiteSpace(request.NewPassword), () =>
        {
            RuleFor(request => request.NewPassword!)
                .MinimumLength(12)
                .WithMessage("Password must be at least 12 characters.")
                .MaximumLength(256)
                .WithMessage("Password must not exceed 256 characters.");
        });
    }
}

public sealed class AuthorizeUserRequest
{
    public List<int> FunctionIds { get; set; } = [];
    public List<string>? Actions { get; set; }
}

public sealed class AuthorizeUserRequestValidator : Validator<AuthorizeUserRequest>
{
    public AuthorizeUserRequestValidator()
    {
        RuleFor(request => request.FunctionIds)
            .NotNull()
            .WithMessage("FunctionIds list cannot be null.");

        RuleForEach(request => request.FunctionIds)
            .GreaterThan(0)
            .WithMessage("FunctionId must be positive.");
    }
}
