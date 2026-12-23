using FluentValidation;

namespace NetNgStarter.Api.Endpoints.Security.AuditLogs;

public sealed class GetAuditLogsRequest
{
    public string? Keyword { get; set; }
    public string? EntityName { get; set; }
    public string? Action { get; set; }
    public string? FromDate { get; set; }
    public string? ToDate { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public sealed class GetAuditLogsRequestValidator : Validator<GetAuditLogsRequest>
{
    public GetAuditLogsRequestValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
        RuleFor(x => x.Keyword).MaximumLength(150);
        RuleFor(x => x.EntityName).MaximumLength(100);
        RuleFor(x => x.Action).MaximumLength(20);
    }
}
