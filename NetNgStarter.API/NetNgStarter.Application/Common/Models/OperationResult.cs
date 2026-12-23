namespace NetNgStarter.Application.Common.Models;

public class OperationResult
{
    public bool Success { get; init; }
    public string? Message { get; init; }
    public object? Data { get; init; }

    public static OperationResult Create(bool success, string? message = null)
        => new() { Success = success, Message = message };

    public static OperationResult Create(bool success, object data)
        => new() { Success = success, Data = data };

    public static OperationResult Create(bool success, string? message, object data)
        => new() { Success = success, Message = message, Data = data };

    public static OperationResult Ok(string? message = null)
        => new() { Success = true, Message = message };

    public static OperationResult Ok(object data)
        => new() { Success = true, Data = data };

    public static OperationResult Ok(string? message, object data)
        => new() { Success = true, Message = message, Data = data };

    public static OperationResult Fail(string? message = null)
        => new() { Success = false, Message = message };

    public static OperationResult Fail(object data)
        => new() { Success = false, Data = data };

    public static OperationResult Fail(string? message, object data)
        => new() { Success = false, Message = message, Data = data };
}
